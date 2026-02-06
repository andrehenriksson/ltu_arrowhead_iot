<#
.SYNOPSIS
    Switches the authentication mode for Arrowhead Core Services.

.DESCRIPTION
    This script prompts the user to select an authentication mode (Declared or Certificate)
    and performs the following:
    1. Copies the appropriate application.properties template files to each core service's config directory
    2. Restarts the Docker containers to apply the new settings

    NOTE: The compose.yaml should use compose-default.yaml which reads settings from the properties files.
    For C# clients, use appsettings.Development.json for Declared auth and appsettings.Production.json for Certificate auth.

.NOTES
    Author: Arrowhead Configuration Script
    Requires: Docker Desktop running with compose.yaml in the root directory
#>

param(
    [switch]$Force
)

# Script configuration
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RootDir = Split-Path -Parent $ScriptDir

# Service configuration mapping
$Services = @(
    @{
        Name = "ServiceRegistry"
        TemplatePrefix = "serviceregistry"
        ConfigPath = Join-Path $RootDir "ServiceRegistry\config"
        ContainerName = "arrowhead-serviceregistry"
    },
    @{
        Name = "ConsumerAuthorization"
        TemplatePrefix = "consumerauthorization"
        ConfigPath = Join-Path $RootDir "ConsumerAuthorization\config"
        ContainerName = "arrowhead-consumerauthorization"
    },
    @{
        Name = "DynamicServiceOrchestration"
        TemplatePrefix = "dynamicserviceorchestration"
        ConfigPath = Join-Path $RootDir "DynamicServiceOrchestration\config"
        ContainerName = "arrowhead-serviceorchestration-dynamic"
    }
)

function Write-Header {
    param([string]$Text)
    Write-Host ""
    Write-Host ("=" * 60) -ForegroundColor Cyan
    Write-Host $Text -ForegroundColor Cyan
    Write-Host ("=" * 60) -ForegroundColor Cyan
    Write-Host ""
}

function Write-Step {
    param([string]$Text)
    Write-Host "[*] $Text" -ForegroundColor Yellow
}

function Write-Success {
    param([string]$Text)
    Write-Host "[+] $Text" -ForegroundColor Green
}

function Write-ErrorMsg {
    param([string]$Text)
    Write-Host "[-] $Text" -ForegroundColor Red
}

function Write-Info {
    param([string]$Text)
    Write-Host "    $Text" -ForegroundColor Gray
}

function Show-Menu {
    Write-Header "Arrowhead Authentication Mode Configuration"
    
    Write-Host "Select the authentication mode for all core services:" -ForegroundColor White
    Write-Host ""
    Write-Host "  [1] Declared Authentication" -ForegroundColor White
    Write-Host "      - Should only be used during development" -ForegroundColor Gray
    Write-Host "      - Uses information in request header to authenticate itself: Authorization: Bearer SYSTEM//<system-name>" -ForegroundColor Gray
    Write-Host ""
    Write-Host "  [2] Certificate Authentication" -ForegroundColor White
    Write-Host "      - X.509 certificate based authentication" -ForegroundColor Gray
    Write-Host ""
    Write-Host "  [3] Check Current Status" -ForegroundColor White
    Write-Host "      - Display the current authentication mode of running containers" -ForegroundColor Gray
    Write-Host ""
    Write-Host "  [4] Clean Up Backup Files" -ForegroundColor White
    Write-Host "      - Delete all application.properties backup files" -ForegroundColor Gray
    Write-Host ""
    Write-Host "  [Q] Quit" -ForegroundColor White
    Write-Host ""
    
    $choice = Read-Host "Enter your choice (1, 2, 3, 4, or Q)"
    return $choice
}

function Get-AuthModeSuffix {
    param([string]$Choice)
    
    switch ($Choice) {
        "1" { return "declared" }
        "2" { return "certificate" }
        default { return $null }
    }
}

