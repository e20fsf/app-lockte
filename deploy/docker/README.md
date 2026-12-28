# ติดตั้งระบบ Lockte บน Ubuntu (container)

ใช้แทน `Install-Lockte.ps1` / `Build-Package.ps1` (IIS + SQL Server) ตั้งแต่ย้ายไป PostgreSQL ใช้ทั้งติดตั้งครั้งแรกและอัปเดต

## สิ่งที่อยู่ในชุดนี้

| service | ทำอะไร |
|---|---|
| `db` | PostgreSQL 17 ข้อมูลอยู่ใน volume `lockte_pgdata` ไม่เปิดพอร์ตออกนอกเครื่อง |
| `app` | เว็บแอป (image `lockte-web:<รุ่น>`) มี Chromium สำหรับพิมพ์ PDF และฟอนต์ TH Sarabun New อยู่ใน image แล้ว key ของ cookie login อยู่ใน volume `lockte_keys` อัปเดตแล้ว user ไม่หลุด |
| `proxy` | Caddy รับพอร์ต 80 (และ 443 ถ้าเปิด HTTPS) ส่งต่อให้แอป |
| `backup` | `pg_dump` ทุกคืนตาม `BACKUP_AT` (ค่าตั้งต้น 02:00) ลงโฟลเดอร์ `backups/` เก็บ `BACKUP_KEEP_DAYS` วัน (ค่าตั้งต้น 7) |

## เครื่องที่ต้องมี

- Ubuntu (ทดสอบบน 26.04) RAM **8 GB แบบคงที่** (ปิด Dynamic Memory ใน Hyper-V) — ตอน build image และพิมพ์รายงานพร้อมกันใช้หน่วยความจำมาก 2 GB ไม่พอ
- Docker และ docker compose (`sudo apt install docker.io docker-compose-v2`) user ที่ติดตั้งต้องอยู่ในกลุ่ม `docker`
- เครื่องต้องต่ออินเทอร์เน็ตได้ตอน build (ดึง image .NET/PostgreSQL/Caddy, แพ็กเกจ NuGet, Chromium)
- firewall (ufw) เปิดแค่ 22/80/443

## ติดตั้งครั้งแรก

```bash
git clone https://github.com/e20fsf/app-lockte.git ~/src/app-lockte   # หรือคัดลอกโฟลเดอร์ซอร์สมาเอง
~/src/app-lockte/deploy/docker/install.sh --reset-admin
```

- สคริปต์สร้างโฟลเดอร์ `~/lockte` (เปลี่ยนได้ด้วย `--dir`) และสร้าง `.env` ที่มีรหัสผ่านฐานข้อมูลแบบสุ่ม **เก็บสำเนา `.env` ไว้ที่ปลอดภัย** ถ้าหายจะเปิดฐานข้อมูลเดิมไม่ได้
- `--reset-admin` ถามรหัสชั่วคราวของ `admin` 2 ครั้ง (ไม่แสดงบนจอ) ตอน login ครั้งแรกระบบบังคับให้เปลี่ยน
- สคริปต์จบด้วยการตรวจการพิมพ์ PDF (`/health/reports`) ถ้าได้ `"ok":true` แปลว่า Chromium และฟอนต์ใช้ได้

## ตั้งค่า

ไฟล์ใน `~/lockte` (สคริปต์ไม่เขียนทับเมื่ออัปเดต):

| ไฟล์ | ใช้ทำอะไร |
|---|---|
| `.env` | รหัสผ่านฐานข้อมูล, รุ่นที่ใช้อยู่ (`LOCKTE_VERSION`), เวลา backup |
| `appsettings.Production.json` | ค่าเดียวกับบน IIS เดิม: `Employer:*` ที่อยู่/เบอร์โทร/เลขประกันสังคม, `PurchLetterhead`, `Auth:IdleTimeoutMinutes` ฯลฯ (ห้าม commit) |
| `Caddyfile` | ค่าตั้งต้น HTTP พอร์ต 80 — เปิด HTTPS ดูหัวข้อถัดไป |
| `fonts/` | **Angsana New** — ฟอนต์ลิขสิทธิ์ Microsoft จึงไม่อยู่ใน image/repo คัดลอก `angsana.ttc` (หรือ `angsa*.ttf`) จาก `C:\Windows\Fonts` ของเครื่อง Windows ที่มีสิทธิ์ใช้ มาใส่โฟลเดอร์นี้ ถ้าไม่มี เอกสารพิมพ์เป็น TH Sarabun New และ log เตือน `Font Angsana New is NOT installed` |

