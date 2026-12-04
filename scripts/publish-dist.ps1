# Publish LiveWire.Web into dist\ and optionally build the WiX MSI (Windows).
# Usage:
#   .\scripts\publish-dist.ps1
#   .\scripts\publish-dist.ps1 -IncludeInstaller -SierraDll "...\LiveWireEmaCross_64.dll"

[CmdletBinding()]
param(
    [switch]$IncludeInstaller,
    [string]$SierraDll = "",
    [string]$QuantowerDll = "",
    [string]$NinjaZip = ""
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

$Dist = Join-Path $Root "dist"
$WebOut = Join-Path $Dist "LiveWire.Web"
if (Test-Path $WebOut) { Remove-Item -Recurse -Force $WebOut }
New-Item -ItemType Directory -Force -Path $Dist | Out-Null

Write-Host "dotnet test..."
dotnet test LiveWire.sln --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "tests failed" }

Write-Host "Publishing LiveWire.Web → $WebOut"
dotnet publish "server\LiveWire.Web\LiveWire.Web.csproj" -c Release -o $WebOut --nologo
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

Copy-Item -Force "docs\schema.sql" (Join-Path $Dist "schema.sql")
Copy-Item -Force "docs\DEMO-CHECKLIST.md" (Join-Path $Dist "DEMO-CHECKLIST.md")
Copy-Item -Force "installer\LiveWire.Installer\payload\common\INSTALL.txt" (Join-Path $Dist "INSTALL.txt")

@"
LiveWire dist/
==============

LiveWire.Web\     Published ASP.NET Core app (Release).
schema.sql        SQLite schema.
DEMO-CHECKLIST.md Recording checklist.
INSTALL.txt       Indicator MSI notes.
LiveWireEmaCross.msi  (when -IncludeInstaller)

Run web:
  `$env:LiveWire__ApiKey='...'
  `$env:Admin__Username='admin'
  `$env:Admin__PasswordHash='...'
  dotnet .\LiveWire.Web\LiveWire.Web.dll
"@ | Set-Content -Path (Join-Path $Dist "README.txt") -Encoding UTF8

if ($IncludeInstaller) {
    $args = @()
    if ($SierraDll) { $args += @("-SierraDll", $SierraDll) }
    if ($QuantowerDll) { $args += @("-QuantowerDll", $QuantowerDll) }
    if ($NinjaZip) { $args += @("-NinjaZip", $NinjaZip) }
    & (Join-Path $PSScriptRoot "build-installer.ps1") @args
}

Write-Host "dist ready: $Dist"
Get-ChildItem $Dist | Format-Table Name, Length
