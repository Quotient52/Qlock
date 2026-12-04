# Builds a self-contained win-x64 publish and compiles the Inno Setup installer.
# Usage:  ./scripts/build-installer.ps1
param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$proj = Join-Path $root "src/Qlock/Qlock.csproj"
$out  = Join-Path $root "publish/Qlock"

Write-Host "Publishing Qlock (self-contained win-x64, framework included)..." -ForegroundColor Cyan
dotnet publish $proj -c Release -r win-x64 --self-contained true -o $out

$iscc = @(
    (Join-Path $env:LOCALAPPDATA "Programs/Inno Setup 6/ISCC.exe"),
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $iscc) {
    throw "Inno Setup (ISCC.exe) not found. Install it: winget install JRSoftware.InnoSetup"
}

Write-Host "Compiling installer with Inno Setup..." -ForegroundColor Cyan
& $iscc (Join-Path $root "installer/Qlock.iss")

Write-Host "Done. Installer output: .\dist\Qlock-Setup-$Version.exe" -ForegroundColor Green
