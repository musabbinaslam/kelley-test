# Stages indicator payloads and builds the per-user WiX MSI (Windows only).
# Prerequisites: .NET SDK, WiX Toolset SDK restore via NuGet (WixToolset.Sdk in the .wixproj).
#
# Usage (repo root):
#   .\scripts\build-installer.ps1
#   .\scripts\build-installer.ps1 -SierraDll "C:\path\LiveWireEmaCross_64.dll"
#
# VERIFY: first run accepts WiX NuGet packages (open-source; no interactive EULA).

[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$SierraDll = "",
    [string]$QuantowerDll = "",
    [string]$NinjaZip = ""
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$InstallerDir = Join-Path $Root "installer\LiveWire.Installer"
$Payload = Join-Path $InstallerDir "payload"
$Dist = Join-Path $Root "dist"

Write-Host "Staging payload under $Payload"

# --- common ---
$Common = Join-Path $Payload "common"
New-Item -ItemType Directory -Force -Path $Common | Out-Null
# INSTALL.txt is authored in-repo; ensure present
$InstallTxt = Join-Path $Common "INSTALL.txt"
if (-not (Test-Path $InstallTxt)) {
    throw "Missing $InstallTxt"
}

# --- NinjaTrader zip ---
$NtDir = Join-Path $Payload "ninjatrader"
New-Item -ItemType Directory -Force -Path $NtDir | Out-Null
$NtZipOut = Join-Path $NtDir "LiveWireEmaCross.zip"
if ($NinjaZip -and (Test-Path $NinjaZip)) {
    Copy-Item -Force $NinjaZip $NtZipOut
    Write-Host "Using NinjaTrader zip: $NinjaZip"
}
else {
    # Stage a zip of source files for Import / packaging demos until a real NT export exists.
    $Stage = Join-Path $env:TEMP "LiveWireNtStage"
    if (Test-Path $Stage) { Remove-Item -Recurse -Force $Stage }
    New-Item -ItemType Directory -Force -Path $Stage | Out-Null
    $NtSrc = Join-Path $Root "indicators\NinjaTrader"
    Copy-Item (Join-Path $NtSrc "LiveWireEmaCross.cs") $Stage -ErrorAction SilentlyContinue
    $CoreSrc = Join-Path $Root "shared\LiveWire.Core"
    if (Test-Path $CoreSrc) {
        New-Item -ItemType Directory -Force -Path (Join-Path $Stage "LiveWire.Core") | Out-Null
        Copy-Item (Join-Path $CoreSrc "*.cs") (Join-Path $Stage "LiveWire.Core") -Force
    }
    if (Test-Path $NtZipOut) { Remove-Item -Force $NtZipOut }
    Compress-Archive -Path (Join-Path $Stage "*") -DestinationPath $NtZipOut -Force
    Write-Host "Staged source zip for NinjaTrader (replace with Tools > Export zip for distribution)."
}

# --- Quantower ---
$QtDir = Join-Path $Payload "quantower"
New-Item -ItemType Directory -Force -Path $QtDir | Out-Null
$QtReadme = Join-Path $QtDir "README.txt"
if (-not (Test-Path $QtReadme)) {
    Set-Content -Path $QtReadme -Value "LiveWire Quantower payload - replace DLL after VS build." -Encoding UTF8
}
$QtDllOut = Join-Path $QtDir "LiveWireEmaCross.dll"
if ($QuantowerDll -and (Test-Path $QuantowerDll)) {
    Copy-Item -Force $QuantowerDll $QtDllOut
    Write-Host "Using Quantower DLL: $QuantowerDll"
}
elseif (-not (Test-Path $QtDllOut)) {
    # Placeholder so the MSI can build before the Windows Quantower compile exists.
    [System.IO.File]::WriteAllBytes($QtDllOut, [byte[]](0x4D, 0x5A)) # "MZ" stub
    Write-Host "WARNING: placeholder Quantower DLL staged - replace before demo."
}

# --- Sierra ---
$ScDir = Join-Path $Payload "sierra"
New-Item -ItemType Directory -Force -Path $ScDir | Out-Null
$ScDllOut = Join-Path $ScDir "LiveWireEmaCross_64.dll"
$DefaultSc = Join-Path $Root "indicators\SierraChart\out\LiveWireEmaCross_64.dll"
if ($SierraDll -and (Test-Path $SierraDll)) {
    Copy-Item -Force $SierraDll $ScDllOut
    Write-Host "Using Sierra DLL: $SierraDll"
}
elseif (Test-Path $DefaultSc) {
    Copy-Item -Force $DefaultSc $ScDllOut
    Write-Host "Using Sierra DLL from indicators\SierraChart\out"
}
elseif (-not (Test-Path $ScDllOut)) {
    [System.IO.File]::WriteAllBytes($ScDllOut, [byte[]](0x4D, 0x5A))
    Write-Host 'WARNING: placeholder Sierra DLL staged - run indicators\SierraChart\build.ps1 first.'
}

# --- build MSI ---
Write-Host "Building WiX project ($Configuration)..."
Push-Location $InstallerDir
try {
    dotnet build -c $Configuration
    if ($LASTEXITCODE -ne 0) { throw "dotnet build failed for LiveWire.Installer" }
}
finally {
    Pop-Location
}

New-Item -ItemType Directory -Force -Path $Dist | Out-Null
$Built = Get-ChildItem -Path (Join-Path $InstallerDir "bin\$Configuration") -Filter "*.msi" -Recurse | Select-Object -First 1
if (-not $Built) {
    throw "No .msi produced under $InstallerDir\bin\$Configuration"
}
$Dest = Join-Path $Dist $Built.Name
Copy-Item -Force $Built.FullName $Dest
Write-Host "MSI: $Dest"
Write-Host "Verify: install all three / one bad path / uninstall leaves no LiveWire files."
