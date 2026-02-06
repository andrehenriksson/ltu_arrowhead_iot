<#
.SYNOPSIS
    Registers an Arrowhead device, system, and services based on user input.

.DESCRIPTION
    This script prompts for a system name and entity name, then registers:
    - A device named "<entityName>Device"
    - A system with the provided system name
    - Three services: "get<EntityName>", "create<EntityName>", "list<EntityName>"
    
    All names use camelCase format.

.PARAMETER ServiceRegistryUrl
    The base URL of the Arrowhead Service Registry. Defaults to http://localhost:8443.

.PARAMETER SysopName
    The Sysop system name for authentication. Defaults to "Sysop".

.EXAMPLE
    .\Register-ArrowheadEntity.ps1
    
.EXAMPLE
    .\Register-ArrowheadEntity.ps1 -ServiceRegistryUrl "http://192.168.1.100:8443" -SysopName "MySysop"
#>

[CmdletBinding()]
param(
    [Parameter()]
    [string]$ServiceRegistryUrl = "http://localhost:8443",
    
    [Parameter()]
    [string]$SysopName = "Sysop",
    
    [Parameter()]
    [string]$SystemName,
    
    [Parameter()]
    [string]$EntityName,
    
    [Parameter()]
    [int]$SystemPort = 9000,
    
    [Parameter()]
    [string]$SystemAddress = "localhost"
)

# Function to convert string to camelCase
function ConvertTo-CamelCase {
    param([string]$Text)
    
    if ([string]::IsNullOrWhiteSpace($Text)) {
        return $Text
    }
    
    # Remove spaces and special characters, split into words
    $words = @($Text -replace '[^a-zA-Z0-9]', ' ' -split '\s+' | Where-Object { $_ })
    
    if ($words.Count -eq 0) {
        return $Text.ToLower()
    }
    
    # Handle single word case
    if ($words.Count -eq 1) {
        return [string]$words[0].ToLower()
    }
    
    # First word lowercase, rest title case
    $result = [string]$words[0].ToLower()
    for ($i = 1; $i -lt $words.Count; $i++) {
        $word = [string]$words[$i]
        if ($word.Length -eq 1) {
            $result += $word.ToUpper()
        }
        else {
            $result += $word.Substring(0, 1).ToUpper() + $word.Substring(1).ToLower()
        }
    }
    
    return $result
}

# Function to convert string to PascalCase (for service names after prefix)
function ConvertTo-PascalCase {
    param([string]$Text)
    
    if ([string]::IsNullOrWhiteSpace($Text)) {
        return $Text
    }
    
    # Remove spaces and special characters, split into words
    $words = @($Text -replace '[^a-zA-Z0-9]', ' ' -split '\s+' | Where-Object { $_ })
    
    if ($words.Count -eq 0) {
        return $Text
    }
    
    $result = ""
    foreach ($word in $words) {
        $w = [string]$word
        if ($w.Length -eq 1) {
            $result += $w.ToUpper()
        }
        else {
            $result += $w.Substring(0, 1).ToUpper() + $w.Substring(1).ToLower()
        }
    }
    
    return $result
}

# Function to make HTTP requests with authorization
function Invoke-ArrowheadRequest {
    param(
        [string]$Method,
        [string]$Url,
        [object]$Body = $null
    )
    
    $headers = @{
        "Authorization" = "Bearer SYSTEM//$SysopName"
    }
    
    try {
        if ($Body) {
            $jsonBody = $Body | ConvertTo-Json -Depth 10
            $response = Invoke-RestMethod -Uri $Url -Method $Method -Headers $headers -Body $jsonBody -ContentType "application/json" -ErrorAction Stop
        }
        else {
            $response = Invoke-RestMethod -Uri $Url -Method $Method -Headers $headers -ErrorAction Stop
        }
        
        return @{
            Success = $true
            StatusCode = 200
            Content = $response
        }
    }
    catch {
        $statusCode = 0
        $errorContent = $_.Exception.Message
        
        # Try to get status code from response
        if ($_.Exception.Response) {
            $statusCode = [int]$_.Exception.Response.StatusCode
        }
        
        # PowerShell stores the response body in ErrorDetails for failed requests
        if ($_.ErrorDetails -and $_.ErrorDetails.Message) {
            $errorContent = $_.ErrorDetails.Message
        }
        
        return @{
            Success = $false
            StatusCode = $statusCode
            Error = $errorContent
        }
    }
}