แก้ไฟล์แล้วให้เริ่มแอปใหม่: `cd ~/lockte && docker compose up -d --force-recreate app`

## เปิด HTTPS

ใช้ CA ของ Caddy เอง (`tls internal`) ไม่ต้องซื้อใบรับรอง Caddy ต่ออายุใบรับรองของเว็บเอง แต่ทุกเครื่องที่เปิดเว็บต้องเชื่อ root certificate ของ Caddy (อายุ 10 ปี อยู่ใน volume `lockte_caddy-data` อย่าลบ volume นี้)

1. แก้ `~/lockte/Caddyfile` ตามตัวอย่างในไฟล์ ใส่ IP หรือชื่อเครื่องที่ user พิมพ์ แล้ว `docker compose restart proxy`
2. เอา root certificate ออกมา: `docker compose cp proxy:/data/caddy/pki/authorities/local/root.crt ./lockte-root.crt`
3. ติดตั้งบนเครื่อง Windows ทุกเครื่อง (Chrome/Edge ใช้ที่เก็บของ Windows) — ทีละเครื่อง: PowerShell แบบ Administrator `certutil -addstore -f Root lockte-root.crt` หรือทั้งโดเมนผ่าน Group Policy (Computer Configuration → Policies → Windows Settings → Security Settings → Public Key Policies → Trusted Root Certification Authorities) — Firefox ต้องนำเข้าเองหรือเปิด `security.enterprise_roots.enabled`
4. เปิด `https://<IP>/` ต้องไม่มีคำเตือนใบรับรอง ลิงก์ `http://` เดิมจะถูกส่งต่อไป HTTPS เอง

เพิ่มพอร์ต HTTPS อื่น (เช่น 8080) คู่กับ 443: ใส่ที่อยู่เพิ่มในบรรทัดเดียวกันของ `Caddyfile` (`https://<IP>, https://<IP>:8080 {`) แล้วเปิดพอร์ตใน `~/lockte/compose.override.yaml` (install.sh ไม่เขียนทับไฟล์นี้)

```yaml
services:
  proxy:
    ports:
      - "8080:8080"
```

ให้พิมพ์ `http://<IP>:8080` แล้วถูกส่งต่อไป `https://<IP>:8080` ด้วย ใส่ในบล็อก `{ ... }` บนสุดของ `Caddyfile` — **ระบุพอร์ต HTTPS ทีละพอร์ต** (`servers :8080 {` และ `servers :443 {`) ห้ามใช้ `servers { ... }` ไม่ระบุพอร์ต เพราะจะครอบพอร์ต 80 ด้วย แล้ว Cloudflare Tunnel ที่เข้ามาทาง HTTP ธรรมดาถูกส่งไป https ไม่จบ:

```
servers :8080 {
	listener_wrappers {
		http_redirect
		tls
	}
}
```

แล้ว `docker compose up -d proxy` — พอร์ตที่ Docker เปิดไม่ผ่าน ufw จึงเข้าได้ทันทีโดยไม่ต้อง `ufw allow`

## ชื่อเว็บผ่าน Cloudflare (ใบรับรองฟรี ไม่ต้องเปิดพอร์ตที่ router)

ใช้ Cloudflare Tunnel: container `cloudflared` ต่อออกไปหา Cloudflare เอง Cloudflare เป็นผู้ถือใบรับรองและต่ออายุให้ ผู้ใช้พิมพ์ `https://lockte-app.shun.co.th` ได้เลยไม่ต้องมีเลขพอร์ต
ชื่อต้องเป็นชั้นเดียวใต้โดเมน (`xxx.shun.co.th`) เพราะใบรับรองฟรีของ Cloudflare ไม่ครอบชื่อสองชั้น และคนในโรงงานที่ใช้ชื่อนี้จะวิ่งผ่านอินเทอร์เน็ต — ที่อยู่ `https://<IP>` เดิมยังใช้ได้เมื่อเน็ตล่ม

