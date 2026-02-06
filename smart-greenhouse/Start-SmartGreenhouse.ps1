<#
.SYNOPSIS
    Starts all Smart Greenhouse applications in separate Windows Terminal tabs.

.DESCRIPTION
    Opens Windows Terminal with 7 tabs, one for each greenhouse application plus a control panel:
    - greenhouse-sensors (Port 8301)
    - weather-station (Port 8302)
    - irrigation-controller (Port 8501)
    - greenhouse-actuators (Port 8502)
    - climate-controller (Port 8401) - starts after providers
    - greenhouse-dashboard (Port 5200) - web dashboard UI
    - Control Panel - for running stop/start commands

.PARAMETER Force
    If specified, kills any existing processes on the required ports before starting.

.PARAMETER NoDashboard
    If specified, skips starting the dashboard UI.

.PARAMETER AuthMode
    Specifies the authentication mode: 'Declared' or 'Certificate'.
    If not specified, prompts interactively.

.EXAMPLE
    .\Start-SmartGreenhouse.ps1
    Prompts for auth mode, then starts all applications

.EXAMPLE
    .\Start-SmartGreenhouse.ps1 -AuthMode Declared
    Starts all applications in Declared authentication mode

.EXAMPLE
    .\Start-SmartGreenhouse.ps1 -AuthMode Certificate -Force
    Kills existing processes and starts in Certificate mode

.EXAMPLE
    .\Stop-SmartGreenhouse.ps1
    Stops all running Smart Greenhouse applications

.NOTES
    Requires Windows Terminal (wt.exe) to be installed.
    Run from the smart-greenhouse directory or specify -BasePath parameter.
#>

param(
    [Parameter()]
    [string]$BasePath = $PSScriptRoot,
    
    [Parameter()]
    [switch]$NoDashboard,
    
    [Parameter()]
    [switch]$Force,
    
    [Parameter()]
    [ValidateSet('Declared', 'Certificate')]
    [string]$AuthMode
)

# Ensure we have an absolute path
if (-not [System.IO.Path]::IsPathRooted($BasePath)) {
    $BasePath = Join-Path (Get-Location) $BasePath
}

# Prompt for authentication mode if not specified
if (-not $AuthMode) {
    Write-Host ""
    Write-Host "╔══════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
    Write-Host "║     Smart Greenhouse - Authentication Mode                   ║" -ForegroundColor Cyan
    Write-Host "╚══════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "  [1] Declared    - Token-based auth (no SSL, development)" -ForegroundColor White
    Write-Host "  [2] Certificate - mTLS certificate auth (SSL, production)" -ForegroundColor White
    Write-Host ""
    
    $choice = Read-Host "Select authentication mode (1 or 2)"
    
    switch ($choice) {
        "1" { $AuthMode = "Declared" }
        "2" { $AuthMode = "Certificate" }
        default {
            Write-Host "Invalid choice. Defaulting to Declared mode." -ForegroundColor Yellow
            $AuthMode = "Declared"
        }
    }
}

Write-Host ""
Write-Host "Authentication Mode: $AuthMode" -ForegroundColor Green
Write-Host ""

# Set the ASPNETCORE_ENVIRONMENT based on auth mode
# Declared = Development (uses appsettings.Development.json)
# Certificate = Production (uses appsettings.json with certificate settings)
if ($AuthMode -eq "Declared") {
    $aspnetEnv = "Development"
} else {
    $aspnetEnv = "Production"
}

# Ports used by the applications
$usedPorts = @(8301, 8302, 8501, 8502, 8401)
if (-not $NoDashboard) {
    $usedPorts += 5200
}

# Check and optionally kill processes on used ports
Write-Host "Checking for processes on required ports..." -ForegroundColor Yellow
$portsInUse = @()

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
                    $portsInUse += @{ Port = $port; ProcessId = $processId; Name = $process.ProcessName }
                }
            }
        }
    }
}

if ($portsInUse.Count -gt 0) {
    Write-Host ""
    Write-Host "WARNING: The following ports are already in use:" -ForegroundColor Red
    foreach ($p in $portsInUse) {
        Write-Host "  Port $($p.Port): Process '$($p.Name)' (PID: $($p.ProcessId))" -ForegroundColor Yellow
    }
    Write-Host ""
    
    if ($Force) {
        Write-Host "Force flag set - killing existing processes..." -ForegroundColor Yellow
        foreach ($p in $portsInUse) {
            try {
                Stop-Process -Id $p.ProcessId -Force -ErrorAction Stop
                Write-Host "  Killed process $($p.Name) (PID: $($p.ProcessId))" -ForegroundColor Green
            } catch {
                Write-Host "  Failed to kill process $($p.ProcessId): $_" -ForegroundColor Red
            }
        }
        Start-Sleep -Seconds 2
    } else {
        Write-Host "To kill these processes and continue, run with -Force parameter:" -ForegroundColor Cyan
        Write-Host "  .\Start-SmartGreenhouse.ps1 -Force" -ForegroundColor White
        Write-Host ""
        Write-Host "Or manually stop them with:" -ForegroundColor Cyan
        foreach ($p in $portsInUse | Select-Object -Property ProcessId -Unique) {
            Write-Host "  Stop-Process -Id $($p.ProcessId) -Force" -ForegroundColor White
        }
        exit 1
    }
}

