#!/usr/bin/env bash
# Installs Ubuntu's updates when /admin/monitor asks for it. Run as root by lockte-os-update.service (os-update-setup.sh),
# never by the web app: the app only creates request/request. That file is deleted unread; nothing from it is used.
set -u
base="${LOCKTE_OS_UPDATE_DIR:-/var/lib/lockte-os-update}"
request="$base/request/request"
status="$base/status"

[ -e "$request" ] || [ -L "$request" ] || exit 0
rm -rf -- "$request"

say() { printf '%s %s\n' "$1" "$(date +%s)" > "$status/status.part" && mv "$status/status.part" "$status/status"; }

install_updates() {
    echo "== $(date '+%F %T') backup"
    backup="$(docker ps -q -f label=com.docker.compose.project=lockte -f label=com.docker.compose.service=backup)"
    [ -n "$backup" ] || { echo "the backup container is not running: nothing installed"; return 1; }
    docker exec "$backup" sh /backup.sh now || { echo "backup failed: nothing installed"; return 1; }

    export DEBIAN_FRONTEND=noninteractive
    echo "== $(date '+%F %T') apt-get update"
    apt-get -o DPkg::Lock::Timeout=300 update || return 1
    echo "== $(date '+%F %T') apt-get upgrade"
    # keeps the server's own config files; removes nothing; never restarts the machine
    apt-get -o DPkg::Lock::Timeout=300 -o Dpkg::Options::=--force-confdef -o Dpkg::Options::=--force-confold -y upgrade --with-new-pkgs || return 1
    echo "== $(date '+%F %T') finished"
}

say running
if install_updates > "$status/log.txt" 2>&1; then say "done"; else say failed; fi

# the pending count on /admin/monitor, at once instead of at the next login
if [ -x /usr/lib/update-notifier/update-motd-updates-available ]; then
    /usr/lib/update-notifier/update-motd-updates-available --force >/dev/null 2>&1 || true
fi
