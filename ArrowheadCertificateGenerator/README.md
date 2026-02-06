# Arrowhead Certificate Generator

A .NET Core console application for generating X.509 certificates for Eclipse Arrowhead local clouds.

## Features

- **Create new certificates** from existing Cloud CA (from Arrowhead default setup)
- **Generate complete certificate chain** from scratch (Master → Organization → Cloud → Systems)
- **View certificate information** for any .p12 or .crt file
- **Deployment guide** showing where to place certificates
- **Subject Alternative Names (SAN)** - Automatically includes DNS names and IP addresses for Docker and localhost compatibility

## SAN (Subject Alternative Name) Support

All generated certificates automatically include SAN extensions for compatibility with modern TLS validation:

```
DNS.1 = localhost
DNS.2 = <systemname>
DNS.3 = arrowhead-<systemname>
DNS.4+ = service-specific aliases (serviceregistry, consumerauthorization, etc.)
IP.1 = 127.0.0.1
IP.2 = ::1
```

This ensures certificates work correctly with:
- Docker container names (e.g., `arrowhead-serviceregistry`)
- Local development (`localhost`, `127.0.0.1`)
- Various Arrowhead service naming conventions

## Prerequisites

- .NET 8.0 SDK
- OpenSSL (must be in PATH)

### Installing OpenSSL

**Windows:**
```powershell
# Using winget
winget install OpenSSL.Light

# Or download from https://slproweb.com/products/Win32OpenSSL.html
```

**Linux:**
```bash
sudo apt install openssl
```

**macOS:**
```bash
brew install openssl
```

## Build

```bash
cd ArrowheadCertificateGenerator
dotnet build
```

## Run

```bash
dotnet run
```

## Usage

### Option 1: Create System/Operator Certificate

Use this when you already have Arrowhead running and want to add a new system or admin certificate.

```
What would you like to do?
  [1] Create new System/Operator certificate
  
Path to Cloud CA certificate (.p12): ./TestCloud.p12
Cloud CA password: ****

Certificate type:
  [1] SYSTEM - For applications/services
  [2] OPERATOR - For admin/Sysop access

Enter system/operator name: MyNewClient
```

**Output:** `MyNewClient.p12` signed by your Cloud CA

### Option 2: Create Complete Certificate Chain

Use this when setting up a new Arrowhead installation from scratch.

```
What would you like to do?
  [2] Create complete certificate chain from scratch

Organization name: MyCompany
Cloud name: ProductionCloud
Domain suffix [arrowhead.eu]: mycompany.internal
```

**Output:**
```
certificates/
├── master.p12                    # Root CA (keep secure!)
├── MyCompany.p12                 # Organization CA
├── ProductionCloud.p12           # Cloud CA
├── truststore.p12                # For all services
├── ServiceRegistry.p12           # Core service certs
├── Authorization.p12
├── Orchestration.p12
├── Authentication.p12
└── Sysop.p12                     # Operator/admin cert
```

### Option 3: View Certificate Information

```
Path to certificate: ./ServiceRegistry.p12
Password: ****

Certificate Information:
  Subject:      CN=ServiceRegistry.TestCloud.Company.arrowhead.eu, 2.5.4.46=#7379
  Common Name:  ServiceRegistry.TestCloud.Company.arrowhead.eu
  Valid From:   2026-01-22
  Valid To:     2027-01-22
  Type:         SYSTEM certificate (5 parts)
  DN Qualifier: Present (SYSTEM type)
```

### Option 4: Deployment Guide

Shows where to place certificates in Arrowhead services:

```
ServiceRegistry/
  └── config/
      ├── application.properties
      └── certificate/
          ├── ServiceRegistry.p12    # Service's own cert
          └── truststore.p12         # Cloud CA
```

## Certificate Types

| Type | DN Qualifier | CN Parts | Purpose |
|------|--------------|----------|---------|
| SYSTEM | `sy` (#7379) | 5 | Applications/services |
| OPERATOR | (none) | 5 | Admin/Sysop access |
| CLOUD | (none) | 4 | Cloud CA |
| ORGANIZATION | (none) | 3 | Org CA |
| MASTER | (none) | 2 | Root CA |

## Certificate Chain

```
Master (arrowhead.eu)
    ↓ signs
Organization (Company.arrowhead.eu)
    ↓ signs
Cloud (TestCloud.Company.arrowhead.eu)    ← Goes in truststore
    ↓ signs
System (MyClient.TestCloud.Company.arrowhead.eu)
```

## Custom Domain Suffix

You can use any domain suffix, not just `arrowhead.eu`:

```
Domain suffix: mycompany.internal

Result: MyClient.TestCloud.MyCompany.mycompany.internal
```

Arrowhead only validates the **number of parts** (5 for system, 4 for cloud), not the actual suffix.

## Generated Files

| File | Contains | Deploy To |
|------|----------|-----------|
| `<Service>.p12` | Service cert + private key | Service's certificate folder |
| `truststore.p12` | Cloud CA (public only) | All services (same file) |
| `Sysop.p12` | Operator cert | Admin workstation |
| `master.p12` | Root CA + key | **Keep offline/secure!** |

## Example: Complete Setup

```bash
# Generate all certificates
dotnet run

# Choose option 2, enter:
#   Organization: MyCompany
#   Cloud: ProductionCloud
#   Domain suffix: arrowhead.eu
#   Output: ./certs

# Deploy to ServiceRegistry
cp certs/ServiceRegistry.p12 ServiceRegistry/config/certificate/
cp certs/truststore.p12 ServiceRegistry/config/certificate/

# Update ServiceRegistry/config/application.properties:
server.ssl.enabled=true
server.ssl.client-auth=need
server.ssl.key-store=classpath:certificate/ServiceRegistry.p12
server.ssl.key-store-password=changeit
server.ssl.key-alias=ServiceRegistry.ProductionCloud.MyCompany.arrowhead.eu
server.ssl.trust-store=classpath:certificate/truststore.p12
server.ssl.trust-store-password=changeit
authentication.policy=certificate

# Test with Sysop certificate
curl --cert certs/Sysop.p12:changeit --cert-type P12 -k \
     https://localhost:8443/serviceregistry/monitor/echo
```