function Get-AuthModeDisplayName {
    param([string]$Choice)
    
    switch ($Choice) {
        "1" { return "Declared (Authentication via Header)" }
        "2" { return "Certificate (X.509)" }
        default { return "Unknown" }
    }
}

function Get-CurrentAuthenticationStatus {
    Write-Header "Current Authentication Status"
    
    # Check if Docker is running
    Write-Step "Checking Docker status..."
    try {
        $null = docker info 2>&1
        if ($LASTEXITCODE -ne 0) {
            Write-ErrorMsg "Docker is not running. Please start Docker Desktop."
            return
        }
        Write-Success "Docker is running"
    }
    catch {
        Write-ErrorMsg "Docker is not available. Please ensure Docker Desktop is installed and running."
        return
    }
    
    Write-Host ""
    Write-Step "Checking authentication mode in running containers..."
    Write-Host ""
    
    foreach ($service in $Services) {
        # Check if container is running
        $status = docker inspect --format='{{.State.Status}}' $service.ContainerName 2>&1
        if ($status -ne "running") {
            Write-Host "  $($service.Name): " -NoNewline
            Write-Host "Container not running" -ForegroundColor Red
            continue
        }
        
        # Get authentication policy from container
        $containerConfig = docker exec $service.ContainerName cat /app/config/application.properties 2>&1
        $authMatch = $containerConfig | Select-String -Pattern "authentication\.policy=(\w+)" | Select-Object -First 1
        if ($authMatch) {
            $authMode = $authMatch.Matches[0].Groups[1].Value
            Write-Host "  $($service.Name): " -NoNewline
            if ($authMode -eq "certificate") {
                Write-Host $authMode -ForegroundColor Green
            }
            else {
                Write-Host $authMode -ForegroundColor Yellow
            }
        }
        else {
            Write-Host "  $($service.Name): " -NoNewline
            Write-Host "Unable to read config" -ForegroundColor Red
        }
    }
    
    Write-Host ""
    Write-Step "Checking authentication mode in host config files..."
    Write-Host ""
    
    foreach ($service in $Services) {
        $configFile = Join-Path $service.ConfigPath "application.properties"
        if (Test-Path $configFile) {
            $fileContent = Get-Content $configFile -Raw
            $authMatch = $fileContent | Select-String -Pattern "authentication\.policy=(\w+)" | Select-Object -First 1
            if ($authMatch) {
                $authMode = $authMatch.Matches[0].Groups[1].Value
                Write-Host "  $($service.Name): " -NoNewline
                if ($authMode -eq "certificate") {
                    Write-Host $authMode -ForegroundColor Green
                }
                else {
                    Write-Host $authMode -ForegroundColor Yellow
                }
            }
            else {
                Write-Host "  $($service.Name): " -NoNewline
                Write-Host "Unable to parse config" -ForegroundColor Red
            }
        }
        else {
            Write-Host "  $($service.Name): " -NoNewline
            Write-Host "Config file not found" -ForegroundColor Red
        }
    }
    
    Write-Host ""
}

function Remove-BackupFiles {
    Write-Header "Clean Up Backup Files"
    
    $totalDeleted = 0
    $totalSize = 0
    
    foreach ($service in $Services) {
        Write-Step "Checking $($service.Name)..."
        
        $backupPattern = Join-Path $service.ConfigPath "application.properties.backup.*"
        $backupFiles = Get-ChildItem -Path $backupPattern -ErrorAction SilentlyContinue
        
        if ($backupFiles -and $backupFiles.Count -gt 0) {
            Write-Info "Found $($backupFiles.Count) backup file(s)"
            foreach ($file in $backupFiles) {
                Write-Info "  - $($file.Name)"
                $totalSize += $file.Length
            }
            $totalDeleted += $backupFiles.Count
        }
        else {
            Write-Info "No backup files found"
        }
    }
    
    if ($totalDeleted -eq 0) {
        Write-Host ""
        Write-Success "No backup files to delete."
        return
    }
    
    Write-Host ""
    Write-Host "Found $totalDeleted backup file(s) totaling $([math]::Round($totalSize / 1KB, 2)) KB" -ForegroundColor White
    Write-Host ""
    $confirm = Read-Host "Delete all backup files? (Y/N)"
    
    if ($confirm -ne "Y" -and $confirm -ne "y") {
        Write-Host ""
        Write-Host "Operation cancelled." -ForegroundColor Yellow
        return
    }
    
    Write-Host ""
    $deletedCount = 0
    foreach ($service in $Services) {
        $backupPattern = Join-Path $service.ConfigPath "application.properties.backup.*"
        $backupFiles = Get-ChildItem -Path $backupPattern -ErrorAction SilentlyContinue
        
        if ($backupFiles) {
            foreach ($file in $backupFiles) {
                try {
                    Remove-Item -Path $file.FullName -Force
                    $deletedCount++
                }
                catch {
                    Write-ErrorMsg "Failed to delete: $($file.Name) - $_"
                }
            }
        }
    }
    
    Write-Success "Deleted $deletedCount backup file(s)."
}

