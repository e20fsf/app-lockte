# ติดตั้งระบบ Lockte บนเครื่อง server

> **เลิกใช้หลังย้ายไป PostgreSQL (ADR 0006)** — โค้ดรุ่นนี้ใช้กับ SQL Server/IIS ไม่ได้แล้ว ติดตั้งด้วย [docker/README.md](docker/README.md) และย้ายข้อมูลตาม [docker/cutover-checklist.md](docker/cutover-checklist.md) เอกสารนี้เก็บไว้สำหรับระบบเดิมที่ยังใช้งานจนถึงวันย้าย

เอกสารสำหรับผู้ดูแลระบบ ใช้ทั้งการติดตั้งครั้งแรกและการอัปเดต อ้างอิง [ADR 0001](../docs/adr/0001-stack-aspnet-blazor-sqlserver-iis.md)

แพ็กเกจ `lockte-<วันที่>-<ชั่วโมงนาที>-<วินาทีมิลลิวินาที>.zip` มีแอปที่ publish แล้วและ Chromium สำหรับพิมพ์ PDF อยู่ข้างใน เครื่อง server จึงไม่ต้องต่ออินเทอร์เน็ต และไม่ต้องติดตั้ง .NET SDK หรือ Playwright

## เครื่องที่ต้องมี

| | |
|---|---|
| OS | Windows Server 2025 (VM บน Hyper-V ของโรงงาน) |
| RAM | 8 GB ขึ้นไป ใช้ร่วมกับ SQL Server ควรตั้ง **max server memory** ของ SQL Server ไว้ประมาณ 4–5 GB เพราะแอปกับ Chromium ใช้ได้ถึงราว 1 GB ตอนพิมพ์รายงานพร้อมกัน |
| ฐานข้อมูล | SQL Server 2025 Standard (เครื่องเดียวกันหรือคนละเครื่องก็ได้) |
| IIS | สคริปต์ติดตั้งให้เอง ได้แก่ Web-Server, WebSocket และ Application Initialization |
| .NET | **ASP.NET Core Hosting Bundle .NET 10** ถ้า server ไม่มีอินเทอร์เน็ต ให้ดาวน์โหลดจาก <https://dotnet.microsoft.com/download/dotnet/10.0> (หัวข้อ Hosting Bundle) แล้วใส่ไว้ในโฟลเดอร์ `prereqs\` ของแพ็กเกจ สคริปต์จะติดตั้งให้ |
| ฟอนต์ | **Angsana New** ต้องติดตั้งบน server (มากับ Windows ที่มีภาษาไทย: `C:\Windows\Fontsngsana.ttc` — ฟอนต์ลิขสิทธิ์ของ Microsoft จึง **ไม่อยู่ในแพ็กเกจ/repo**) เอกสาร PDF ที่พิมพ์ของ **ทุกโปรแกรม** (พนักงานและค่าแรง, ORDER, ผลผลิต, จัดซื้อ, สอบเทียบ, เงินสดย่อย) พิมพ์ด้วยฟอนต์นี้ ถ้าไม่พบ แอปถอยกลับไปใช้ TH Sarabun New (ในแพ็กเกจ) และเขียน log ระดับ Warning ว่า `Font Angsana New is NOT installed` ตรวจได้ที่ `/health/reports` (ช่อง `fonts`) ถ้าจะสลับกลับเป็น TH Sarabun New เอง ตั้ง `Reports:ProgramFonts:Default` เป็น `THSarabunNew` (ทุกโปรแกรม) หรือตั้งทีละโปรแกรมด้วย `Reports:ProgramFonts:Hr` / `Order` / `Prod` / `Purch` / `Calib` / `Cash` ใน `appsettings.json` (หรือ env `Reports__ProgramFonts__Default`) |
| ฐานข้อมูล login | **SQL login** ที่สร้างฐานข้อมูลได้ (ครั้งแรกแอปสร้างตารางเอง) หรือถ้า SQL Server อยู่เครื่องเดียวกัน ใช้ Windows authentication ของ app pool (`IIS AppPool\Lockte`) ได้ |

