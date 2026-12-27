#!/usr/bin/env bash
# Connects this server to Google Drive for the encrypted off-site backup, or fetches the copies back.
#   ./offsite-setup.sh                 connect (asks for the Google client id/secret and the encryption password)
#   ./offsite-setup.sh nas             copy to the NAS as well (asks for the NAS account; NAS_HOST, default 172.31.255.99)
#   ./offsite-setup.sh fetch <folder>  download the settings and the newest dump into <folder>
# Steps in the Google console and how to restore: README.md, "สำรองขึ้น Google Drive".
set -euo pipefail

dir="${LOCKTE_DIR:-$HOME/lockte}"
image=rclone/rclone:1
conf="$dir/rclone"
mkdir -p "$conf"; chmod 700 "$conf"

rc() { docker run --rm -i -v "$conf:/config/rclone" "$@"; }

connect() {
    local client_id client_secret pw pw2 obscured
    echo "Google OAuth client (type \"Desktop app\") of your own Google Cloud project:"
    read -rp "  client id: " client_id
    read -rsp "  client secret (not shown): " client_secret; echo
    echo "Encryption password. KEEP IT OUTSIDE THIS SERVER: without it the copies cannot be opened."
    read -rsp "  password (12+ characters, not shown): " pw; echo
    read -rsp "  again: " pw2; echo
    [ "$pw" = "$pw2" ] || { echo "the two passwords differ" >&2; exit 1; }
    [ "${#pw}" -ge 12 ] || { echo "use 12 characters or more" >&2; exit 1; }

    echo
    echo "A link http://127.0.0.1:53682/auth?... appears next. Open it in the browser of the PC you are typing on"
    echo "(this SSH session must have been started with: ssh -L 53682:127.0.0.1:53682 ...)."
    # drive.file: rclone sees only the files it made itself, nothing else in the Drive
    rc --network host "$image" config create gdrive drive client_id "$client_id" client_secret "$client_secret" scope drive.file > /dev/null

    obscured="$(printf '%s' "$pw" | rc "$image" obscure -)"
    printf '[secret]\ntype = crypt\nremote = gdrive:lockte-backup\npassword = %s\n' "$obscured" |
        rc --entrypoint sh "$image" -c 'cat >> /config/rclone/rclone.conf'
    rc "$image" mkdir secret:db
    echo "connected"
}

connect_nas() {
    local host="${NAS_HOST:-172.31.255.99}" user pw obscured
    echo "Account on the NAS $host (the same one that sees its \"home\" folder):"
    read -rp "  user: " user
    read -rsp "  password (not shown): " pw; echo
    obscured="$(printf '%s' "$pw" | rc "$image" obscure -)"
    printf '[nas]\ntype = smb\nhost = %s\nuser = %s\npass = %s\n' "$host" "$user" "$obscured" |
        rc --entrypoint sh "$image" -c 'cat >> /config/rclone/rclone.conf'
    if ! rc "$image" mkdir nas:home/lockte-data/db; then
        rc "$image" config delete nas
        echo "cannot write to the NAS: check the user and password, then run this again" >&2; exit 1
    fi
    echo "connected"
}

configured() { docker run --rm -v "$conf:/c" --entrypoint grep "$image" -qs "^\[$1\]" /c/rclone.conf; }

enable() { # profile = service name
    cd "$dir"
    [ -f .env ] && grep -q "^  $1:" compose.yaml 2>/dev/null || return 0
    local profiles
    profiles="$(grep '^COMPOSE_PROFILES=' .env | cut -d= -f2- | tr -d '"' || true)"
    case ",$profiles," in *",$1,"*) ;; *) profiles="${profiles:+$profiles,}$1" ;; esac
    if grep -q '^COMPOSE_PROFILES=' .env; then sed -i "s/^COMPOSE_PROFILES=.*/COMPOSE_PROFILES=$profiles/" .env
    else printf 'COMPOSE_PROFILES=%s\n' "$profiles" >> .env; fi
    docker compose up -d --no-deps "$1" app   # the app too: /admin/monitor then expects this copy
    docker compose exec -T "$1" sh /offsite.sh now
}

fetch() {
    local out newest
    mkdir -p "$1"; out="$(cd "$1" && pwd)"
    rc -v "$out:/out" "$image" copy secret:config /out/config
    newest="$(rc "$image" lsf secret:db --include '/lockte-*.dump' | sort | tail -1)"
    [ -n "$newest" ] || { echo "no dump on Google Drive" >&2; exit 1; }
    rc -v "$out:/out" "$image" copyto "secret:db/$newest" "/out/$newest"
    echo "settings in $out/config, newest dump $out/$newest"
}

case "${1:-}" in
    "") if configured secret; then
            echo "already connected ($conf/rclone.conf): delete that file to start again"
        else connect; fi
        enable offsite ;;
    nas) if configured nas; then
            echo "the NAS account is already set ($conf/rclone.conf)"
        else connect_nas; fi
        if [ -f "$dir/.env" ]; then
            "$(dirname "$0")/save-web.sh"
            enable nas
        fi ;;
    fetch) [ $# -eq 2 ] || { echo "usage: $0 fetch <folder>" >&2; exit 2; }; fetch "$2" ;;
    *) echo "usage: $0 [nas | fetch <folder>]" >&2; exit 2 ;;
esac