# Verify Windows Terminal is available
$wtPath = Get-Command wt.exe -ErrorAction SilentlyContinue
if (-not $wtPath) {
    Write-Error "Windows Terminal (wt.exe) not found. Please install Windows Terminal from the Microsoft Store."
    exit 1
}

Write-Host "Starting Smart Greenhouse applications from: $BasePath" -ForegroundColor Cyan
Write-Host ""

# Define applications in startup order (climate-controller last, dashboard after)
$apps = @(
    @{ Name = "Sensors"; Folder = "greenhouse-sensors"; Port = 8301 },
    @{ Name = "Weather Station"; Folder = "weather-station"; Port = 8302 },
    @{ Name = "Irrigation Controller"; Folder = "irrigation-controller"; Port = 8501 },
    @{ Name = "Actuators"; Folder = "greenhouse-actuators"; Port = 8502 },
    @{ Name = "Climate Controller"; Folder = "climate-controller"; Port = 8401 }
)

# Build all projects first to avoid file locking issues when running in parallel
# This prevents the VBCSCompiler from locking shared DLLs (like Arrowhead.Client)
Write-Host "Building all projects (this avoids file lock conflicts)..." -ForegroundColor Yellow
Write-Host ""

# First, kill any lingering VBCSCompiler processes that might hold locks
$vbcs = Get-Process -Name "VBCSCompiler" -ErrorAction SilentlyContinue
if ($vbcs) {
    Write-Host "  Stopping VBCSCompiler processes..." -ForegroundColor Gray
    $vbcs | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 1
}

$buildFailed = $false
foreach ($app in $apps) {
    $appPath = Join-Path $BasePath $app.Folder
    if (Test-Path $appPath) {
        Write-Host "  Building $($app.Name)..." -ForegroundColor Gray -NoNewline
        $buildResult = & dotnet build $appPath --configuration Release --verbosity quiet 2>&1
        if ($LASTEXITCODE -eq 0) {
            Write-Host " OK" -ForegroundColor Green
        } else {
            Write-Host " FAILED" -ForegroundColor Red
            Write-Host $buildResult -ForegroundColor Red
            $buildFailed = $true
        }
    }
}

if (-not $NoDashboard) {
    $dashPath = Join-Path $BasePath "greenhouse-dashboard"
    if (Test-Path $dashPath) {
        Write-Host "  Building Dashboard..." -ForegroundColor Gray -NoNewline
        $buildResult = & dotnet build $dashPath --configuration Release --verbosity quiet 2>&1
        if ($LASTEXITCODE -eq 0) {
            Write-Host " OK" -ForegroundColor Green
        } else {
            Write-Host " FAILED" -ForegroundColor Red
            Write-Host $buildResult -ForegroundColor Red
            $buildFailed = $true
        }
    }
}

if ($buildFailed) {
    Write-Host ""
    Write-Host "Build failed! Fix the errors above before running." -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "All projects built successfully." -ForegroundColor Green
Write-Host ""

# Add dashboard if not skipped
if (-not $NoDashboard) {
    $apps += @{ Name = "Dashboard"; Folder = "greenhouse-dashboard"; Port = 5200; Url = "http://localhost:5200" }
}

# Create a temporary batch file to launch Windows Terminal
# This avoids all the PowerShell escaping issues
$batchFile = Join-Path $env:TEMP "start_greenhouse_$(Get-Random).cmd"

$batchContent = "@echo off`r`nwt"

for ($i = 0; $i -lt $apps.Count; $i++) {
    $app = $apps[$i]
    $appPath = Join-Path $BasePath $app.Folder
    
    # Verify the folder exists
    if (-not (Test-Path $appPath)) {
        Write-Warning "Folder not found: $appPath - Skipping $($app.Name)"
        continue
    }
    
    $title = "$($app.Name) [:$($app.Port)]"
    
    # Build the PowerShell command - avoid semicolons as they confuse Windows Terminal
    # Use -File with a script or encoded command instead
    $delay = 0
    $extraArgs = ""
    
    if ($app.Folder -eq "climate-controller") {
        $delay = 5
    }
    elseif ($app.Folder -eq "greenhouse-dashboard") {
        $delay = 8
        $extraArgs = " --urls http://localhost:5200"
    }
    
    # Create a small launcher script for apps - includes environment setting
    # NOTE: We use --no-launch-profile to prevent launchSettings.json from overriding ASPNETCORE_ENVIRONMENT
    # NOTE: We use --no-build because we pre-built all projects to avoid file locking issues
    $launcherScript = Join-Path $env:TEMP "launch_$($app.Folder)_$(Get-Random).ps1"
    
    if ($delay -gt 0) {
        $launcherContent = @"
`$env:ASPNETCORE_ENVIRONMENT = '$aspnetEnv'
Write-Host 'Mode: $AuthMode ($aspnetEnv)' -ForegroundColor Magenta
Write-Host 'Waiting $delay seconds...' -ForegroundColor Yellow
Start-Sleep -Seconds $delay
Write-Host 'Starting $($app.Name)...' -ForegroundColor Green
dotnet run --no-launch-profile --no-build --configuration Release$extraArgs
"@
    }
    else {
        $launcherContent = @"
`$env:ASPNETCORE_ENVIRONMENT = '$aspnetEnv'
Write-Host 'Mode: $AuthMode ($aspnetEnv)' -ForegroundColor Magenta
Write-Host 'Starting $($app.Name)...' -ForegroundColor Green
dotnet run --no-launch-profile --no-build --configuration Release$extraArgs
"@
    }
    
    Set-Content -Path $launcherScript -Value $launcherContent -Encoding UTF8
    $psCommand = "-NoExit -File `"$launcherScript`""
    
    if ($i -eq 0) {
        # First tab
        $batchContent += " --title `"$title`" -d `"$appPath`" pwsh $psCommand"
    }
    else {
        # Subsequent tabs
        $batchContent += " ^; new-tab --title `"$title`" -d `"$appPath`" pwsh $psCommand"
    }
}

