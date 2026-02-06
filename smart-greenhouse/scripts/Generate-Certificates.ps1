# Smart Greenhouse Certificate Generator
# Generates X.509 certificates for all smart-greenhouse services using OpenSSL
# Certificates are signed by the TestCloud CA from Arrowhead

param(
    [string]$Password = "123456",
    [string]$CloudCAPath = "",
    [string]$CloudCAPassword = "123456"
)

$ErrorActionPreference = "Stop"

# Script location
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectRoot = Split-Path -Parent $ScriptDir

# Certificate configuration
$DomainSuffix = "arrowhead.eu"
$Organization = "Company"
$CloudName = "TestCloud"
$CloudCN = "$CloudName.$Organization.$DomainSuffix"

# Services to generate certificates for (matches appsettings.json SystemName values)
$Services = @(
    @{ Name = "greenhousesensors"; Folder = "greenhouse-sensors" },
    @{ Name = "greenhouseactuators"; Folder = "greenhouse-actuators" },
    @{ Name = "climatecontroller"; Folder = "climate-controller" },
    @{ Name = "irrigationcontroller"; Folder = "irrigation-controller" },
    @{ Name = "weatherstation"; Folder = "weather-station" },
    @{ Name = "greenhouse-dashboard"; Folder = "greenhouse-dashboard" }
)

Write-Host "╔══════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║     Smart Greenhouse Certificate Generator                   ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Check for OpenSSL
try {
    $opensslVersion = & openssl version 2>&1
    Write-Host "✓ OpenSSL found: $opensslVersion" -ForegroundColor Green
} catch {
    Write-Host "✗ OpenSSL not found in PATH. Please install OpenSSL first." -ForegroundColor Red
    Write-Host "  Windows: winget install OpenSSL.Light" -ForegroundColor Yellow
    exit 1
}

# Find Cloud CA certificate
if ([string]::IsNullOrEmpty($CloudCAPath)) {
    # Check common locations
    $possiblePaths = @(
        "$ScriptDir\TestCloud.p12",
        "$ProjectRoot\..\certs\TestCloud.p12",
        "$ProjectRoot\..\ah5-common-java-spring\certificates\TestCloud.p12"
    )
    
    foreach ($path in $possiblePaths) {
        if (Test-Path $path) {
            $CloudCAPath = (Resolve-Path $path).Path
            break
        }
    }
}

if ([string]::IsNullOrEmpty($CloudCAPath) -or -not (Test-Path $CloudCAPath)) {
    Write-Host "✗ Cloud CA certificate not found!" -ForegroundColor Red
    Write-Host "  Please copy TestCloud.p12 to: $ScriptDir" -ForegroundColor Yellow
    Write-Host "  Or specify path: .\Generate-Certificates.ps1 -CloudCAPath 'path\to\TestCloud.p12'" -ForegroundColor Yellow
    exit 1
}

Write-Host "✓ Cloud CA found: $CloudCAPath" -ForegroundColor Green
Write-Host ""

# Create temp directory for intermediate files
$TempDir = Join-Path $env:TEMP "greenhouse_certs_$(Get-Random)"
New-Item -ItemType Directory -Path $TempDir -Force | Out-Null

# Create minimal OpenSSL config file (needed on some Windows installations)
$opensslConfig = Join-Path $TempDir "openssl.cnf"
$configContent = @"
[req]
distinguished_name = req_distinguished_name
prompt = no

[req_distinguished_name]
CN = placeholder
"@
Set-Content -Path $opensslConfig -Value $configContent -Encoding UTF8
$env:OPENSSL_CONF = $opensslConfig

