<#
.SYNOPSIS
    Stops all Smart Greenhouse applications.

.DESCRIPTION
    Finds and stops all dotnet processes running on the Smart Greenhouse ports:
    - greenhouse-sensors (Port 8301)
    - weather-station (Port 8302)
    - irrigation-controller (Port 8501)
    - greenhouse-actuators (Port 8502)
    - climate-controller (Port 8401)
    - greenhouse-dashboard (Port 5200)

.NOTES
    Run this before restarting the Smart Greenhouse applications.
#>

param(
    [Parameter()]
    [switch]$All  # Also stop dashboard
)

Write-Host "╔══════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║     Stop Smart Greenhouse Applications                       ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Ports used by the applications
$usedPorts = @(8301, 8302, 8501, 8502, 8401)
if ($All) {
    $usedPorts += 5200
}

$portNames = @{
    8301 = "greenhouse-sensors"
    8302 = "weather-station"
    8501 = "irrigation-controller"
    8502 = "greenhouse-actuators"
    8401 = "climate-controller"
    5200 = "greenhouse-dashboard"
}

$stoppedCount = 0

foreach ($port in $usedPorts) {
    $connections = netstat -ano | Select-String ":$port\s+.*LISTENING"
    if ($connections) {
        $processIds = $connections | ForEach-Object { 
            if ($_ -match '\s+(\d+)\s*$') { $Matches[1] }
        } | Select-Object -Unique
        
        foreach ($processId in $processIds) {
            if ($processId -and $processId -ne "0") {
                $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
                if ($process) {
                    $serviceName = $portNames[$port]
                    Write-Host "Stopping $serviceName (Port $port, PID: $processId)..." -ForegroundColor Yellow
                    try {
                        Stop-Process -Id $processId -Force -ErrorAction Stop
                        Write-Host "  ✓ Stopped" -ForegroundColor Green
                        $stoppedCount++
                    } catch {
                        Write-Host "  ✗ Failed: $_" -ForegroundColor Red
                    }
                }
            }
        }
    }
}

if ($stoppedCount -eq 0) {
    Write-Host "No Smart Greenhouse processes found running." -ForegroundColor Gray
} else {
    Write-Host ""
    Write-Host "Stopped $stoppedCount process(es)." -ForegroundColor Green
}

# Also clean up any orphaned dotnet processes that might be holding ports
Write-Host ""
Write-Host "Checking for orphaned dotnet processes..." -ForegroundColor Yellow

$dotnetProcesses = Get-Process -Name dotnet -ErrorAction SilentlyContinue | Where-Object {
    $_.MainWindowTitle -match "greenhouse|sensors|actuators|weather|irrigation|climate|dashboard"
}

if ($dotnetProcesses) {
    foreach ($proc in $dotnetProcesses) {
        Write-Host "  Stopping orphaned process: $($proc.Id)" -ForegroundColor Yellow
        Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
    }
}

Write-Host ""
Write-Host "Done. You can now run .\Start-SmartGreenhouse.ps1 to restart." -ForegroundColor Cyan
