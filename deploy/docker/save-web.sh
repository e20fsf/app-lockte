#!/usr/bin/env bash
# Keeps a copy of the web app that is running, for the NAS copy (compose service "nas"):
#   backups/web/source-<version>.tar.gz   the source it was built from
#   backups/web/image-<version>.tar.gz    the Docker image (docker load), so a restore needs no build
# install.sh runs it after an update; offsite-setup.sh nas runs it the first time. Only the running version is kept.
#   save-web.sh [source folder]      (default ~/src/app-lockte)
set -euo pipefail
dir="${LOCKTE_DIR:-$HOME/lockte}"
repo="${1:-$HOME/src/app-lockte}"
version="$(grep '^LOCKTE_VERSION=' "$dir/.env" | cut -d= -f2-)"
out="$dir/backups/web"
mkdir -p "$out"

image="$out/image-$version.tar.gz"
source="$out/source-$version.tar.gz"
# each step on its own line: "set -e" does not stop on a failure inside "a && b"
if [ ! -f "$image" ]; then
    docker save "lockte-web:$version" | gzip -1 > "$image.part"
    mv "$image.part" "$image"
fi
if [ ! -f "$source" ]; then
    tar -czf "$source.part" --exclude=.git -C "$repo" .
    mv "$source.part" "$source"
fi
find "$out" -maxdepth 1 -type f \( -name 'image-*' -o -name 'source-*' \) ! -name "image-$version.tar.gz" ! -name "source-$version.tar.gz" -delete
echo "web app $version saved in $out"
