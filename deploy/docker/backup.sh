#!/bin/sh
# Nightly pg_dump of the LOCKTE database into /backups (the install folder's backups/), every dump of the last BACKUP_KEEP_DAYS days (7) is kept, then one dump per week (the newest of its week)
# for BACKUP_KEEP_WEEKS weeks (0 = none); anything older is deleted — but never the newest dump, however old.
# Once a week (RESTORE_TEST_DAY, 1 = Monday … 7 = Sunday) the new dump is restored into a scratch database and every table's
# rows are counted against the live one. Results for /admin/monitor go to /backups/status/*.json.
# Runs as the compose service "backup". By hand:
#   docker compose exec backup sh /backup.sh now            a dump now
#   docker compose exec backup sh /backup.sh restore-test   restore the newest dump and compare
set -eu
status=/backups/status
mkdir -p "$status"
RESTORE_TEST_DAY="${RESTORE_TEST_DAY:-7}"
BACKUP_KEEP_DAYS="${BACKUP_KEEP_DAYS:-7}"
BACKUP_KEEP_WEEKS="${BACKUP_KEEP_WEEKS:-0}"
scratch=lockte_restore_test

json_write() { # file, json — written whole, then moved, so the app never reads half a file
    printf '%s\n' "$2" > "$1.part" && mv "$1.part" "$1"
}

prune() { # every dump of the last KEEP_DAYS days; older: the newest of each week, for KEEP_WEEKS weeks; the rest goes
    limit=$(( BACKUP_KEEP_DAYS + BACKUP_KEEP_WEEKS * 7 ))
    newest=$(ls -1t /backups/lockte-*.dump 2>/dev/null | head -1)
    [ -n "$newest" ] || return 0
    find /backups -maxdepth 1 -name 'lockte-*.dump' ! -name "${newest##*/}" -mtime +"$limit" -print -delete
    seen=" "
    # a week that still has dumps among the recent ones already has its dump
    for f in $(find /backups -maxdepth 1 -name 'lockte-*.dump' -mtime -"$(( BACKUP_KEEP_DAYS + 1 ))"); do
        seen="$seen$(date -d "@$(stat -c %Y "$f")" +%G-%V) "
    done
    # newest first, so the first dump seen in a week is the one kept
    for f in $(find /backups -maxdepth 1 -name 'lockte-*.dump' -mtime +"$BACKUP_KEEP_DAYS" | sort -r); do
        [ "$f" = "$newest" ] && continue
        week=$(date -d "@$(stat -c %Y "$f")" +%G-%V)
        case "$seen" in *" $week "*) echo "$f"; rm -f "$f" ;; *) seen="$seen$week " ;; esac
    done
}

dump() { # kind: nightly | now
    started=$(date +%s)
    file="/backups/lockte-$(date +%Y%m%d-%H%M%S).dump"
    if pg_dump --format=custom --file="$file.part" 2> "$status/last-error.txt"; then
        mv "$file.part" "$file"
        bytes=$(stat -c %s "$file")
        json_write "$status/last-run.json" "{\"at\":\"$(date -Iseconds)\",\"ok\":true,\"kind\":\"$1\",\"file\":\"$(basename "$file")\",\"bytes\":$bytes,\"seconds\":$(( $(date +%s) - started ))}"
        echo "$(date '+%F %T') backup $file $(du -h "$file" | cut -f1)"
        rm -f "$status/last-error.txt"
    else
        rm -f "$file.part"
        error=$(tr '"\n\\' "' /" < "$status/last-error.txt" | cut -c1-300)
        json_write "$status/last-run.json" "{\"at\":\"$(date -Iseconds)\",\"ok\":false,\"kind\":\"$1\",\"error\":\"$error\",\"seconds\":$(( $(date +%s) - started ))}"
        echo "$(date '+%F %T') BACKUP FAILED: $error"
        return 1
    fi
    prune
}

counts() { # database → "schema.table count" per line, sorted (not monitor: it gains a row every minute)
    psql -d "$1" -Atc "select format('%I.%I', schemaname, relname) from pg_stat_user_tables where schemaname <> 'monitor' order by 1" | while read -r table; do
        echo "$table $(psql -d "$1" -Atc "select count(*) from $table")"
    done
}

restore_test() {
    started=$(date +%s)
    newest=$(ls -1t /backups/lockte-*.dump 2>/dev/null | head -1)
    if [ -z "$newest" ]; then
        json_write "$status/restore-test.json" "{\"at\":\"$(date -Iseconds)\",\"ok\":false,\"error\":\"no dump\"}"
        return 1
    fi
    dropdb --if-exists --force "$scratch"
    createdb "$scratch"
    ok=true; error=""
    if ! pg_restore --no-owner --dbname="$scratch" "$newest" 2> "$status/restore-error.txt"; then
        ok=false; error=$(tr '"\n\\' "' /" < "$status/restore-error.txt" | cut -c1-300)
    fi
    counts "$PGDATABASE" > "$status/.live"
    counts "$scratch" > "$status/.restored"
    tables=$(wc -l < "$status/.restored")
    rows=$(awk '{ s += $2 } END { print s + 0 }' "$status/.restored")
    mismatches=$(diff "$status/.live" "$status/.restored" | grep '^[<>]' | head -20 | tr '"\n' "' " | sed 's/ *$//')
    [ -n "$mismatches" ] && ok=false
    dropdb --if-exists --force "$scratch"
    rm -f "$status/.live" "$status/.restored" "$status/restore-error.txt"
    json_write "$status/restore-test.json" "{\"at\":\"$(date -Iseconds)\",\"ok\":$ok,\"file\":\"$(basename "$newest")\",\"tables\":$tables,\"rows\":$rows,\"seconds\":$(( $(date +%s) - started )),\"error\":\"$error\",\"mismatches\":\"$mismatches\"}"
    echo "$(date '+%F %T') restore test of $(basename "$newest"): ok=$ok tables=$tables rows=$rows"
}

case "${1:-}" in
    now) dump now; exit 0 ;;
    restore-test) restore_test; exit 0 ;;
esac
echo "backups at $BACKUP_AT every day, kept $BACKUP_KEEP_DAYS days; restore test on day $RESTORE_TEST_DAY of the week"
while true; do
    if [ "$(date +%H:%M)" = "$BACKUP_AT" ]; then
        if dump nightly && [ "$(date +%u)" = "$RESTORE_TEST_DAY" ]; then restore_test || true; fi
        sleep 61
    fi
    sleep 20
done