1. Cloudflare → Zero Trust → Networks → Tunnels → Create tunnel (Cloudflared) ตั้งชื่อ `lockte` — ก๊อป **token** จากคำสั่งที่หน้านั้นแสดง
2. Public Hostname: Subdomain `lockte-app` Domain `shun.co.th` Service `HTTP` `proxy:80` (Cloudflare สร้าง DNS record ให้เอง)
3. บนเซิร์ฟเวอร์ เพิ่มใน `~/lockte/.env` (พิมพ์เอง อย่าส่ง token ทางแชต): `COMPOSE_PROFILES=tunnel` และ `TUNNEL_TOKEN=<token>`
4. เพิ่ม site ในตัวอย่างของ `Caddyfile` (หัวข้อ "Cloudflare Tunnel") ไว้เหนือ site `http://` เดิม แล้ว `docker compose up -d`
5. เปิด `https://lockte-app.shun.co.th` — `docker compose logs cloudflared` ต้องขึ้น "Registered tunnel connection"

`X-Forwarded-Proto https` จำเป็น: Caddy เห็นว่ารับมาทาง HTTP แต่ผู้ใช้เข้า HTTPS ถ้าไม่ใส่ แอปจะเด้งไป https ซ้ำไม่รู้จบ และ cookie login ไม่ปลอดภัย
`X-Forwarded-For` อ่านจาก `Cf-Connecting-Ip` เพื่อให้ audit และ access log เห็น IP จริงของผู้ใช้

## ล้างรุ่นเก่า (image)

ทุกครั้งที่ติดตั้ง `install.sh` สร้าง image ใหม่ (ราว 1.6 GB) — ปล่อยไว้ 15 รุ่นกินดิสก์ 80 GB ใน 1 สัปดาห์ สคริปต์จึงเก็บ**รุ่นที่ใช้อยู่กับรุ่นก่อนหน้า**ไว้ย้อนกลับ ลบรุ่นเก่ากว่านั้นกับ layer ที่ไม่มีใครใช้เอง (ไม่แตะ volume ฐานข้อมูล/key/backup) ตรวจพื้นที่: `docker system df` และ `df -h /`

## อัปเดตเวอร์ชัน

```bash
cd ~/src/app-lockte && git pull
deploy/docker/install.sh
```

สคริปต์ backup ฐานข้อมูลก่อน (`backups/lockte-<เวลา>.dump`) แล้ว build image รุ่นใหม่ เริ่มแอปใหม่ (แอปปรับตารางเองตอนเริ่ม) และตรวจซ้ำ ถ้ารุ่นใหม่มีปัญหา ย้อนกลับได้โดยแก้ `LOCKTE_VERSION` ใน `.env` เป็นรุ่นก่อน (`docker images lockte-web` ดูรุ่นที่มี) แล้ว `docker compose up -d` — ถ้ารุ่นใหม่เปลี่ยนตารางไปแล้ว ต้อง restore backup ก่อนอัปเดตด้วย

## สำรองและกู้ข้อมูล