function Copy-ConfigurationFiles {
    param(
        [string]$AuthModeSuffix
    )
    
    Write-Header "Copying Core Service Configuration Files"
    
    $allSuccess = $true
    
    foreach ($service in $Services) {
        $templateFile = Join-Path $ScriptDir "$($service.TemplatePrefix)-$AuthModeSuffix.properties"
        $destinationFile = Join-Path $service.ConfigPath "application.properties"
        
        Write-Step "Processing $($service.Name)..."
        Write-Info "Source: $templateFile"
        Write-Info "Destination: $destinationFile"
        
        # Check if template exists
        if (-not (Test-Path $templateFile)) {
            Write-ErrorMsg "Template file not found: $templateFile"
            $allSuccess = $false
            continue
        }
        
        # Check if destination directory exists
        if (-not (Test-Path $service.ConfigPath)) {
            Write-ErrorMsg "Config directory not found: $($service.ConfigPath)"
            $allSuccess = $false
            continue
        }
        
        # Backup existing file if it exists
        if (Test-Path $destinationFile) {
            $backupFile = "$destinationFile.backup.$(Get-Date -Format 'yyyyMMdd-HHmmss')"
            Copy-Item -Path $destinationFile -Destination $backupFile -Force
            Write-Info "Backup created: $backupFile"
        }
        
        # Copy the template file
        try {
            Copy-Item -Path $templateFile -Destination $destinationFile -Force -ErrorAction Stop
            
            # Verify the copy was successful by checking a key setting
            $verifyContent = Get-Content $destinationFile -Raw
            if ($verifyContent -match "authentication\.policy=$AuthModeSuffix") {
                Write-Success "$($service.Name): Configuration updated successfully"
            }
            else {
                Write-ErrorMsg "$($service.Name): File copied but verification failed - content may not match expected mode"
                $allSuccess = $false
            }
        }
        catch {
            Write-ErrorMsg "$($service.Name): Failed to copy configuration - $_"
            $allSuccess = $false
        }
    }
    
    return $allSuccess
}

function Test-DockerAvailable {
    try {
        $null = docker info 2>&1
        if ($LASTEXITCODE -ne 0) {
            return $false
        }
        return $true
    }
    catch {
        return $false
    }
}

function Stop-DockerContainers {
    Write-Header "Stopping Docker Containers"
    
    # Check if Docker is running
    Write-Step "Checking Docker status..."
    if (-not (Test-DockerAvailable)) {
        Write-ErrorMsg "Docker is not available. Please ensure Docker Desktop is installed and running."
        return $false
    }
    Write-Success "Docker is running"
    
    # Check if any containers are running
    $anyRunning = $false
    foreach ($service in $Services) {
        $status = docker inspect --format='{{.State.Status}}' $service.ContainerName 2>&1
        if ($status -eq "running") {
            $anyRunning = $true
            break
        }
    }
    
    if (-not $anyRunning) {
        Write-Info "No containers are currently running"
        return $true
    }
    
    # Change to root directory for docker-compose
    Push-Location $RootDir
    
    try {
        # Stop containers using docker-compose
        Write-Step "Stopping containers with docker-compose down..."
        docker-compose down 2>&1 | Out-Null
        
        if ($LASTEXITCODE -eq 0) {
            Write-Success "Containers stopped"
        }
        else {
            Write-ErrorMsg "Failed to stop containers"
            return $false
        }
        
        # Wait a moment for containers to fully stop
        Start-Sleep -Seconds 3
        
        return $true
    }
    finally {
        Pop-Location
    }
}