# Display banner
Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║           Arrowhead Entity Registration Script                 ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Prompt for system name if not provided
if ([string]::IsNullOrWhiteSpace($SystemName)) {
    $SystemName = Read-Host "Enter the system name"
    if ([string]::IsNullOrWhiteSpace($SystemName)) {
        Write-Host "Error: System name cannot be empty." -ForegroundColor Red
        exit 1
    }
}

# Prompt for entity name if not provided
if ([string]::IsNullOrWhiteSpace($EntityName)) {
    $EntityName = Read-Host "Enter the entity name"
    if ([string]::IsNullOrWhiteSpace($EntityName)) {
        Write-Host "Error: Entity name cannot be empty." -ForegroundColor Red
        exit 1
    }
}

# Convert to proper casing
$systemNameCamel = ConvertTo-CamelCase -Text $SystemName
$entityNameCamel = ConvertTo-CamelCase -Text $EntityName
$entityNamePascal = ConvertTo-PascalCase -Text $EntityName

# Generate names
$deviceName = "${entityNameCamel}Device"
$getServiceName = "get${entityNamePascal}"
$createServiceName = "create${entityNamePascal}"
$listServiceName = "list${entityNamePascal}"

Write-Host ""
Write-Host "Configuration Summary:" -ForegroundColor Yellow
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor DarkGray
Write-Host "  Service Registry URL: $ServiceRegistryUrl" -ForegroundColor White
Write-Host "  Device Name:          $deviceName" -ForegroundColor White
Write-Host "  System Name:          $systemNameCamel" -ForegroundColor White
Write-Host "  System Address:       $SystemAddress" -ForegroundColor White
Write-Host "  System Port:          $SystemPort" -ForegroundColor White
Write-Host "  Services:" -ForegroundColor White
Write-Host "    - $getServiceName" -ForegroundColor White
Write-Host "    - $createServiceName" -ForegroundColor White
Write-Host "    - $listServiceName" -ForegroundColor White
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor DarkGray
Write-Host ""

# Confirm before proceeding
$confirm = Read-Host "Proceed with registration? (Y/n)"
if ($confirm -and $confirm.ToLower() -ne "y") {
    Write-Host "Registration cancelled." -ForegroundColor Yellow
    exit 0
}

Write-Host ""

# Step 1: Register Device using device-discovery/register
# Using Sysop auth to register device with specified name
Write-Host "Step 1/3: Registering device '$deviceName'..." -ForegroundColor Cyan

$deviceRequest = @{
    name = $deviceName
    addresses = @($SystemAddress)
    metadata = @{}
}

$deviceUrl = "$ServiceRegistryUrl/serviceregistry/device-discovery/register"
$deviceHeaders = @{
    "Authorization" = "Bearer SYSTEM//$SysopName"
}

try {
    $jsonBody = $deviceRequest | ConvertTo-Json -Depth 10
    $deviceResponse = Invoke-RestMethod -Uri $deviceUrl -Method POST -Headers $deviceHeaders -Body $jsonBody -ContentType "application/json" -ErrorAction Stop
    Write-Host "  ✓ Device '$deviceName' registered successfully!" -ForegroundColor Green
    Write-Host "    Created at: $($deviceResponse.createdAt)" -ForegroundColor DarkGray
}
catch {
    $errorContent = $_.Exception.Message
    if ($_.ErrorDetails -and $_.ErrorDetails.Message) {
        $errorContent = $_.ErrorDetails.Message
    }
    
    if ($errorContent -match "already exists") {
        Write-Host "  ⚠ Device '$deviceName' already exists (skipping)" -ForegroundColor Yellow
    }
    else {
        Write-Host "  ✗ Failed to register device." -ForegroundColor Red
        Write-Host "    Error: $errorContent" -ForegroundColor Red
    }
}

# Step 2: Register System using system-discovery/register
# Note: System name is taken from auth header, so we authenticate as the system
Write-Host ""
Write-Host "Step 2/3: Registering system '$systemNameCamel'..." -ForegroundColor Cyan

$systemRequest = @{
    version = "1.0.0"
    addresses = @($SystemAddress)
    deviceName = $deviceName
}

$systemUrl = "$ServiceRegistryUrl/serviceregistry/system-discovery/register"
$systemHeaders = @{
    "Authorization" = "Bearer SYSTEM//$systemNameCamel"
}

