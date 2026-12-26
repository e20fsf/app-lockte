#!/bin/sh
# Copies the backups off the server, encrypted, to Google Drive (rclone crypt remote "secret:").
# Runs as the compose service "offsite" (profile offsite, switched on by offsite-setup.sh). By hand:
#   docker compose exec offsite sh /offsite.sh now     send now
# What goes: every backups/lockte-*.dump, and the settings a new server needs (.env, appsettings.Production.json,
# Caddyfile, compose.override.yaml, fonts/). Nothing is mirrored: deleting a file here does not delete it there.
# The service "nas" runs this same script towards the NAS (remote "nas:", not encrypted, OFFSITE_WEB=1: the web app too).
# Result: backups/status/offsite.json (NAS: backups/status/nas/offsite.json); the container turns "unhealthy" after 26 hours without a success.
set -u
remote="${OFFSITE_REMOTE:-secret:}"
keep="${OFFSITE_KEEP_DAYS:-90}"
vm_status="${OFFSITE_VM_STATUS:-}"   # NAS only: the result Backup-LockteVm.ps1 writes beside the VM copies
every="${OFFSITE_EVERY_MIN:-15}"
src="${OFFSITE_SRC:-/lockte}"
dumps="${OFFSITE_DUMPS:-/backups}"
status="${OFFSITE_STATUS:-/status}"
web="${OFFSITE_WEB:-0}"
check="${OFFSITE_CHECK:-cryptcheck}"   # a remote without encryption: "check --download" (reads the copy back)
ca="${OFFSITE_CA:-/caddy-data/caddy/pki}"
log=/tmp/offsite.log

newest() { ls -1t "$dumps"/lockte-*.dump 2>/dev/null | head -1; }

signature() { # changes when there is a new dump or a setting was edited
    newest
    [ "$web" = 1 ] && ls -1 "$dumps"/web/*.tar.gz 2>/dev/null
    for f in "$src/.env" "$src/appsettings.Production.json" "$src/Caddyfile" "$src/compose.override.yaml" "$src"/fonts/*; do
        [ -f "$f" ] && echo "$f $(stat -c %Y "$f")"
    done
}

report() { # ok(true|false), file, error
    printf '{"at":"%s","ok":%s,"file":"%s","error":"%s"}\n' "$(date +%Y-%m-%dT%H:%M:%S%z)" "$1" "$2" "$3" > "$status/offsite.json.part" &&
        mv "$status/offsite.json.part" "$status/offsite.json"
}

fail() { # step
    error="$1: $(tail -n 3 "$log" | tr '"\n\\' "' /" | cut -c1-300)"
    report false "" "$error"
    echo "$(date '+%F %T') OFFSITE FAILED $error"
    return 1
}

send() {
    file="$(newest)"
    [ -n "$file" ] || { echo "no dump in $dumps" > "$log"; fail "dumps"; return 1; }
    name="$(basename "$file")"
    rclone copy "$dumps" "${remote}db" --include '/lockte-*.dump' > "$log" 2>&1 || { fail "upload dumps"; return 1; }
    rclone copy "$src" "${remote}config" --backup-dir "${remote}config-old/$(date +%Y%m%d-%H%M%S)" \
        --filter '+ /.env' --filter '+ /appsettings.Production.json' --filter '+ /Caddyfile' \
        --filter '+ /compose.override.yaml' --filter '+ /fonts/**' --filter '- **' > "$log" 2>&1 || { fail "upload settings"; return 1; }
    if [ "$web" = 1 ]; then
        # the web app as it runs now; an empty folder here never empties the copy
        if ls "$dumps"/web/*.tar.gz > /dev/null 2>&1; then
            rclone sync "$dumps/web" "${remote}web" --include '/*.tar.gz' > "$log" 2>&1 || { fail "upload web app"; return 1; }
        fi
        if [ -d "$ca" ]; then   # the certificate authority of the https:// LAN address
            rclone copy "$ca" "${remote}config/caddy-pki" > "$log" 2>&1 || { fail "upload certificates"; return 1; }
        fi
    fi
    # the newest dump is read back against the local file
    rclone $check "$dumps" "${remote}db" --one-way --include "/$name" > "$log" 2>&1 || { fail "verify $name"; return 1; }
    # old copies go only while new dumps still arrive, so a stopped backup job never empties the remote
    if [ -n "$(find "$dumps" -maxdepth 1 -name 'lockte-*.dump' -mtime -2)" ]; then
        rclone delete "${remote}db" --min-age "${keep}d" --exclude "/$name" > "$log" 2>&1 || { fail "prune"; return 1; }
        rclone delete "${remote}config-old" --min-age "${keep}d" > "$log" 2>&1 || true   # not there until a setting changes
    fi
    report true "$name" ""
    touch "$status/offsite-ok"
    echo "$(date '+%F %T') offsite ok: $name"
}

vm_result() { # for /admin/monitor; nothing there yet, or the NAS away: the last one stays and grows old
    [ -n "$vm_status" ] && rclone copyto "$vm_status" "$status/vm.json" > /dev/null 2>&1
    return 0
}

case "${1:-}" in
    now) vm_result; send; exit $? ;;
esac
echo "off-site copy every new dump (checked every $every min), kept $keep days"
done_signature=""
while true; do
    vm_result
    current="$(signature)"
    # send on any change, and once a day anyway: that shows the Google sign-in still works
    if [ "$current" != "$done_signature" ] || [ -z "$(find "$status" -name offsite-ok -mmin -1440 2>/dev/null)" ]; then
        send && done_signature="$current"
    fi
    sleep "$(( every * 60 ))"
done