try {
    # Extract CA key and cert from P12
    Write-Host "Extracting Cloud CA..." -ForegroundColor Yellow
    $caKeyPath = Join-Path $TempDir "ca.key"
    $caCertPath = Join-Path $TempDir "ca.crt"
    
    & openssl pkcs12 -in $CloudCAPath -nocerts -nodes -out $caKeyPath -passin "pass:$CloudCAPassword" 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to extract CA private key. Check password."
    }
    
    & openssl pkcs12 -in $CloudCAPath -nokeys -out $caCertPath -passin "pass:$CloudCAPassword" 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to extract CA certificate."
    }
    
    Write-Host "✓ Cloud CA extracted successfully" -ForegroundColor Green
    Write-Host ""
    
    # Extract full CA chain for truststore (all certs from the CA P12)
    # This includes TestCloud, Company, and root CA certs
    $fullChainPath = Join-Path $TempDir "full-ca-chain.pem"
    & openssl pkcs12 -in $CloudCAPath -cacerts -nokeys -out $fullChainPath -passin "pass:$CloudCAPassword" 2>&1 | Out-Null
    
    # Also get the CA cert itself (not just the chain above it)
    $caCertOnlyPath = Join-Path $TempDir "ca-only.pem"
    & openssl pkcs12 -in $CloudCAPath -clcerts -nokeys -out $caCertOnlyPath -passin "pass:$CloudCAPassword" 2>&1 | Out-Null
    
    # Combine them for the full truststore chain
    $truststoreChainPath = Join-Path $TempDir "truststore-chain.pem"
    Get-Content $caCertOnlyPath | Set-Content $truststoreChainPath
    if (Test-Path $fullChainPath) {
        Get-Content $fullChainPath | Add-Content $truststoreChainPath
    }
    
    # Generate certificate for each service
    foreach ($service in $Services) {
        $systemName = $service.Name
        $folderName = $service.Folder
        $cn = "$systemName.$CloudCN"
        
        Write-Host "Generating certificate for: $systemName" -ForegroundColor Cyan
        
        # Create output directory
        $outputDir = Join-Path $ProjectRoot $folderName "certificates"
        if (-not (Test-Path $outputDir)) {
            New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
        }
        
        # Paths for intermediate files
        $keyPath = Join-Path $TempDir "$systemName.key"
        $csrPath = Join-Path $TempDir "$systemName.csr"
        $certPath = Join-Path $TempDir "$systemName.crt"
        $extPath = Join-Path $TempDir "$systemName_ext.cnf"
        $p12Path = Join-Path $outputDir "$systemName.p12"
        
        # Generate private key
        Write-Host "  - Generating private key..." -ForegroundColor Gray
        & openssl genrsa -out $keyPath 2048 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Failed to generate key for $systemName" }
        
        # Create OpenSSL config for CSR with DN Qualifier (required by Arrowhead)
        Write-Host "  - Creating certificate signing request..." -ForegroundColor Gray
        $csrConfigPath = Join-Path $TempDir "$systemName-csr.cnf"
        $csrConfigContent = @"
[req]
distinguished_name = req_dn
prompt = no

[req_dn]
CN = $cn
dnQualifier = sy
"@
        Set-Content -Path $csrConfigPath -Value $csrConfigContent -Encoding UTF8
        
        # Generate CSR using config file
        & openssl req -new -key $keyPath -out $csrPath -config $csrConfigPath 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Failed to create CSR for $systemName" }
        
        # Create SAN extension file with subject preservation
        Write-Host "  - Creating SAN extension..." -ForegroundColor Gray
        $sanContent = @"
basicConstraints = CA:FALSE
keyUsage = digitalSignature, keyEncipherment
extendedKeyUsage = serverAuth, clientAuth
subjectAltName = @alt_names

[alt_names]
DNS.1 = localhost
DNS.2 = $systemName
DNS.3 = arrowhead-$systemName
DNS.4 = $($systemName.ToLower())
DNS.5 = serviceregistry
DNS.6 = consumerauthorization
DNS.7 = dynamicserviceorchestration
DNS.8 = serviceorchestration-dynamic
DNS.9 = arrowhead-serviceregistry
DNS.10 = arrowhead-consumerauthorization
DNS.11 = arrowhead-serviceorchestration-dynamic
IP.1 = 127.0.0.1
IP.2 = ::1
"@
        Set-Content -Path $extPath -Value $sanContent -Encoding UTF8
        
        # Sign with Cloud CA (using -copy_extensions to preserve DNQ from CSR)
        Write-Host "  - Signing with Cloud CA..." -ForegroundColor Gray
        & openssl x509 -req -days 365 -in $csrPath -CA $caCertPath -CAkey $caKeyPath `
            -CAcreateserial -out $certPath -extfile $extPath -copy_extensions copy 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { 
            # Fallback without copy_extensions for older OpenSSL versions
            & openssl x509 -req -days 365 -in $csrPath -CA $caCertPath -CAkey $caKeyPath `
                -CAcreateserial -out $certPath -extfile $extPath 2>&1 | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Failed to sign certificate for $systemName" }
        }
        
        # Create P12 keystore with full certificate chain
        Write-Host "  - Creating PKCS12 keystore..." -ForegroundColor Gray
        & openssl pkcs12 -export -in $certPath -inkey $keyPath -certfile $truststoreChainPath `
            -out $p12Path -name $cn -passout "pass:$Password" 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Failed to create P12 for $systemName" }
        
        # Create truststore with full CA chain (needed for .NET certificate validation)
        $truststorePath = Join-Path $outputDir "truststore.p12"
        Write-Host "  - Creating truststore with full CA chain..." -ForegroundColor Gray
        
        # Remove existing truststore first
        if (Test-Path $truststorePath) {
            Remove-Item $truststorePath -Force
        }
        
        # Split PEM file and import each certificate separately
        $pemContent = Get-Content $truststoreChainPath -Raw
        $certs = [regex]::Matches($pemContent, '-----BEGIN CERTIFICATE-----[\s\S]*?-----END CERTIFICATE-----')
        $certIndex = 1
        foreach ($cert in $certs) {
            $certFile = Join-Path $TempDir "trust-cert-$certIndex.crt"
            Set-Content -Path $certFile -Value $cert.Value -Encoding UTF8
            
            # Extract CN for alias
            $certSubject = & openssl x509 -in $certFile -noout -subject 2>&1
            $alias = "ca-$certIndex"
            if ($certSubject -match "CN\s*=\s*([^,/]+)") {
                $alias = $Matches[1].Trim().ToLower()
            }
            
            & keytool -importcert -file $certFile -keystore $truststorePath `
                -storepass $Password -alias $alias -noprompt -storetype PKCS12 2>&1 | Out-Null
            $certIndex++
        }
        
        if ($certIndex -eq 1) {
            throw "No certificates found in CA chain for truststore"
        }
        
        Write-Host "  ✓ Certificate created: $p12Path" -ForegroundColor Green
        Write-Host "  ✓ Truststore created: $truststorePath (with $($certIndex - 1) CA certs)" -ForegroundColor Green
        Write-Host ""
    }
    
    Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Green
    Write-Host "✓ All certificates generated successfully!" -ForegroundColor Green
    Write-Host "═══════════════════════════════════════════════════════════════" -ForegroundColor Green
    Write-Host ""
    Write-Host "Certificate Details:" -ForegroundColor Cyan
    Write-Host "  - Password: $Password" -ForegroundColor White
    Write-Host "  - Cloud CA: $CloudCN" -ForegroundColor White
    Write-Host "  - Valid for: 365 days" -ForegroundColor White
    Write-Host ""
    Write-Host "Generated certificates:" -ForegroundColor Cyan
    foreach ($service in $Services) {
        $certPath = Join-Path $ProjectRoot $service.Folder "certificates" "$($service.Name).p12"
        Write-Host "  - $certPath" -ForegroundColor White
    }
    Write-Host ""
    Write-Host "Note: Make sure appsettings.json files have matching certificate settings:" -ForegroundColor Yellow
    Write-Host '  "Certificate": {' -ForegroundColor Gray
    Write-Host '    "KeyStorePath": "certificates/<systemname>.p12",' -ForegroundColor Gray
    Write-Host '    "KeyStorePassword": "123456",' -ForegroundColor Gray
    Write-Host '    "TrustStorePath": "certificates/truststore.p12",' -ForegroundColor Gray
    Write-Host '    "TrustStorePassword": "123456"' -ForegroundColor Gray
    Write-Host '  }' -ForegroundColor Gray
    
} catch {
    Write-Host "✗ Error: $_" -ForegroundColor Red
    exit 1
} finally {
    # Cleanup temp directory
    if (Test-Path $TempDir) {
        Remove-Item -Path $TempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