# Add a control tab at the end for easy access to stop script
# Use a launcher script to avoid semicolon issues
$controlScript = Join-Path $env:TEMP "launch_control_$(Get-Random).ps1"
$controlContent = @"
Write-Host 'Smart Greenhouse Control Panel' -ForegroundColor Cyan
Write-Host ''
Write-Host 'Current Mode: $AuthMode' -ForegroundColor Magenta
Write-Host ''
Write-Host 'Available commands:' -ForegroundColor Yellow
Write-Host '  .\Stop-SmartGreenhouse.ps1 -All              # Stop all services' -ForegroundColor White
Write-Host '  .\Start-SmartGreenhouse.ps1                  # Restart (prompts for mode)' -ForegroundColor White
Write-Host '  .\Start-SmartGreenhouse.ps1 -AuthMode Declared    # Restart in Declared mode' -ForegroundColor White
Write-Host '  .\Start-SmartGreenhouse.ps1 -AuthMode Certificate # Restart in Certificate mode' -ForegroundColor White
Write-Host ''
Write-Host 'Services starting in background...' -ForegroundColor Gray
"@
Set-Content -Path $controlScript -Value $controlContent -Encoding UTF8
$batchContent += " ^; new-tab --title `"Control Panel`" -d `"$BasePath`" pwsh -NoExit -File `"$controlScript`""

# Write and execute the batch file
Set-Content -Path $batchFile -Value $batchContent -Encoding ASCII

$tabCount = $apps.Count + 1  # +1 for control panel
Write-Host "Launching Windows Terminal with $tabCount tabs..." -ForegroundColor Green
Write-Host ""

# Execute the batch file
Start-Process cmd -ArgumentList "/c", "`"$batchFile`"" -WindowStyle Hidden

# Clean up batch file after a delay (in background)
Start-Job -ScriptBlock {
    param($file)
    Start-Sleep -Seconds 5
    Remove-Item $file -Force -ErrorAction SilentlyContinue
} -ArgumentList $batchFile | Out-Null

Write-Host "All applications starting in $AuthMode mode. Check Windows Terminal tabs." -ForegroundColor Cyan
Write-Host ""
Write-Host "Authentication: $AuthMode (ASPNETCORE_ENVIRONMENT=$aspnetEnv)" -ForegroundColor Magenta
Write-Host ""
Write-Host "Ports:" -ForegroundColor Yellow
foreach ($app in $apps) {
    Write-Host "  $($app.Name): http://localhost:$($app.Port)/health" -ForegroundColor Gray
}

if (-not $NoDashboard) {
    Write-Host ""
    Write-Host "Dashboard UI: http://localhost:5200" -ForegroundColor Green
}

# Reminder about Arrowhead core mode
Write-Host ""
if ($AuthMode -eq "Certificate") {
    Write-Host "NOTE: Make sure Arrowhead Core is running in Certificate mode!" -ForegroundColor Yellow
    Write-Host "      Run: cd ..\config-templates; .\Switch-AuthenticationMode.ps1" -ForegroundColor Gray
} else {
    Write-Host "NOTE: Make sure Arrowhead Core is running in Declared mode!" -ForegroundColor Yellow
    Write-Host "      Run: cd ..\config-templates; .\Switch-AuthenticationMode.ps1" -ForegroundColor Gray
}