- backup อัตโนมัติทุกคืนอยู่ที่ `~/lockte/backups/` **ต้องคัดลอกออกนอก VM ด้วย** — ดูหัวข้อ [สำรองขึ้น Google Drive](#สำรองขึ้น-google-drive)
- เก็บทุกไฟล์ของ `BACKUP_KEEP_DAYS` วันล่าสุด (ค่าตั้งต้น 7) ถ้าต้องการเก็บสัปดาห์ละ 1 ไฟล์ต่อจากนั้นให้ตั้ง `BACKUP_KEEP_WEEKS` (ค่าตั้งต้น 0) ไฟล์ล่าสุดไม่ถูกลบแม้เก่าเกินกำหนด ที่เกินลบทันทีหลัง backup ทุกครั้ง (ทั้งรอบ 02:00 และที่สั่งเอง/ก่อนอัปเดต)
- backup ทันที: `cd ~/lockte && docker compose exec backup sh /backup.sh now`
- ทดสอบกู้คืนทุกสัปดาห์เอง (`RESTORE_TEST_DAY` ค่าตั้งต้น 7 = วันอาทิตย์ หลัง backup): กู้ไฟล์ล่าสุดลงฐานข้อมูลชั่วคราว `lockte_restore_test` เทียบจำนวนแถวทุกตารางกับของจริง แล้วลบทิ้ง ผลแสดงที่ `/admin/monitor` แท็บ Backup — สั่งเองได้: `docker compose exec backup sh /backup.sh restore-test`
- กู้คืน (ทับข้อมูลทั้งหมด หยุดแอปก่อน):
  ```bash
  cd ~/lockte && docker compose stop app
  docker compose exec -T db dropdb -U lockte --force lockte
  docker compose exec -T db createdb -U lockte lockte
  docker compose exec -T db pg_restore -U lockte -d lockte --no-owner < backups/lockte-<เวลา>.dump
  docker compose start app
  ```
- นอกจากฐานข้อมูล ให้สำรอง `~/lockte/.env` และ `~/lockte/appsettings.Production.json`

## สำรองขึ้น Google Drive

service `offsite` ส่งไฟล์ `backups/*.dump` กับค่าตั้ง (`.env`, `appsettings.Production.json`, `Caddyfile`, `compose.override.yaml`, `fonts/`) ขึ้น Google Drive โฟลเดอร์ `lockte-backup` โดย**เข้ารหัสทั้งเนื้อไฟล์และชื่อไฟล์** (rclone crypt) ส่งเมื่อมี dump ใหม่ (ตรวจทุก 15 นาที) อ่านกลับมาตรวจ checksum และเก็บ 90 วัน (`OFFSITE_KEEP_DAYS` ใน `.env`)

**ต้องเก็บไว้นอกเซิร์ฟเวอร์ (เช่น password manager): รหัสเข้ารหัส, Google client id และ client secret** ถ้ารหัสหาย ไฟล์บน Drive เปิดไม่ได้ และถ้าใช้ client id อื่น rclone จะมองไม่เห็นไฟล์เดิม

### ตั้งครั้งแรก

1. ที่ [Google Cloud Console](https://console.cloud.google.com/) ล็อกอินด้วยบัญชีที่จะเก็บสำรอง สร้าง project ใหม่ แล้วเปิด **Google Drive API** (APIs & Services → Enable APIs and services)
2. ตั้ง OAuth consent screen (Google Auth Platform): ใส่ชื่อแอปและอีเมล เลือก Audience = **External** แล้วกด **Publish app** — ถ้าค้างเป็น Testing สิทธิ์จะหมดอายุทุก 7 วัน
3. Clients → Create client → ประเภท **Desktop app** จด client id กับ client secret
4. จาก PowerShell บน PC ต่อเข้าเซิร์ฟเวอร์พร้อมส่งต่อพอร์ตสำหรับล็อกอิน: `ssh -L 53682:127.0.0.1:53682 <user>@<เซิร์ฟเวอร์>`
5. บนเซิร์ฟเวอร์: `~/lockte/offsite-setup.sh` ตอบตามที่ถาม แล้วเปิดลิงก์ `http://127.0.0.1:53682/...` ในเบราว์เซอร์ของ PC (ถ้า Google เตือนว่าแอปยังไม่ได้ยืนยัน เป็นแอปของเราเอง กด Advanced → Go to …)
6. ท้ายสุดต้องขึ้น `offsite ok: lockte-….dump`

### ตรวจและสั่งเอง

```bash
cd ~/lockte && docker compose ps offsite                     # healthy = ส่งสำเร็จภายใน 26 ชั่วโมง
cat ~/lockte/backups/status/offsite.json                     # ผลครั้งล่าสุด
docker compose exec offsite sh /offsite.sh now               # ส่งทันที
```

หน้า `/admin/monitor` (แท็บ Backup) แสดงและแจ้งเตือนเมื่อสำเนา Google Drive, NAS หรือ VM ล้มเหลวหรือไม่มีผลใหม่ (26 ชั่วโมง, VM 8 วัน) — สำรองทั้ง VM: [../hyperv/README.md](../hyperv/README.md)

### กู้ขึ้นเครื่องใหม่

เครื่องใหม่เตรียม Docker ตาม "เครื่องที่ต้องมี" และเอาซอร์สมาไว้ที่ `~/src/app-lockte` แล้ว ssh เข้าแบบข้อ 4

```bash
~/src/app-lockte/deploy/docker/offsite-setup.sh              # ใช้ client id/secret และรหัสเข้ารหัสชุดเดิม
~/src/app-lockte/deploy/docker/offsite-setup.sh fetch ~/restore
cp -r ~/restore/config/. ~/lockte/
```

**ถ้าเป็นการซ้อม** (ระบบจริงยังทำงานอยู่): แก้ `~/lockte/.env` ใส่ `#` หน้าบรรทัด `COMPOSE_PROFILES` ก่อนทำต่อ ไม่งั้นเครื่องซ้อมจะเข้า Cloudflare Tunnel เดียวกับเครื่องจริง (ผู้ใช้บางส่วนถูกส่งเข้าเครื่องซ้อม) และส่งสำรองปนขึ้น Drive

```bash
~/src/app-lockte/deploy/docker/install.sh
cd ~/lockte && docker compose stop app
docker compose exec -T db dropdb -U lockte --force lockte
docker compose exec -T db createdb -U lockte lockte
docker compose exec -T db pg_restore -U lockte -d lockte --no-owner < ~/restore/lockte-<เวลา>.dump
docker compose up -d
```

## สำรองไป NAS

service `nas` ส่งไป `\\172.31.255.99\home\lockte-data` เมื่อมี dump ใหม่หรือเว็บเปลี่ยนรุ่น (ตรวจทุก 15 นาที) **ไม่เข้ารหัส** เปิดอ่านจาก Windows ได้เลย จึงต้องจำกัดคนเข้าบัญชี NAS นี้

| โฟลเดอร์ | เนื้อหา |
|---|---|
| `db/` | dump ฐานข้อมูล เก็บ 7 วัน (`NAS_KEEP_DAYS`) ไฟล์ล่าสุดไม่ถูกลบ |
| `config/` | `.env`, `appsettings.Production.json`, `Caddyfile`, `compose.override.yaml`, `fonts/`, `caddy-pki/` |
| `web/` | `source-<รุ่น>.tar.gz` และ `image-<รุ่น>.tar.gz` ของรุ่นที่ใช้อยู่ |

ตั้งครั้งแรก (บนเซิร์ฟเวอร์ ถามบัญชีและรหัสของ NAS): `~/lockte/offsite-setup.sh nas` — สำเร็จจะขึ้น `offsite ok: lockte-….dump`

ตรวจ: `cd ~/lockte && docker compose ps nas` (healthy = ส่งสำเร็จภายใน 26 ชั่วโมง) · ผลล่าสุด `backups/status/nas/offsite.json` · ส่งทันที `docker compose exec nas sh /offsite.sh now`

**กู้จาก NAS:** คัดลอกโฟลเดอร์ `lockte-data` ไปที่เครื่องใหม่ (เช่น `scp -r` เป็น `~/restore`) แล้ว

```bash
mkdir -p ~/lockte ~/src/app-lockte && cp -r ~/restore/config/. ~/lockte/
tar -xzf ~/restore/web/source-*.tar.gz -C ~/src/app-lockte
gunzip -c ~/restore/web/image-*.tar.gz | docker load
grep LOCKTE_VERSION ~/lockte/.env                   # ต้องตรงกับชื่อไฟล์ image
~/src/app-lockte/deploy/docker/install.sh --no-build
cd ~/lockte && docker compose cp caddy-pki/. proxy:/data/caddy/pki/ && docker compose restart proxy   # ใบรับรอง https ใน LAN ชุดเดิม
```

แล้วกู้ dump ล่าสุดจาก `~/restore/db/` ด้วยคำสั่ง restore ในหัวข้อ "สำรองและกู้ข้อมูล" (การซ้อม: ปิด `COMPOSE_PROFILES` ใน `~/lockte/.env` ก่อนรัน `install.sh`)

## ประวัติการแก้ไข (audit)

ประวัติการแก้ไข การ login และงานต่าง ๆ (ตาราง `audit.History`) เก็บไว้ `AUDIT_RETENTION_DAYS` วัน (ค่าตั้งต้น 60) แอปลบแถวที่เก่ากว่านั้นวันละครั้งหลัง 03:00 (หลัง backup 02:00 ของที่ลบจึงยังอยู่ใน backup อีก 7 วัน) ใส่ `AUDIT_RETENTION_DAYS=0` ใน `.env` = เก็บตลอด

## สถานะเซิร์ฟเวอร์ (`/admin/monitor`)

เปิดได้เฉพาะ admin (เมนูชื่อผู้ใช้ → "สถานะเซิร์ฟเวอร์") แบ่งแท็บ ภาพรวม / ความปลอดภัย / ฐานข้อมูล / Backup / แอป / เซิร์ฟเวอร์ / กราฟและแจ้งเตือน

- แอปเก็บค่า CPU, RAM, ดิสก์, ขนาดฐานข้อมูล ฯลฯ ทุก 1 นาทีลง schema `monitor` (เก็บ 30 วัน) และประวัติ login พร้อม IP (เก็บ 60 วัน)
- อ่านจากเครื่องแบบอ่านอย่างเดียว: access log ของ Caddy (volume `caddy-logs`), `/var/lib/update-notifier` (OS update), `/boot` (kernel ที่รอรีบูต)
- ใบรับรอง HTTPS: ใส่ `LOCKTE_TLS_CHECK=proxy:443` ใน `.env` เมื่อเปิด HTTPS แล้ว
- คำสั่งที่ช้าที่สุด: ใช้ `pg_stat_statements` (install.sh สร้างให้)
- Caddyfile ที่มีอยู่แล้วจะไม่ถูกเขียนทับ ถ้าต้องการ access log ให้เพิ่ม snippet `(access_log)` จาก `deploy/docker/Caddyfile` และใส่ `import access_log` ในแต่ละ site

### ปุ่มติดตั้ง OS update (แท็บความปลอดภัย)

เปิดใช้ครั้งเดียวบนเซิร์ฟเวอร์ (หลัง `install.sh`): `sudo ~/lockte/os-update-setup.sh`

- แอปไม่มีสิทธิ์บนเครื่อง: ปุ่มแค่สร้างไฟล์ `/var/lib/lockte-os-update/request/request` แล้ว systemd (`lockte-os-update.path`) รัน `/usr/local/sbin/lockte-os-update` เป็น root โดยไม่อ่านเนื้อในไฟล์
- สคริปต์สำรองฐานข้อมูลก่อน (สำรองไม่ได้ = ไม่ติดตั้ง) แล้ว `apt-get update` และ `apt-get upgrade --with-new-pkgs` — ไม่ลบแพ็กเกจ ไม่รีบูตเอง
- ดูผลที่หน้าเว็บ หรือ `/var/lib/lockte-os-update/status/log.txt` · แก้สคริปต์แล้วต้องรัน setup ซ้ำ
- ปิด: `sudo systemctl disable --now lockte-os-update.path`

### แจ้งเตือน

ตรวจทุกนาที: ดิสก์ > 85%, RAM > 90%, CPU เฉลี่ย 10 นาที > 90%, ต่อฐานข้อมูลไม่ได้, backup เก่ากว่า 26 ชั่วโมงหรือล้มเหลว, ทดสอบกู้คืนไม่ผ่าน, login ผิด ≥ 20 ครั้ง/ชั่วโมง, นาฬิกาคลาด > 5 วินาที — แสดงบนหน้าเสมอ ส่งออกเมื่อตั้งช่องทางใน `appsettings.Production.json` (แจ้งซ้ำทุก 6 ชั่วโมงถ้ายังไม่หาย และแจ้งเมื่อหาย):

```json
"Monitor": {
  "Alerts": {
    "SmtpHost": "smtp.gmail.com", "SmtpPort": 587, "SmtpUser": "…", "SmtpPassword": "…",
    "From": "lockte@…", "To": "it@…, manager@…",
    "TelegramBotToken": "…", "TelegramChatId": "…",
    "DiskPercent": 85, "MemoryPercent": 90, "FailedLoginsPerHour": 20
  }
}
```

ใส่เฉพาะช่องทางที่ใช้ แล้ว `docker compose up -d --force-recreate app` และกด "ส่งข้อความทดสอบ" ในแท็บกราฟและแจ้งเตือน

## คำสั่งที่ใช้บ่อย

| | |
|---|---|
| ดูสถานะ | `cd ~/lockte && docker compose ps` |
| ดู log แอป | `docker compose logs -f --tail 200 app` |
| ลืมรหัส admin | `docker compose exec app dotnet /app/Lockte.Web.dll reset-admin` |
| สถานะเซิร์ฟเวอร์ (CPU, RAM, ดิสก์, ฐานข้อมูล, backup) | เข้าระบบเป็น admin แล้วเปิด `/admin/monitor` (เมนูชื่อผู้ใช้ → "สถานะเซิร์ฟเวอร์") |
| ตรวจการพิมพ์ PDF | `docker compose exec app curl -s http://localhost:8080/health/reports` |
| เข้า psql | `docker compose exec db psql -U lockte lockte` |

## ย้ายข้อมูลจาก SQL Server (ครั้งเดียว)

ดู [cutover-checklist.md](cutover-checklist.md)
