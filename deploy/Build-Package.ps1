# Run on a dev PC (.NET 10 SDK + internet). Builds lockte-<version>.zip for the server: the published web app with
# Chromium headless shell inside it, so the server needs no internet, no SDK and no Playwright CLI (#21).
#   .\deploy\Build-Package.ps1 [-HostingBundle <path to dotnet-hosting-10.x-win.exe>] [-AppOnly]
# -AppOnly leaves Chromium out (a few MB instead of ~170): for updating a server that already runs Lockte (Install-Lockte.ps1 keeps its browser).
# -HostingBundle puts the ASP.NET Core Hosting Bundle in the zip (prereqs\) so Install-Lockte.ps1 can install it offline.
param(
    [string]$Out = (Join-Path $PSScriptRoot '..\out\deploy'),
    [string]$HostingBundle,
    [switch]$AppOnly,
    # JSON { "Line1": "...", "Line2": "..." } = PurchLetterhead; Install-Lockte.ps1 writes it into the server settings. Keep the file out of git.
    [string]$Letterhead
)
$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..')
# The release number comes from the first "## vX.Y.Z" heading of CHANGELOG.md; the zip is named by the time it was built
# (date, hour+minute, second+millisecond). version.txt and the dll carry both, the login page shows "vX.Y.Z (date)".
$heading = Select-String -Path (Join-Path $repo 'CHANGELOG.md') -Pattern '^## (v\d+\.\d+\.\d+)\b' -Encoding UTF8 | Select-Object -First 1
if (-not $heading) { throw 'CHANGELOG.md has no "## vX.Y.Z" heading' }
$release = $heading.Matches[0].Groups[1].Value
$stamp = Get-Date -Format 'yyyyMMdd-HHmm-ssfff'
$version = "$release-$stamp"

Remove-Item $Out -Recurse -Force -ErrorAction SilentlyContinue
$app = Join-Path $Out 'app'
dotnet publish (Join-Path $repo 'src\Lockte.Web\Lockte.Web.csproj') -c Release -r win-x64 --self-contained false -o $app `
    -p:InformationalVersion=$version -p:IncludeSourceRevisionInInformationalVersion=false
if ($LASTEXITCODE) { throw 'dotnet publish failed' }
# Never ship a developer's settings: production settings live on the server (config\appsettings.Production.json).
Remove-Item (Join-Path $app 'appsettings.Development.json') -ErrorAction SilentlyContinue

# Chromium into the app folder; the installer points Reports:BrowsersPath there (the app pool has no usable profile).
if (-not $AppOnly) {
    $env:PLAYWRIGHT_BROWSERS_PATH = Join-Path $app 'ms-playwright'
    & (Join-Path $app 'playwright.ps1') install --only-shell chromium
    if ($LASTEXITCODE) { throw 'playwright install failed' }
}

Copy-Item (Join-Path $PSScriptRoot 'Install-Lockte.ps1'), (Join-Path $PSScriptRoot 'Remove-Lockte.ps1'), (Join-Path $PSScriptRoot 'README.md') $Out
Copy-Item (Join-Path $repo 'CHANGELOG.md') $Out
if ($HostingBundle) {
    New-Item -ItemType Directory (Join-Path $Out 'prereqs') | Out-Null
    Copy-Item $HostingBundle (Join-Path $Out 'prereqs')
}
Set-Content (Join-Path $Out 'version.txt') $version
if ($Letterhead) { Copy-Item $Letterhead (Join-Path $Out 'letterhead.json') }

# Chromium has paths over 260 characters: Compress-Archive (PowerShell 5.1) fails on them, Windows' tar does not.
$zip = Join-Path (Split-Path $Out) "lockte-$stamp.zip"
Remove-Item $zip -ErrorAction SilentlyContinue
tar -a -c -f $zip -C $Out .
if ($LASTEXITCODE) { throw 'zip failed' }
Write-Host "OK $release -> $zip" -ForegroundColor Green
