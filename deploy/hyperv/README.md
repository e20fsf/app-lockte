# สำรองทั้ง VM ลง NAS (รันบนเครื่อง Hyper-V)

`Backup-LockteVm.ps1` export VM โดยไม่ต้องปิด → คัดลอกลง NAS เป็นโฟลเดอร์ชื่อวันเวลา → ตรวจว่าขนาดไฟล์ตรง → เก็บ 2 ชุดล่าสุด (`-Keep`) ชุดเก่าลบหลังได้ชุดใหม่ที่สมบูรณ์เท่านั้น
ฐานข้อมูลรายคืนส่งออกนอกบ้านแยกต่างหาก: [สำรองขึ้น Google Drive](../docker/README.md#สำรองขึ้น-google-drive)

## ก่อนใช้
- ปลายทางตั้งต้นคือ `\\172.31.255.99\home\lockte-vm` (= `Z:\lockte-vm` ที่ map ไว้ สคริปต์สร้างโฟลเดอร์เอง เปลี่ยนได้ด้วย `-Nas`) ใช้ชื่อ `\\...` เพราะหน้าต่าง Administrator และงานตามเวลามองไม่เห็นไดรฟ์ที่ map
- ถ้าบัญชี NAS ไม่ใช่ชื่อ/รหัสเดียวกับ Windows ให้บันทึกไว้ก่อน (พิมพ์รหัสตามที่ถาม): `cmdkey /add:172.31.255.99 /user:<บัญชี> /pass` — `home` เป็นโฟลเดอร์ของบัญชีนั้น ตอนกู้ต้องใช้บัญชีเดียวกัน
- ดิสก์ของ `-Work` ว่างอย่างน้อยเท่าไฟล์ดิสก์ VM
- **เปิด snapshot บน NAS** ถ้ามี: VM ที่ export มีข้อมูลและรหัสทั้งหมดโดยไม่เข้ารหัส และ ransomware บนเครื่อง Windows เขียนทับโฟลเดอร์แชร์ได้ และอย่าให้คนอื่นเข้าบัญชี NAS นี้ได้

## ใช้งาน (PowerShell แบบ Administrator)

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\Backup-LockteVm.ps1 -VMName <ชื่อใน Get-VM>
.\Backup-LockteVm.ps1 -VMName <ชื่อใน Get-VM> -Register
```

รันมือรอบแรกก่อน แล้วจึง `-Register` (ทุกวันอาทิตย์ 03:00 ถามรหัส Windows เพื่อให้งานเข้าแชร์ได้ ถ้าเปลี่ยนรหัสต้อง Register ใหม่)
ผลรอบล่าสุดอยู่ที่ `<Work>\last-run.log` ผลสำเร็จ/ล้มเหลวเขียนลง `status.json` ในโฟลเดอร์ปลายทาง แล้วแสดงและแจ้งเตือนที่ `/admin/monitor` ของเว็บ (ต้องเปิด service `nas`)

## กู้ VM

1. คัดลอกโฟลเดอร์ชุดล่าสุด (ชื่อเป็นวันเวลา ไม่ลงท้าย `.partial`) จาก NAS ลงดิสก์ของเครื่อง Hyper-V
2. Hyper-V Manager → Import Virtual Machine → เลือกโฟลเดอร์ `<วันเวลา>\<ชื่อ VM>` → **Copy the virtual machine**
3. **ถ้าเป็นการซ้อม: ก่อนเปิด VM ตั้ง network adapter เป็น Not connected** แล้วปิด `COMPOSE_PROFILES` ใน `~/lockte/.env` ผ่านหน้าจอ console ก่อนต่อเน็ต ไม่งั้นเครื่องซ้อมจะเข้า Cloudflare Tunnel เดียวกับเครื่องจริง
4. ใช้จริง: ต่อ adapter เข้า virtual switch แล้วเปิด VM จากนั้นกู้ dump รายคืนล่าสุดทับ (ใหม่กว่า VM) ตาม [docker/README.md](../docker/README.md#กู้ขึ้นเครื่องใหม่)
