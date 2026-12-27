<#
  Exports the LOCKTE VM on the Hyper-V host (no shutdown) and copies it to a NAS share. See README.md.
  Run in PowerShell "as Administrator" on the Hyper-V host.
    .\Backup-LockteVm.ps1              export, copy, keep the newest -Keep copies
    .\Backup-LockteVm.ps1 -Register    every Sunday 03:00 (asks your Windows password)
#>
param(
    # folder on the NAS. UNC, not the mapped Z: - an Administrator window and a scheduled task do not see mapped drives
    [string]$Nas = '\\172.31.255.99\home\lockte-vm',
    [string]$VMName = 'lockte-webapp',
    [string]$Work = 'C:\LockteVmBackup',       # local staging: needs free space of about the VM's disk file
    [ValidateRange(1, 52)][int]$Keep = 2,      # copies kept on the NAS; the newest complete one is never removed
    [switch]$Register
)
$ErrorActionPreference = 'Stop'

if ($Register) {
    # a stored password, not S4U: a task without one cannot sign in to a network share
    $user = "$env:USERDOMAIN\$env:USERNAME"
    $password = [Net.NetworkCredential]::new('', (Read-Host "Windows password of $user" -AsSecureString)).Password
    $arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Nas `"$Nas`" -VMName `"$VMName`" -Work `"$Work`" -Keep $Keep"
    $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $arguments
    $trigger = New-ScheduledTaskTrigger -Weekly -DaysOfWeek Sunday -At '03:00'
    $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Hours 24)
    Register-ScheduledTask -TaskName 'LOCKTE VM backup' -Action $action -Trigger $trigger -Settings $settings `
        -User $user -Password $password -RunLevel Highest -Force | Out-Null
    Write-Host 'scheduled: every Sunday 03:00 (task "LOCKTE VM backup")'
    return
}

New-Item -ItemType Directory -Force $Work | Out-Null
Start-Transcript -Path (Join-Path $Work 'last-run.log') | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmm'
$export = Join-Path $Work "export-$stamp"
$partial = Join-Path $Nas "$stamp.partial"     # renamed when complete: a folder named by date alone is a whole copy
function Write-Status([bool]$Ok, [string]$File, [string]$Message) {
    # /admin/monitor reads this through the server's "nas" service. A NAS that is away gets nothing: the old result grows old.
    $json = @{ at = (Get-Date).ToString('yyyy-MM-ddTHH:mm:sszzz'); ok = $Ok; file = $File; error = $Message } | ConvertTo-Json -Compress
    try { [IO.File]::WriteAllText((Join-Path $Nas 'status.json'), $json) } catch { Write-Warning "status not written: $_" }
}

try {
    New-Item -ItemType Directory -Force $Nas | Out-Null   # stops here, before the export, when the NAS is not reachable
    Write-Host "exporting $VMName"
    Export-VM -Name $VMName -Path $export
    Write-Host "copying to $partial"
    robocopy.exe $export $partial /E /Z /R:30 /W:60 /NDL   # /Z: after a network drop it goes on where it stopped
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed (exit $LASTEXITCODE)" }
    foreach ($file in Get-ChildItem $export -Recurse -File) {
        $copy = Join-Path $partial $file.FullName.Substring((Get-Item $export).FullName.Length + 1)
        if ((Get-Item -LiteralPath $copy).Length -ne $file.Length) { throw "size differs on the NAS: $copy" }
    }
    Rename-Item $partial $stamp

    # only after a complete copy: older ones go. Only folders this script names are ever touched.
    Get-ChildItem $Nas -Directory | Where-Object Name -Match '^\d{8}-\d{4}$' |
        Sort-Object Name -Descending | Select-Object -Skip $Keep | Remove-Item -Recurse -Force
    Get-ChildItem $Nas -Directory | Where-Object Name -Match '^\d{8}-\d{4}\.partial$' | Remove-Item -Recurse -Force
    Write-Status $true $stamp ''
    Write-Host "OK $(Join-Path $Nas $stamp)"
}
catch {
    Write-Status $false '' "$_"
    throw
}
finally {
    if (Test-Path $export) { Remove-Item $export -Recurse -Force }
    Stop-Transcript | Out-Null
}