function Start-DockerContainers {
    param(
        [string]$ExpectedAuthMode
    )
    
    Write-Header "Starting Docker Containers"
    
    # Check if Docker is running
    Write-Step "Checking Docker status..."
    if (-not (Test-DockerAvailable)) {
        Write-ErrorMsg "Docker is not available. Please ensure Docker Desktop is installed and running."
        Write-Host ""
        Write-Host "WARNING: Configuration files were updated but containers could not be started." -ForegroundColor Yellow
        Write-Host "         Please start Docker and run: docker-compose up -d" -ForegroundColor Yellow
        return $false
    }
    Write-Success "Docker is running"
    
    # Change to root directory for docker-compose
    Push-Location $RootDir
    
    try {
        # Start containers using docker-compose
        Write-Step "Starting containers with docker-compose up -d..."
        docker-compose up -d 2>&1 | Out-Null
        Write-Success "Containers starting..."
        
        # Wait for services to be ready
        Write-Step "Waiting for services to initialize (20 seconds)..."
        Start-Sleep -Seconds 20
        
        # Verify containers are running
        Write-Step "Verifying container status..."
        $allRunning = $true
        foreach ($service in $Services) {
            $status = docker inspect --format='{{.State.Status}}' $service.ContainerName 2>&1
            if ($status -eq "running") {
                Write-Success "$($service.ContainerName) is running"
            }
            else {
                Write-ErrorMsg "$($service.ContainerName) is not running (Status: $status)"
                $allRunning = $false
            }
        }
        
        # Verify containers are using the new configuration
        Write-Step "Verifying containers loaded the new configuration..."
        $allConfigCorrect = $true
        foreach ($service in $Services) {
            $containerConfig = docker exec $service.ContainerName cat /app/config/application.properties 2>&1
            if ($containerConfig -match "authentication\.policy=$ExpectedAuthMode") {
                Write-Success "$($service.ContainerName): Using $ExpectedAuthMode authentication"
            }
            else {
                Write-ErrorMsg "$($service.ContainerName): NOT using expected $ExpectedAuthMode authentication!"
                $allConfigCorrect = $false
            }
        }
        
        if (-not $allConfigCorrect) {
            Write-Host ""
            Write-Host "WARNING: Some containers may not have loaded the new configuration." -ForegroundColor Yellow
            Write-Host "         This can happen if the Docker image's entrypoint overwrites config on startup." -ForegroundColor Yellow
            Write-Host ""
            Write-Host "         FIX: Ensure compose.yaml mounts an empty volume to /app/config_temp:ro" -ForegroundColor Yellow
            Write-Host "              for each service to prevent the entrypoint from overwriting your config." -ForegroundColor Yellow
            Write-Host ""
            Write-Host "         Example:" -ForegroundColor Gray
            Write-Host "           volumes:" -ForegroundColor Gray
            Write-Host "             - \${CLOUD_DIR}/ServiceRegistry/config:/app/config" -ForegroundColor Gray
            Write-Host "             - empty_config_temp:/app/config_temp:ro" -ForegroundColor Gray
        }
        
        return ($allRunning -and $allConfigCorrect)
    }
    finally {
        Pop-Location
    }
}

