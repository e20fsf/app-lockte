# เช็กลิสต์ย้ายระบบจริง: SQL Server (IIS) → PostgreSQL (Ubuntu container)

ทำตามลำดับ ติ๊กทีละข้อ ระบบเดิม (IIS + SQL Server `Lockte` ที่ 172.31.255.15) ยังใช้งานต่อจนถึงขั้น C และ**ไม่ถูกเขียน**ระหว่างย้าย เครื่องมือคัดลอกอ่านอย่างเดียว ถ้าเกิดปัญหา ให้กลับไปใช้ระบบเดิมได้ทันที (ขั้น E)

## A. เตรียมล่วงหน้า (ทำได้ทุกเมื่อ ไม่กระทบผู้ใช้)

- [ ] VM Ubuntu RAM 8 GB แบบคงที่ ติดตั้ง docker แล้ว `install.sh` ผ่าน (ได้ `"ok":true` ตอนตรวจ PDF)
- [ ] ใส่ฟอนต์ Angsana New ใน `~/lockte/fonts/` แล้ว `docker compose up -d --force-recreate app` — log ต้องไม่มี `Font Angsana New is NOT installed`
- [ ] คัดลอกค่าจาก `C:\Lockte\config\appsettings.Production.json` บน server เดิม (ยกเว้น `ConnectionStrings` และ `Reports`) ไปใส่ `~/lockte/appsettings.Production.json`
- [ ] เก็บสำเนา `~/lockte/.env` ไว้ที่ปลอดภัย (มีรหัสผ่านฐานข้อมูล)
- [ ] ตั้งการคัดลอก `~/lockte/backups/` ออกนอก VM
- [ ] **ซ้อมย้าย** (ทำซ้ำได้): บน PC ที่เข้าถึงทั้งสองฝั่งได้ รันคำสั่งในขั้น B ข้อ 4–5 ไปที่ฐานข้อมูลของ container แล้วเปิดเว็บตรวจตามขั้น B ข้อ 6 ผลทุกตารางต้อง "ตรง"
- [ ] นัดวันเวลาที่ไม่มีคนใช้ระบบ (ใช้เวลาจริงไม่ถึงชั่วโมง: คัดลอก+เทียบ ~525,000 แถวราว 5–10 นาที) แจ้งผู้ใช้ล่วงหน้า
- [ ] ตกลงชื่อที่ผู้ใช้จะเปิด (IP ของ VM ใหม่ หรือย้ายชื่อ DNS/ทางลัดเดิมมาที่ VM ใหม่)

## B. วันย้าย

1. [ ] แจ้งผู้ใช้ให้ออกจากระบบ แล้ว**หยุดแอปเดิม** บน server เดิม (PowerShell แบบ Administrator): `Stop-WebAppPool Lockte` — ตั้งแต่ตอนนี้ไม่มีใครเขียน SQL Server
2. [ ] backup SQL Server `Lockte` แบบ full เก็บไว้ (ทางกลับ)
3. [ ] บน VM ใหม่ หยุดแอประหว่างคัดลอก แล้วเปิดทางให้ PC เข้าฐานข้อมูลชั่วคราว:
   ```bash
   cd ~/lockte && docker compose stop app
   docker inspect -f '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}' lockte-db-1   # IP ของ db
   ```
   บน PC: `ssh -N -L 15433:<IP ของ db>:5432 <user>@<VM ใหม่>` (เปิดค้างไว้)
4. [ ] บน PC (Windows ที่มี .NET 10 SDK และ repo) คัดลอก:
   ```powershell
   dotnet run --project src/Lockte.Migration -- copy-sqlserver `
     --from "Server=172.31.255.15;Database=Lockte;User Id=<login>;Password=<…>;TrustServerCertificate=true;ApplicationIntent=ReadOnly" `
     --to "Host=localhost;Port=15433;Database=lockte;Username=lockte;Password=<POSTGRES_PASSWORD ใน .env>" `
     --confirm lockte --out C:\lockte-cutover
   ```
   - [ ] ทุกตาราง "ตรง" และบรรทัดสุดท้ายเป็น "ตรงกันทุกแถว" (รายงานอยู่ที่ `C:\lockte-cutover\copy-sqlserver.md` — มีชื่อคนจริง ห้ามใส่ git)
   - ถ้าขึ้น "โครงสร้างสองฝั่งไม่ตรงกัน" แปลว่า SQL Server ไม่ใช่รุ่นที่โค้ดนี้แปลงมา — หยุด แจ้งทีมพัฒนา (ระบบเดิมยังใช้ได้ เปิด app pool กลับ)
5. [ ] ตั้งธงเปิดใช้งานจริง (กันเครื่องมือย้ายข้อมูลรันทับ): รันคำสั่งเดิมอีกครั้งด้วย `--verify-only --mark-go-live` — ต้องได้ "ตรงกันทุกแถว" และ "ตั้งธง Lockte.GoLive …"
6. [ ] เริ่มแอปใหม่ `cd ~/lockte && docker compose start app` แล้วตรวจ:
   - [ ] login ด้วย user จริง (รหัสผ่านเดิมใช้ได้ — คัดลอกมาทั้งหมด)
   - [ ] เปิดหน้าหลักของทั้ง 5 โปรแกรม ข้อมูลล่าสุดก่อนหยุดระบบเดิมอยู่ครบ
   - [ ] พิมพ์เอกสาร 2–3 ใบ (สลิป, ใบส่งของ, ใบสั่งซื้อ) เทียบกับที่พิมพ์จากระบบเดิม ฟอนต์ Angsana New
   - [ ] บันทึกข้อมูลทดสอบหนึ่งรายการแล้วลบ — เลขเอกสารถัดไปต่อจากเดิม (ไม่ซ้ำ)
7. [ ] ปิด SSH tunnel ในข้อ 3
8. [ ] backup ครั้งแรกบนระบบใหม่: `docker compose exec backup sh /backup.sh now`
9. [ ] แจ้งผู้ใช้ให้ใช้ที่อยู่ใหม่

## C. หลังย้าย

- [ ] ปล่อยระบบเดิมหยุดไว้ (app pool หยุด) อย่างน้อย 1–2 สัปดาห์ อย่าเปิดกลับโดยไม่ตั้งใจ — ข้อมูลที่ป้อนบนระบบใหม่จะไม่ไปอยู่ในระบบเดิม
- [ ] วันถัดไปดูว่ามีไฟล์ backup ตอน 02:00 ใน `~/lockte/backups/` และถูกคัดลอกออกนอก VM
- [ ] ครบกำหนดแล้วจึงถอนระบบเดิม (`Remove-Lockte.ps1`) เก็บ backup SQL Server ตัวสุดท้ายไว้

## E. ถ้าต้องถอยกลับ (ภายในวันย้าย ก่อนมีคนป้อนข้อมูลบนระบบใหม่)

1. `cd ~/lockte && docker compose stop app`
2. บน server เดิม `Start-WebAppPool Lockte` — SQL Server ไม่ถูกแตะ จึงใช้ต่อได้ทันที
3. แจ้งทีมพัฒนาพร้อมรายงาน `copy-sqlserver.md` และ `docker compose logs app`

ถ้ามีคนป้อนข้อมูลบนระบบใหม่ไปแล้ว การถอยกลับจะทำให้ข้อมูลนั้นหาย ต้องตัดสินใจกับทีมพัฒนาก่อน