try {
    $jsonBody = $systemRequest | ConvertTo-Json -Depth 10
    $systemResponse = Invoke-RestMethod -Uri $systemUrl -Method POST -Headers $systemHeaders -Body $jsonBody -ContentType "application/json" -ErrorAction Stop
    Write-Host "  ✓ System '$systemNameCamel' registered successfully!" -ForegroundColor Green
    Write-Host "    Created at: $($systemResponse.createdAt)" -ForegroundColor DarkGray
}
catch {
    $errorContent = $_.Exception.Message
    if ($_.ErrorDetails -and $_.ErrorDetails.Message) {
        $errorContent = $_.ErrorDetails.Message
    }
    
    if ($errorContent -match "already exists") {
        Write-Host "  ⚠ System '$systemNameCamel' already exists (skipping)" -ForegroundColor Yellow
    }
    else {
        Write-Host "  ✗ Failed to register system." -ForegroundColor Red
        Write-Host "    Error: $errorContent" -ForegroundColor Red
    }
}

# Step 3: Register Services
Write-Host ""
Write-Host "Step 3/3: Registering services..." -ForegroundColor Cyan

$serviceNames = @($getServiceName, $createServiceName, $listServiceName)
$servicePort = $SystemPort

foreach ($serviceName in $serviceNames) {
    Write-Host "  Registering service '$serviceName'..." -ForegroundColor White
    
    $serviceRequest = @{
        serviceDefinitionName = $serviceName
        version = "1.0.0"
        metadata = @{
            description = "Auto-generated service for $entityNamePascal entity"
        }
        interfaces = @(
            @{
                templateName = "generic_http"
                protocol = "HTTP"
                policy = "NONE"
                properties = @{
                    accessAddresses = @($SystemAddress)
                    accessPort = $servicePort
                    basePath = "/api/$entityNameCamel"
                }
            }
        )
    }
    
    # Use the service-discovery/register endpoint with system auth
    $serviceUrl = "$ServiceRegistryUrl/serviceregistry/service-discovery/register"
    
    # For service registration, we need to authenticate as the system
    $headers = @{
        "Authorization" = "Bearer SYSTEM//$systemNameCamel"
    }
    
    try {
        $jsonBody = $serviceRequest | ConvertTo-Json -Depth 10
        $response = Invoke-RestMethod -Uri $serviceUrl -Method POST -Headers $headers -Body $jsonBody -ContentType "application/json" -ErrorAction Stop
        
        Write-Host "    ✓ Service '$serviceName' registered successfully!" -ForegroundColor Green
        if ($response.instanceId) {
            Write-Host "      Instance ID: $($response.instanceId)" -ForegroundColor DarkGray
        }
    }
    catch {
        $statusCode = 0
        $errorContent = $_.Exception.Message
        
        # Try to get status code from response
        if ($_.Exception.Response) {
            $statusCode = [int]$_.Exception.Response.StatusCode
        }
        
        # PowerShell stores the response body in ErrorDetails for failed requests
        if ($_.ErrorDetails -and $_.ErrorDetails.Message) {
            $errorContent = $_.ErrorDetails.Message
        }
        
        # Check if service already exists
        if ($statusCode -eq 400 -and $errorContent -match "already exists") {
            Write-Host "    ⚠ Service '$serviceName' already exists (skipping)" -ForegroundColor Yellow
        }
        else {
            Write-Host "    ✗ Failed to register service. Status: $statusCode" -ForegroundColor Red
            Write-Host "      Error: $errorContent" -ForegroundColor Red
        }
    }
}

# Summary
Write-Host ""
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor DarkGray
Write-Host "Registration Complete!" -ForegroundColor Green
Write-Host ""
Write-Host "Registered entities:" -ForegroundColor White
Write-Host "  Device:  $deviceName" -ForegroundColor Cyan
Write-Host "  System:  $systemNameCamel" -ForegroundColor Cyan
Write-Host "  Services:" -ForegroundColor White
Write-Host "    - $getServiceName" -ForegroundColor Cyan
Write-Host "    - $createServiceName" -ForegroundColor Cyan
Write-Host "    - $listServiceName" -ForegroundColor Cyan
Write-Host ""
Write-Host "To query registered systems:" -ForegroundColor DarkGray
Write-Host "  Invoke-WebRequest -Uri `"$ServiceRegistryUrl/serviceregistry/mgmt/systems/query`" -Method POST -Headers @{`"Authorization`"=`"Bearer SYSTEM//$SysopName`"; `"Content-Type`"=`"application/json`"} -Body `"{}@`"" -ForegroundColor DarkGray
Write-Host ""
