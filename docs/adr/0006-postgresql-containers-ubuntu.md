---
status: accepted
---

# ย้ายไป PostgreSQL ใน container บน Ubuntu (แทน SQL Server + IIS)

ผู้ใช้ตัดสินเมื่อ 15/12/2569 ให้ย้ายระบบจาก IIS + SQL Server บน Windows Server ไปเป็น **PostgreSQL 17 ใน container บน VM Ubuntu** (docker compose: `db`, `app`, `proxy` = Caddy, `backup` = `pg_dump` ทุกคืน) แทนที่ส่วนฐานข้อมูลและ hosting ของ [ADR 0001](0001-stack-aspnet-blazor-sqlserver-iis.md) ส่วน ASP.NET Core 10 + Blazor Server + EF Core + Playwright คงเดิม ข้อกังวลเรื่อง nested virtualization ใน ADR 0001 ไม่เกิด เพราะ Ubuntu เป็น VM บน Hyper-V โดยตรง ไม่ได้ซ้อนใน Windows

## สิ่งที่ต้องคงพฤติกรรมเดิม (SQL_Latin1_General_CP1_CI_AS)

- ข้อความทุกคอลัมน์เป็น `citext` — เทียบ/unique/ค้นหาไม่สนตัวพิมพ์เล็กใหญ่เหมือนเดิม (`PostgresConventions`)
- `DateTimeOffset` เก็บเป็น `timestamptz` (UTC) อ่านกลับเป็นเวลาท้องถิ่น container จึงต้องตั้ง `TZ=Asia/Bangkok`; `DateTime` เป็น `timestamp` (เวลาตามนาฬิกา)
- concurrency token `RowVersion` ใช้คอลัมน์ระบบ `xmin` (ไม่มีคอลัมน์จริง)
- `sp_getapplock` → advisory lock ระดับ transaction (`AppLock`); ธง go-live เป็น `COMMENT ON DATABASE`
- เรียงภาษาไทยตาม collation `en_US.utf8` ของ image postgres ได้ลำดับพจนานุกรมเหมือน SQL Server (ข้ามสระหน้า: กา ก้าน เกา แกะ โก ไก่ ข)

## Consequences

- migration เก่าของ SQL Server ทั้งหมดถูกแทนด้วย `InitialPostgres` + `SeedReferenceData` ต่อ module — SQL Server ใช้กับโค้ดนี้ไม่ได้อีก
- ข้อมูลจริงย้ายครั้งเดียวด้วย `Lockte.Migration copy-sqlserver` (อ่าน SQL Server อย่างเดียว คัดลอกทุกตารางแล้วเทียบทุกแถว) ตาม `deploy/docker/cutover-checklist.md`
- ติดตั้ง/อัปเดตด้วย `deploy/docker/install.sh` แทน `Install-Lockte.ps1`; key ของ Data Protection อยู่ใน volume (`DataProtection:KeysPath`) แอปอยู่หลัง reverse proxy (`ReverseProxy:Enabled`)
- ฟอนต์ Angsana New (ลิขสิทธิ์ Microsoft) ไม่อยู่ใน image — ผู้ดูแลใส่ไฟล์ในโฟลเดอร์ `fonts/` ของเครื่อง แอปตรวจผ่าน fontconfig (`fc-list`)
- backup เป็น `pg_dump` ในโฟลเดอร์ `backups/` ของเครื่อง ต้องคัดลอกออกนอก VM เอง
- VM ต้องมี RAM แบบคงที่ 8 GB — ตอนดึง image ครั้งแรกบน VM 2 GB หน่วยความจำหมดจน kernel ฆ่า process ของระบบ
