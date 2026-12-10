<#
โหลดรูป JIG (โฟลเดอร์จาก calib-jig-images: mapping.csv + images\) เข้าฐานข้อมูลของแอป โดยไม่ต้องย้ายข้อมูลสอบเทียบซ้ำ
ใส่เฉพาะแบบตรวจที่ยังไม่มีรูป (รูปที่ QA ใส่หรือเปลี่ยนเองไม่ถูกแตะ) รันซ้ำได้ ทำใน transaction เดียว

  powershell -ExecutionPolicy Bypass -File Load-JigImages.ps1 -Folder <โฟลเดอร์รูป> -Server <เครื่อง SQL> -Database Lockte
ถามรหัสผ่านเมื่อใช้ -User; ไม่ใส่ -User = Windows authentication
#>
param(
    [Parameter(Mandatory)][string]$Folder,
    [string]$Server = 'localhost',
    [string]$Database = 'Lockte',
    [string]$User,
    [string]$ConnectionString
)
$ErrorActionPreference = 'Stop'
if (-not $ConnectionString) {
    $b = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $b['Data Source'] = $Server
    $b['Initial Catalog'] = $Database
    $b['TrustServerCertificate'] = $true
    if ($User) {
        $secure = Read-Host "รหัสผ่านของ $User" -AsSecureString
        $b['User ID'] = $User
        $b['Password'] = (New-Object System.Net.NetworkCredential('', $secure)).Password
    }
    else { $b['Integrated Security'] = $true }
    $ConnectionString = $b.ConnectionString
}

$rows = Import-Csv (Join-Path $Folder 'mapping.csv') -Encoding UTF8 | Where-Object { $_.image }
$connection = New-Object System.Data.SqlClient.SqlConnection $ConnectionString
$connection.Open()
$transaction = $connection.BeginTransaction()

function New-Command([string]$sql, [hashtable]$values) {
    $command = $connection.CreateCommand()
    $command.Transaction = $transaction
    $command.CommandText = $sql
    foreach ($name in $values.Keys) {
        if ($values[$name] -is [byte[]]) { $command.Parameters.Add("@$name", [System.Data.SqlDbType]::VarBinary, -1).Value = $values[$name] }
        else { [void]$command.Parameters.AddWithValue("@$name", $values[$name]) }
    }
    $command
}

$loaded = 0
$skipped = 0
try {
    foreach ($row in $rows) {
        $key = @{ type = $row.type; model = $row.model }
        $sheet = (New-Command 'SELECT Id FROM calib.JigInspectionSheets WHERE [Type] = @type AND ModelKey = @model AND ImageId IS NULL' $key).ExecuteScalar()
        if ($null -eq $sheet) { $skipped++; continue }
        $data = [System.IO.File]::ReadAllBytes((Join-Path (Join-Path $Folder 'images') $row.image))
        $hash = -join ([System.Security.Cryptography.SHA256]::Create().ComputeHash($data) | ForEach-Object { $_.ToString('x2') })
        $image = (New-Command 'SELECT Id FROM calib.JigImages WHERE Sha256 = @hash' @{ hash = $hash }).ExecuteScalar()
        if ($null -eq $image) {
            $image = (New-Command ("INSERT INTO calib.JigImages (ContentType, Sha256, Data, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt) OUTPUT INSERTED.Id " +
                "VALUES (N'image/png', @hash, @data, N'system', SYSDATETIMEOFFSET(), N'system', SYSDATETIMEOFFSET())") @{ hash = $hash; data = [byte[]]$data }).ExecuteScalar()
        }
        [void](New-Command "UPDATE calib.JigInspectionSheets SET ImageId = @image, UpdatedBy = N'system', UpdatedAt = SYSDATETIMEOFFSET() WHERE Id = @sheet" @{ image = $image; sheet = $sheet }).ExecuteNonQuery()
        $loaded++
    }
    $transaction.Commit()
    $without = (New-Object System.Data.SqlClient.SqlCommand 'SELECT COUNT(*) FROM calib.JigInspectionSheets WHERE ImageId IS NULL', $connection).ExecuteScalar()
    "ใส่รูปแล้ว $loaded แบบ · ข้าม $skipped แถว (มีรูปอยู่แล้วหรือไม่พบแบบ) · แบบที่ยังไม่มีรูป $without"
}
catch {
    $transaction.Rollback()
    throw
}
finally { $connection.Close() }
