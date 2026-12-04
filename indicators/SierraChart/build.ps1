# Compiles LiveWireEmaCross.cpp to a Release x64 ACSIL DLL and copies it into Sierra Chart\Data.
# Requires VS 2022 C++ workload. Run on the Windows PC.
#
# Usage:
#   .\build.ps1
#   .\build.ps1 -SierraDir "D:\SierraChart"
#   .\build.ps1 -SierraDir "C:\SierraChart" -AcsSource "C:\SierraChart\ACS_Source"
#
# VERIFY: DLL file name suffix (_64) and Data folder layout against your Sierra Chart version.

[CmdletBinding()]
param(
    [string]$SierraDir = "C:\SierraChart",
    [string]$AcsSource = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($AcsSource)) {
    $AcsSource = Join-Path $SierraDir "ACS_Source"
}

$Header = Join-Path $AcsSource "sierrachart.h"
if (-not (Test-Path $Header)) {
    throw "sierrachart.h not found at '$Header'. Pass -AcsSource to your ACS_Source folder."
}

$DataDir = Join-Path $SierraDir "Data"
if (-not (Test-Path $DataDir)) {
    throw "Sierra Chart Data folder not found at '$DataDir'. Pass -SierraDir to your install root."
}

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$Source = Join-Path $ScriptDir "LiveWireEmaCross.cpp"
if (-not (Test-Path $Source)) {
    throw "Missing $Source"
}

$VsWhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
if (-not (Test-Path $VsWhere)) {
    throw "vswhere.exe not found. Install Visual Studio 2022 with the C++ desktop workload."
}

$VsPath = & $VsWhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if ([string]::IsNullOrWhiteSpace($VsPath)) {
    throw "No VS install with VC Tools x64 found."
}

$VcVars = Join-Path $VsPath "VC\Auxiliary\Build\vcvars64.bat"
if (-not (Test-Path $VcVars)) {
    throw "vcvars64.bat not found at $VcVars"
}

$OutDir = Join-Path $ScriptDir "out"
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$Obj = Join-Path $OutDir "LiveWireEmaCross.obj"
$Dll = Join-Path $OutDir "LiveWireEmaCross_64.dll"

# Release x64 DLL. ACSIL studies are typically delay-loaded against the Sierra Chart host;
# only the ACS_Source headers are needed at compile time (VERIFY if your version requires extra libs).
$ClCmd = @(
    "cl.exe /nologo /LD /O2 /EHsc /W3 /DWIN32 /D_WINDOWS /D_USRDLL"
    "/I`"$AcsSource`""
    "`"$Source`""
    "/Fo`"$Obj`""
    "/Fe`"$Dll`""
    "/link /NOLOGO /DLL /MACHINE:X64"
) -join " "

$Batch = @"
@echo off
call "$VcVars" || exit /b 1
$ClCmd
exit /b %ERRORLEVEL%
"@

$BatchPath = Join-Path $OutDir "compile.bat"
Set-Content -Path $BatchPath -Value $Batch -Encoding ASCII

Write-Host "Compiling with ACS_Source=$AcsSource"
& cmd.exe /c "`"$BatchPath`""
if ($LASTEXITCODE -ne 0) {
    throw "cl.exe failed with exit code $LASTEXITCODE. Fix errors against sierrachart.h and retry."
}

$Dest = Join-Path $DataDir "LiveWireEmaCross_64.dll"
Copy-Item -Force $Dll $Dest
Write-Host "Installed: $Dest"
Write-Host "In Sierra Chart: Analysis > Studies > Add Custom Study > LiveWire EMA Cross"
Write-Host "If Sierra Chart is running and the DLL is locked, close it (or use Files In Use) and re-run."
