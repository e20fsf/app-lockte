#!/usr/bin/env bash
# Installs or updates LOCKTE on an Ubuntu server with Docker (replaces Install-Lockte.ps1 / Build-Package.ps1).
# Run from a checkout of the repository, as a user in the docker group:
#   deploy/docker/install.sh [--dir ~/lockte] [--reset-admin] [--no-build]
# First run: makes the install folder, a random database password (.env), builds the image, starts everything.
# Later runs (update): backs the database up first, builds the new image, restarts the app; settings stay.
set -euo pipefail

repo="$(cd "$(dirname "$0")/../.." && pwd)"
dir="$HOME/lockte"; reset_admin=0; build=1
while [ $# -gt 0 ]; do
    case "$1" in
        --dir) dir="$2"; shift 2 ;;
        --reset-admin) reset_admin=1; shift ;;
        --no-build) build=0; shift ;;
        *) echo "unknown option $1" >&2; exit 2 ;;
    esac
done

say() { printf '\n== %s\n' "$*"; }
mkdir -p "$dir/fonts" "$dir/backups"
cd "$dir"

# Stack files: always the repository's; settings and secrets are never overwritten.
cp "$repo/deploy/docker/compose.yaml" "$repo/deploy/docker/backup.sh" "$repo/deploy/docker/offsite.sh" "$repo/deploy/docker/offsite-setup.sh" "$repo/deploy/docker/save-web.sh" "$repo/deploy/docker/os-update.sh" "$repo/deploy/docker/os-update-setup.sh" .
chmod +x offsite-setup.sh save-web.sh os-update-setup.sh
cp "$repo/deploy/docker/README.md" . 2>/dev/null || true
[ -f Caddyfile ] || cp "$repo/deploy/docker/Caddyfile" .
[ -f appsettings.Production.json ] || cp "$repo/deploy/docker/appsettings.Production.example.json" appsettings.Production.json
if [ ! -f .env ]; then
    cp "$repo/deploy/docker/.env.example" .env
    sed -i "s/^POSTGRES_PASSWORD=.*/POSTGRES_PASSWORD=$(tr -dc 'A-Za-z0-9' </dev/urandom | head -c 32)/" .env
    say "made .env with a new database password (keep a copy somewhere safe)"
fi
chmod 600 .env                          # the database password: read by docker compose only

# The server as /admin/monitor shows it (the container sees only its own name and OS).
set_env() { if grep -q "^$1=" .env; then sed -i "s|^$1=.*|$1=\"$2\"|" .env; else printf '%s="%s"\n' "$1" "$2" >> .env; fi; }
set_env LOCKTE_HOST_NAME "$(hostname)"
set_env LOCKTE_HOST_IP "$(hostname -I | awk '{print $1}')"
set_env LOCKTE_HOST_OS "$(. /etc/os-release && echo "$PRETTY_NAME")"
chmod 644 appsettings.Production.json   # read by the app's own user inside the container; it holds no password

# Version: first "## vX.Y.Z" of CHANGELOG.md + build time, as Build-Package.ps1 did.
release="$(grep -m1 -oE '^## v[0-9]+\.[0-9]+\.[0-9]+' "$repo/CHANGELOG.md" | cut -c5-)"
if [ "$build" = 1 ]; then
    version="$release-$(date +%Y%m%d-%H%M-%S%3N)"
    say "building lockte-web:$version"
    docker build -f "$repo/deploy/docker/Dockerfile" --build-arg LOCKTE_VERSION="$version" -t "lockte-web:$version" "$repo"
    sed -i "s/^LOCKTE_VERSION=.*/LOCKTE_VERSION=$version/" .env
fi

# Update: a dump before the new version migrates the database.
if docker compose ps --status running db 2>/dev/null | grep -q db; then
    say "backup before update"
    docker compose exec -T backup sh /backup.sh now
fi

say "starting"
docker compose up -d --remove-orphans

say "waiting for the app"
for _ in $(seq 1 60); do
    state="$(docker inspect -f '{{.State.Health.Status}}' "$(docker compose ps -q app)" 2>/dev/null || true)"
    [ "$state" = healthy ] && break
    sleep 5
done
if [ "$state" != healthy ]; then
    docker compose logs --tail 80 app
    echo "the app did not become healthy" >&2; exit 1
fi

# Every install builds a new lockte-web image (~1.6 GB) — 15 of them filled 80 GB in a week. Keep the one now running and the one before it
# (to go back to: LOCKTE_VERSION in .env), remove the older ones and the layers nothing uses. Volumes (database, keys, backups) are never touched.
say "removing old app images"
keep_images="$(docker image ls lockte-web --format '{{.Repository}}:{{.Tag}}' --filter "before=lockte-web:$(grep '^LOCKTE_VERSION=' .env | cut -d= -f2-)" | head -1)"
for image in $(docker image ls lockte-web --format '{{.Repository}}:{{.Tag}}'); do
    [ "$image" = "lockte-web:$(grep '^LOCKTE_VERSION=' .env | cut -d= -f2-)" ] && continue
    [ "$image" = "$keep_images" ] && continue
    docker rmi "$image" >/dev/null 2>&1 && echo "  removed $image" || true
done
docker image prune -f >/dev/null || true

# The NAS copy also holds the web app that runs now.
if grep -q '^COMPOSE_PROFILES=.*nas' .env; then
    say "saving the web app for the NAS copy"
    LOCKTE_DIR="$dir" ./save-web.sh "$repo" || echo "WARNING: the web app was not saved for the NAS"
fi

# /admin/monitor's slowest queries (needs shared_preload_libraries, set in compose.yaml)
docker compose exec -T db psql -q -U lockte -d lockte -c 'create extension if not exists pg_stat_statements' || true

if [ "$reset_admin" = 1 ]; then
    say "temporary password for admin (asked twice, not shown)"
    docker compose exec app dotnet /app/Lockte.Web.dll reset-admin
fi

say "report check (Chromium + fonts)"
docker compose exec -T app curl -fsS http://localhost:8080/health/reports; echo
grep LOCKTE_VERSION .env
echo "OK — http://$(hostname -I | awk '{print $1}')/"