## 1. สร้างแพ็กเกจ (เครื่องนักพัฒนา)

```powershell
.\deploy\Build-Package.ps1                                       # ได้ out\lockte-<version>.zip
.\deploy\Build-Package.ps1 -HostingBundle C:\Downloads\dotnet-hosting-10.0.x-win.exe   # ใส่ Hosting Bundle ไปด้วย
```

**เลขเวอร์ชัน** อ่านจากหัวข้อ `## vX.Y.Z` อันแรกของ [CHANGELOG.md](../CHANGELOG.md) ส่วนชื่อ zip เป็นเวลาที่สร้าง (`lockte-yyyyMMdd-HHmm-ssfff.zip`) `version.txt` และ `Lockte.Web.dll` (InformationalVersion) เก็บทั้งสองอย่าง (`v1.0.0-20261211-0930-12345`) และด้านล่างหน้า login แสดง "Version v1.0.0 (20261211-093012345)"; เครื่องพัฒนาที่ไม่ได้ build ผ่านสคริปต์นี้จะแสดง `dev`

ออกรุ่นใหม่: 1) เพิ่มหัวข้อรุ่นใหม่บนสุดของ CHANGELOG.md 2) merge แล้วสร้างแพ็กเกจ 3) ติด tag ที่ commit นั้น `git tag v1.1.0` แล้ว `git push origin v1.1.0`

## 2. ติดตั้งครั้งแรก (บน server)

1. คัดลอก zip ไปที่ server แล้วแตกไฟล์ไว้ที่ **path สั้น ๆ** ด้วย `tar` เพราะชื่อไฟล์ใน Chromium ยาวเกินกว่าที่ Extract All ของ Explorer รับได้
   ```powershell
   mkdir C:\lockte-pkg; tar -xf lockte-<version>.zip -C C:\lockte-pkg; cd C:\lockte-pkg
   ```
2. เปิด PowerShell แบบ **Run as Administrator** ในโฟลเดอร์นั้น แล้วรัน
   ```powershell
   Set-ExecutionPolicy -Scope Process Bypass
   .\Install-Lockte.ps1 -SqlServer <ชื่อหรือ IP ของ SQL Server> -Database Lockte -SqlUser <SQL login> -ResetAdmin
   ```
   - สคริปต์ถามรหัสผ่านของ SQL login (ไม่แสดงบนจอ และไม่เก็บไว้ใน log) แล้วถามรหัสชั่วคราวของบัญชี `admin` 2 ครั้ง
   - ค่าเริ่มต้น: site และ app pool ชื่อ `Lockte` พอร์ต **8080** ติดตั้งที่ `C:\Lockte` เปลี่ยนได้ด้วย `-SiteName`, `-Port`, `-InstallRoot`
   - ถ้าไม่ใส่ `-SqlUser` จะใช้ Windows authentication ของ app pool: ถ้า SQL Server อยู่เครื่องเดียวกัน สคริปต์จะสร้าง login `IIS AppPool\Lockte` ให้ สร้างฐานข้อมูลถ้ายังไม่มี และให้สิทธิ์ db_owner โดยทำในชื่อของ Administrator ที่รันสคริปต์ ถ้า SQL Server อยู่คนละเครื่อง ให้ใช้ `-SqlUser`
   - สคริปต์แสดงทุกครั้งว่าแอปใช้ฐานข้อมูลไหนและเข้าด้วยวิธีอะไร ถ้ามีไฟล์ตั้งค่าอยู่แล้ว แต่ `-SqlServer`/`-Database`/`-SqlUser` ที่ใส่มาไม่ตรงกับไฟล์นั้น สคริปต์จะหยุด ถ้าต้องการเปลี่ยนฐานข้อมูลจริง ให้รันใหม่พร้อม `-ResetSettings` (ไฟล์เดิมจะเก็บไว้เป็น `.bak-<เวลา>`)
