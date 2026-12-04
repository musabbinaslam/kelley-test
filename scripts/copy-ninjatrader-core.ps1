# Copies LiveWire.Core .cs sources next to the NinjaTrader indicator so NT compiles them in-platform.
# Run from repo root on the Windows PC (or any machine — it only copies files).
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
$Src = Join-Path $Root "shared\LiveWire.Core"
$Dst = Join-Path $Root "indicators\NinjaTrader\LiveWire.Core"

if (-not (Test-Path $Src)) {
    Write-Error "Missing $Src"
}

New-Item -ItemType Directory -Force -Path $Dst | Out-Null
Get-ChildItem $Src -Filter "*.cs" | ForEach-Object {
    Copy-Item $_.FullName (Join-Path $Dst $_.Name) -Force
    Write-Host "Copied $($_.Name)"
}

Write-Host "Done. Import/copy indicators\NinjaTrader\* into Documents\NinjaTrader 8\bin\Custom\Indicators\"
