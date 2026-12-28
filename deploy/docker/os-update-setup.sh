#!/usr/bin/env bash
# Turns on the "install updates" button of /admin/monitor. Once on the server, after install.sh:  sudo ~/lockte/os-update-setup.sh
# Run again after os-update.sh changes. Off: sudo systemctl disable --now lockte-os-update.path
set -euo pipefail
[ "$(id -u)" = 0 ] || { echo "run with sudo" >&2; exit 1; }

here="$(cd "$(dirname "$0")" && pwd)"
base=/var/lib/lockte-os-update
app_uid=1654   # the user "app" of the .NET image

install -m 755 -o root -g root "$here/os-update.sh" /usr/local/sbin/lockte-os-update
# the folders may exist already (docker made them for the mounts): only owner and mode change, so the running app sees it at once
mkdir -p "$base/request" "$base/status"
chown "$app_uid:$app_uid" "$base/request"
chmod 750 "$base/request"
chown root:root "$base" "$base/status"
chmod 755 "$base" "$base/status"

cat > /etc/systemd/system/lockte-os-update.service <<'UNIT'
[Unit]
Description=LOCKTE: install Ubuntu updates asked for on /admin/monitor

[Service]
Type=oneshot
ExecStart=/usr/local/sbin/lockte-os-update
TimeoutStartSec=45min
UNIT

cat > /etc/systemd/system/lockte-os-update.path <<UNIT
[Unit]
Description=LOCKTE: waits for an update request from /admin/monitor

[Path]
PathExists=$base/request/request

[Install]
WantedBy=multi-user.target
UNIT

# a request left from before the setup is dropped: nothing is installed until someone presses the button again
rm -rf -- "$base/request/request"
systemctl daemon-reload
systemctl enable --now lockte-os-update.path
echo 1 > "$base/status/agent"
echo "OK — the button is on: /admin/monitor, tab ความปลอดภัย"
