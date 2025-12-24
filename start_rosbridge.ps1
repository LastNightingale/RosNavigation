Write-Host "=========================================" -ForegroundColor Green
Write-Host "  Starting ROSBridge via WSL" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
Write-Host ""
try {
    $null = wsl --version 2>&1
    Write-Host "OK WSL is installed" -ForegroundColor Green
} catch {
    Write-Host "ERROR: WSL is not installed!" -ForegroundColor Red
    Write-Host "Install WSL: https://aka.ms/wslinstall" -ForegroundColor Yellow
    exit 1
}
$scriptPath = Join-Path $PSScriptRoot "start_rosbridge.sh"
if (-not (Test-Path $scriptPath)) {
    Write-Host "ERROR: start_rosbridge.sh not found!" -ForegroundColor Red
    exit 1
}
$drive = $scriptPath.Substring(0, 1).ToLower()
$pathWithoutDrive = $scriptPath.Substring(2) -replace '\\', '/'
$wslPath = "/mnt/$drive$pathWithoutDrive"
Write-Host "Starting ROSBridge in WSL..." -ForegroundColor Cyan
Write-Host "WSL Path: $wslPath" -ForegroundColor Gray
Write-Host ""
wsl bash "$wslPath"