function Show-Summary {
    param(
        [string]$AuthMode,
        [bool]$ConfigSuccess,
        [bool]$RestartSuccess
    )
    
    Write-Header "Summary"
    
    Write-Host "Authentication Mode: " -NoNewline
    Write-Host $AuthMode -ForegroundColor Cyan
    Write-Host ""
    
    Write-Host "Config Files:        " -NoNewline
    if ($ConfigSuccess) {
        Write-Host "Updated successfully" -ForegroundColor Green
    }
    else {
        Write-Host "Some updates failed" -ForegroundColor Red
    }
    
    Write-Host "Container Restart:   " -NoNewline
    if ($RestartSuccess) {
        Write-Host "Completed successfully" -ForegroundColor Green
    }
    else {
        Write-Host "Some containers may have issues" -ForegroundColor Red
    }
    
    Write-Host ""
    Write-Host "Core Services URLs:" -ForegroundColor White
    Write-Host "  - ServiceRegistry:             https://localhost:8443" -ForegroundColor Gray
    Write-Host "  - DynamicServiceOrchestration: https://localhost:8441" -ForegroundColor Gray
    Write-Host "  - ConsumerAuthorization:       https://localhost:8445" -ForegroundColor Gray
    Write-Host ""
    Write-Host "What was updated:" -ForegroundColor White
    Write-Host "  - ServiceRegistry/config/application.properties" -ForegroundColor Gray
    Write-Host "  - ConsumerAuthorization/config/application.properties" -ForegroundColor Gray
    Write-Host "  - DynamicServiceOrchestration/config/application.properties" -ForegroundColor Gray
    Write-Host ""
    Write-Host "For C# clients:" -ForegroundColor White
    Write-Host "  - Use 'dotnet run' for Declared auth (Development environment)" -ForegroundColor Gray
    Write-Host "  - Use 'dotnet run --environment Production' for Certificate auth" -ForegroundColor Gray
    Write-Host ""
}

# Main script execution
Clear-Host

$choice = Show-Menu

if ($choice -eq "Q" -or $choice -eq "q") {
    Write-Host ""
    Write-Host "Operation cancelled by user." -ForegroundColor Yellow
    exit 0
}

if ($choice -eq "3") {
    Get-CurrentAuthenticationStatus
    Write-Host "Press any key to exit..."
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    exit 0
}

if ($choice -eq "4") {
    Remove-BackupFiles
    Write-Host ""
    Write-Host "Press any key to exit..."
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    exit 0
}

$authModeSuffix = Get-AuthModeSuffix -Choice $choice

if (-not $authModeSuffix) {
    Write-ErrorMsg "Invalid selection. Please run the script again and select 1, 2, or Q."
    exit 1
}

$authModeDisplay = Get-AuthModeDisplayName -Choice $choice

Write-Host ""
Write-Host "Selected: $authModeDisplay" -ForegroundColor Cyan

if (-not $Force) {
    Write-Host ""
    Write-Host "This will:" -ForegroundColor White
    Write-Host "  1. Stop running Docker containers (if any)" -ForegroundColor Gray
    Write-Host "  2. Update all core service application.properties files" -ForegroundColor Gray
    Write-Host "  3. Start Docker containers with new configuration" -ForegroundColor Gray
    Write-Host ""
    $confirm = Read-Host "Continue? (Y/N)"
    if ($confirm -ne "Y" -and $confirm -ne "y") {
        Write-Host ""
        Write-Host "Operation cancelled by user." -ForegroundColor Yellow
        exit 0
    }
}

# Stop containers first (if running)
Stop-DockerContainers | Out-Null

# Copy configuration files
$configSuccess = Copy-ConfigurationFiles -AuthModeSuffix $authModeSuffix

# Start Docker containers
$startSuccess = Start-DockerContainers -ExpectedAuthMode $authModeSuffix

# Show summary
Show-Summary -AuthMode $authModeDisplay -ConfigSuccess $configSuccess -RestartSuccess $startSuccess

if ($configSuccess -and $startSuccess) {
    Write-Host "Authentication mode switch completed successfully!" -ForegroundColor Green
    exit 0
}
else {
    Write-Host "Authentication mode switch completed with some issues. Please check the logs above." -ForegroundColor Yellow
    exit 1
}
