# Build the solution from repo root (Windows PowerShell).
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error "dotnet not found. Install .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0"
}

dotnet build LiveWire.sln @args