3. รอจนขึ้น `OK` สคริปต์จะตรวจ 2 อย่าง:
   - หน้า login ตอบกลับ
   - **พิมพ์ PDF ได้จริงภายใต้ app pool ของ IIS** (ตั๋ว #21) โดยเรียก `http://localhost:8080/health/reports` ซึ่งเรียกได้จากเครื่อง server เท่านั้น
4. ส่งไฟล์ `C:\Lockte\results-<เวลา>.zip` กลับมาให้ทีมพัฒนา ในไฟล์มี log, ผลตรวจ, เวลาพิมพ์, RAM, รุ่น OS และ PDF ตัวอย่าง **ไม่มีรหัสผ่านอยู่ในนั้น**
5. เปิด `http://<server>:8080` แล้ว login ด้วย `admin` และรหัสชั่วคราว ระบบจะบังคับให้เปลี่ยนรหัสทันที จากนั้นสร้าง user ให้ HR ที่หน้าจัดการผู้ใช้

## 3. ตั้งค่าหลังติดตั้ง

ค่าที่ต้องตั้งก่อนพิมพ์เอกสารจริง อยู่ที่ `C:\Lockte\config\appsettings.Production.json` ไฟล์นี้อ่านได้เฉพาะ Administrators และ app pool เพราะมีรหัสผ่านฐานข้อมูลอยู่ข้างใน:

```json
{
  "ConnectionStrings": { "Lockte": "..." },
  "Reports": { "BrowsersPath": "C:\\Lockte\\app\\ms-playwright", "InstallBrowser": false },
  "Employer": {
    "ManagerTitle": "นาย", "ManagerFirstName": "...", "ManagerLastName": "...",
    "FactoryManagerName": "...",
    "Office":    { "HouseNo": "...", "Road": "...", "Subdistrict": "...", "District": "...", "Province": "...", "Phone": "..." },
    "Workplace": { "HouseNo": "...", "Road": "...", "Subdistrict": "...", "District": "...", "Province": "...", "Phone": "..." },
    "SocialSecurityAccountNo": "...", "SocialSecurityBranchNo": "..."
  }
}
```

- **Employer:\*** ใช้กับ คร.2, ทะเบียนผู้ประกันตน, หนังสือรับรอง และประกาศพักร้อน ตามรายชื่อช่องใน `appsettings.json` ของแอป ใส่เฉพาะช่องที่ต้องการเปลี่ยน
  - ชื่อผู้ลงนาม (`ManagerTitle/FirstName/LastName`, `FactoryManagerName`, `PersonnelOfficerName`) ตั้งได้ในแอปที่หน้า "ผู้ลงนามบนแบบฟอร์ม" (`/hr/form-signers`, เก็บในฐานข้อมูลพร้อมประวัติแก้ไข) ค่าที่ตั้งในแอปใช้ก่อน เว้นว่างไว้จะใช้ค่าในไฟล์นี้ (ค่าตั้งต้นของบริษัทใส่ไว้ใน `appsettings.json` ที่ commit แล้ว — ผู้ลงนาม คร.2, เจ้าหน้าที่บุคคล, เบอร์สำนักงาน, ถนนโรงงาน — ไม่ต้องตั้งบน server ใหม่ ถ้าจะเปลี่ยนให้ทับใน `appsettings.Production.json`) — ผู้จัดการฝ่าย/ผู้จัดการโรงงานของแต่ละแผนกตั้งที่หน้าแผนก
  - ที่อยู่ เบอร์โทร และถนน (`Office:*`, `Workplace:*`) ยังตั้งที่นี่ — ถนนสถานที่ทำงานของ คร.2 คือ `Employer:Workplace:Road` (เช่น `ตัวอย่างสาย 5` ใส่หรือไม่ใส่คำว่า ถนน ก็ได้)
- **PurchLetterhead:Line1/Line2** หัวกระดาษของเอกสารวัตถุดิบที่ส่งออกนอก (ใบขออนุมัติสั่งซื้อ ใบสั่งซื้อ หนังสือแสดงความมุ่งมั่นของผู้ส่งมอบ) 2 บรรทัดใต้ชื่อบริษัท: ที่อยู่สำนักงาน + โทร/แฟกซ์สำนักงานและโรงงาน บรรทัด 1 ไทย บรรทัด 2 อังกฤษ ข้อความยาวจะย่อตัวอักษรให้อยู่บรรทัดเดียว เว้นว่าง = ไม่พิมพ์ (ไม่ใส่ในไฟล์ที่ commit เพราะ repo เป็น public)
  ```json
  "PurchLetterhead": { "Line1": "97 ... โทร. ... แฟกซ์ ... (โรงงาน) โทร. ... แฟกซ์ ...", "Line2": "97 ... Tel. ... Fax ... (Factory) Tel. ... Fax ..." }
  ```
  หรือสร้างแพ็กเกจด้วย `Build-Package.ps1 -Letterhead <ไฟล์ json ที่มี Line1/Line2>` แล้ว `Install-Lockte.ps1` จะเขียนค่านี้ลงไฟล์ตั้งค่าให้ (สำรองไฟล์เดิมก่อน)
- **ผู้ลงนามสลิป** (แผนกบุคคล, ผู้จัดการโรงงาน) ตั้งในหน้าจอของระบบ ไม่ได้อยู่ในไฟล์นี้
- แก้ไฟล์แล้ว ให้รัน `.\Install-Lockte.ps1` อีกครั้ง สคริปต์จะคัดลอกค่าเข้าแอปและเริ่มแอปใหม่ หรือจะคัดลอกไฟล์ไปที่ `C:\Lockte\app\` เองแล้ว `Restart-WebAppPool Lockte` ก็ได้
- **ห้าม** commit ไฟล์นี้หรือส่งต่อทางแชต/อีเมล

## 4. ย้ายข้อมูลจาก Access

รันเครื่องมือย้ายข้อมูลบน **PC ที่มี Microsoft 365 / Access Runtime** ไม่ใช่บน server ใช้สำเนาไฟล์ `.accdb` ชี้ connection string ไปที่ฐานข้อมูลของ server รายละเอียดดูหัวข้อ "เครื่องมือย้ายข้อมูล" ใน [README หลัก](../README.md)

- แอปต้องเริ่มบนฐานข้อมูลนี้แล้วอย่างน้อยหนึ่งครั้ง เพื่อให้ตารางถูกสร้างก่อน
- การย้ายแต่ละรอบ**ลบข้อมูลหลักเดิมแล้วโหลดใหม่** ห้ามรันหลังเริ่มใช้งานจริงแล้ว
- รายงานผลการย้ายมีชื่อพนักงานจริง เก็บไว้ในเครื่อง ห้ามใส่ใน git

## 5. อัปเดตเวอร์ชัน

แตกแพ็กเกจใหม่แล้วรัน `.\Install-Lockte.ps1` โดยไม่ต้องใส่ parameter สคริปต์จะทำดังนี้:
- คงไฟล์ตั้งค่าไว้
- หยุด app pool
- คัดลอกแอปใหม่ทับ
- เริ่มแอปอีกครั้ง (แอปปรับตารางฐานข้อมูลเองตอนเริ่ม)
- ตรวจซ้ำแล้วสร้าง results zip ใหม่

**สำรองฐานข้อมูลก่อนอัปเดตทุกครั้ง**

**แพ็กเกจเฉพาะแอป (เล็ก):** ถ้าเซิร์ฟเวอร์ติดตั้งแล้ว ให้สร้างด้วย `.\deploy\Build-Package.ps1 -AppOnly` ได้ zip ที่ไม่มี Chromium (ไม่ถึง 100 MB แทนประมาณ 170 MB) แล้วรัน `.\Install-Lockte.ps1` เหมือนเดิม สคริปต์เก็บ Chromium ที่ติดตั้งไว้ให้ ใช้เฉพาะเมื่อไม่ได้เปลี่ยนเวอร์ชัน Chromium

**แก้เฉพาะค่าตั้งค่า (ไม่ต้องสร้างแพ็กเกจ):** แก้ `C:\Lockte\configppsettings.Production.json` แล้วรัน `.\Install-Lockte.ps1` อีกครั้ง หรือคัดลอกไฟล์ไป `C:\Locktepp\` แล้ว `Restart-WebAppPool Lockte` เช่นเวลาหมดอายุเมื่อไม่ใช้งาน ตั้งที่ `"Auth": { "IdleTimeoutMinutes": 120 }` (นาที)

## 6. สำรองข้อมูล

ตั้ง SQL Server Agent job (หรือ Maintenance Plan) ให้ backup ฐานข้อมูล `Lockte` แบบ full ทุกคืน และเก็บสำเนาไว้นอก VM ด้วย ไฟล์อื่นที่ควรสำรองมีแค่ `C:\Lockte\config\`

## 7. เมื่อมีปัญหา

| อาการ | ดูที่ |
|---|---|
| เปิดเว็บไม่ขึ้น / HTTP 500.30 | `C:\Lockte\logs\stdout_*.log` (log ของแอป) สคริปต์ติดตั้งแสดงท้าย log ให้อัตโนมัติเมื่อเจอ 500.30 |
| `Login failed for user 'IIS APPPOOL\Lockte'` | ไฟล์ตั้งค่าใช้ Windows authentication แต่ app pool ยังไม่มีสิทธิ์ใน SQL Server ให้รันสคริปต์รุ่นนี้อีกครั้ง (ขั้น 4b ให้สิทธิ์ให้) หรือเปลี่ยนไปใช้ SQL login ด้วย `-SqlUser <login> -ResetSettings` |
| พิมพ์รายงานไม่ออก | เปิด `http://localhost:8080/health/reports` **บน server** ถ้าได้ `"ok":false` จะมีข้อความ error บอก หรือหาคำว่า `Chromium` ใน stdout log |
| PDF เป็นฟอนต์ TH Sarabun New ไม่ใช่ Angsana New | log มีคำเตือน `Font Angsana New is NOT installed` → ติดตั้งฟอนต์ Angsana New บน server (Settings → Fonts หรือคัดลอก `angsana.ttc` ไป `C:\Windows\Fonts`) แล้ว recycle app pool หรือสั่งพิมพ์ใหม่ (แอปตรวจทุกครั้งที่พิมพ์) |
| หน้าจอขึ้น reconnect บ่อย | ตรวจว่า IIS เปิด WebSocket แล้ว (สคริปต์ติดตั้งให้) และเครือข่าย/VPN ไม่หลุด |
| ลืมรหัส admin | `.\Install-Lockte.ps1 -ResetAdmin` แล้วตั้งรหัสชั่วคราวใหม่ |

## 8. ถอนการติดตั้ง

```powershell
.\Remove-Lockte.ps1                 # ลบ site, app pool และ firewall rule ส่วนไฟล์กับฐานข้อมูลยังอยู่
.\Remove-Lockte.ps1 -RemoveFiles    # ลบ C:\Lockte ด้วย (รวมไฟล์ตั้งค่าและ log) แต่ไม่ลบฐานข้อมูล
```

## ยังไม่ได้ทำ

- **HTTPS:** ตอนนี้ใช้ HTTP ภายในเครือข่ายโรงงานและ VPN ถ้าต้องการ HTTPS ให้ติดตั้งใบรับรองแล้วเพิ่ม binding 443 ใน IIS ไม่ต้องแก้แอป
- **SQL login เฉพาะของแอป:** ควรใช้ login ที่มีสิทธิ์เฉพาะฐานข้อมูล `Lockte` (db_owner) แทน `sa` เมื่อสร้างฐานข้อมูลครั้งแรกเสร็จแล้ว
