#!/bin/sh
# Nightly pg_dump of the LOCKTE database into /backups (the install folder's backups/), kept BACKUP_KEEP_DAYS days.
# Runs as the compose service "backup". A dump made now: docker compose exec backup sh /backup.sh now
set -eu
dump() {
    file="/backups/lockte-$(date +%Y%m%d-%H%M%S).dump"
    pg_dump --format=custom --file="$file.part" && mv "$file.part" "$file"
    echo "$(date '+%F %T') backup $file $(du -h "$file" | cut -f1)"
    find /backups -name 'lockte-*.dump' -mtime +"$BACKUP_KEEP_DAYS" -print -delete
}
if [ "${1:-}" = now ]; then dump; exit 0; fi
echo "backups at $BACKUP_AT every day, kept $BACKUP_KEEP_DAYS days"
while true; do
    if [ "$(date +%H:%M)" = "$BACKUP_AT" ]; then dump || echo "$(date '+%F %T') BACKUP FAILED"; sleep 61; fi
    sleep 20
done
