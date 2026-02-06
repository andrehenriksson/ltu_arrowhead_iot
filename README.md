# Arrowhead Local Cloud - Smart Greenhouse IoT

An Eclipse Arrowhead Framework v5.2 Local Cloud implementation with a Smart Greenhouse IoT demonstration system.

**Main repo source:** https://github.com/eclipse-arrowhead/ah5-core-java-spring

---

## 📁 Project Structure

```
ltu_arrowhead_iot/
├── compose.yaml                    # Docker Compose for Arrowhead Core
├── .env                            # Environment variables (CLOUD_DIR, passwords)
├── generate-client-cert.ps1        # Generate client certificates
│
├── ArrowheadCertificateGenerator/  # Tool: Generate X.509 certificates
├── ArrowheadCertificateValidator/  # Tool: Validate certificate format
├── ArrowheadConnectionTester/      # Tool: Test Arrowhead connectivity
├── ArrowheadPortal/                # Web UI: Management portal (Blazor)
│
├── ServiceRegistry/config/         # Service Registry configuration
├── DynamicServiceOrchestration/config/  # Orchestrator configuration
├── ConsumerAuthorization/config/   # Authorization configuration
│
├── config-templates/               # Authentication mode templates & scripts
│   ├── Switch-AuthenticationMode.ps1
│   ├── *-declared.properties       # Declared auth templates
│   └── *-certificate.properties    # Certificate auth templates
│
├── certs/                          # CA certificates and tools
│   ├── TestCloud.p12               # Cloud CA certificate
│   └── tools/                      # Token creation tools
│
└── smart-greenhouse/               # Demo application (6 systems, 7 services)
    ├── Start-SmartGreenhouse.ps1   # Start all greenhouse services
    ├── scripts/
    │   └── Generate-Certificates.ps1  # Generate certs for all services
    └── docs/                       # Arrowhead documentation (SoSD, SysD, IDD, SD)
```

---

## 🔧 Arrowhead Tools

This repository includes several .NET tools for working with Arrowhead:

| Tool | Description |
|------|-------------|
| **[ArrowheadCertificateGenerator](ArrowheadCertificateGenerator/)** | Generate X.509 certificates for systems. Create from existing Cloud CA or generate complete certificate chains (Master → Organization → Cloud → Systems). Includes SAN support for Docker/localhost. |
| **[ArrowheadCertificateValidator](ArrowheadCertificateValidator/)** | Validate certificates against Arrowhead 5.x requirements. Checks CN format (5 parts for systems, 4 for clouds), DN Qualifier (`sy` for SYSTEM type), and chain validity. |
| **[ArrowheadConnectionTester](ArrowheadConnectionTester/)** | Interactive console app to test connectivity to Arrowhead core services. Supports Certificate, Declared, and Outsourced authentication. Tests echo, OpenAPI, and management endpoints. |
| **[ArrowheadPortal](ArrowheadPortal/)** | Modern Blazor web portal for managing Arrowhead Local Cloud. Dashboard, systems/services/devices management, authorization policies, and orchestration. Built with MudBlazor. |

### Running the Tools

```powershell
# Certificate Generator
cd ArrowheadCertificateGenerator
dotnet run

# Certificate Validator
cd ArrowheadCertificateValidator
dotnet run -- validate path/to/certificate.p12

# Connection Tester
cd ArrowheadConnectionTester
dotnet run

# Management Portal (web UI on http://localhost:5000)
cd ArrowheadPortal
dotnet run --project src/ArrowheadPortal.Web
```

---

## 🚀 Quick Start

### Prerequisites

- **Docker Desktop** - For running Arrowhead Core services
- **.NET 10 SDK** - For running the Smart Greenhouse demo
- **OpenSSL** - For certificate generation (`winget install OpenSSL.Light`)

### Step 1: Configure Environment

Edit the `.env` file to set your cloud directory path:

```dotenv
CLOUD_DIR=C:\path\to\ltu_arrowhead_iot
DOMAIN_NAME=localhost
DB_ROOT_PSW=db1234
DB_AH_OPERATOR_PSW=ah1234
```

### Step 2: Start Arrowhead Core Services

```powershell
# Start all core services (ServiceRegistry, Orchestrator, Authorization)
docker compose up -d

# Check status
docker compose ps

# View logs
docker compose logs -f
```

This starts:
| Service | Port | Description |
|---------|------|-------------|
| Service Registry | 8443 | Service registration & discovery |
| Dynamic Orchestrator | 8441 | Service orchestration |
| Consumer Authorization | 8445 | Access control |

### Step 3: Start Smart Greenhouse (Demo)

```powershell
cd smart-greenhouse

# Development mode (no SSL, token-based auth)
.\Start-SmartGreenhouse.ps1 -AuthMode Declared

# Production mode (mTLS, certificate auth)
.\Start-SmartGreenhouse.ps1 -AuthMode Certificate
```

Open dashboard at: http://localhost:5200

---

## 🔐 Authentication Modes

The system supports two authentication modes:

| Mode | SSL | Auth Method | Use Case |
|------|-----|-------------|----------|
| **Declared** | ❌ | Bearer token (`SYSTEM//{name}`) | Development |
| **Certificate** | ✅ | X.509 mTLS | Production |

### Switching Authentication Mode

Use the interactive script in `config-templates`:

```powershell
cd config-templates
.\Switch-AuthenticationMode.ps1
```

**Menu Options:**
1. **Declared Authentication** - Switch to development mode
2. **Certificate Authentication** - Switch to production mode  
3. **Check Current Status** - View current mode in containers/files
4. **Clean Up Backup Files** - Remove old backups
5. **Quit**

The script will:
1. Stop Docker containers
2. Backup existing configuration
3. Copy the appropriate template files
4. Restart containers with new configuration

---

## 🔑 Certificate Generation

### Generate a Single Client Certificate

Use the root-level script to create a certificate for any new system:

```powershell
# Generate certificate for a new system
.\generate-client-cert.ps1 -ClientName "my-system"

# With custom output directory
.\generate-client-cert.ps1 -ClientName "my-system" -OutputDir "C:\certs"

# With custom password
.\generate-client-cert.ps1 -ClientName "my-system" -Password "mysecret"
```

**Generated Files:**
- `my-system.p12` - PKCS12 keystore (certificate + private key)
- `truststore.p12` - Trust store with CA chain

**Certificate Details:**
- CN: `my-system.TestCloud.Company.arrowhead.eu`
- Signed by: TestCloud CA
- Validity: 365 days
- DN Qualifier: `sy` (SYSTEM type)

### Generate Smart Greenhouse Certificates

For the demo application, use the dedicated script:

```powershell
cd smart-greenhouse\scripts
.\Generate-Certificates.ps1
```

This generates certificates for all 6 greenhouse systems with proper configuration.

---

## 📋 Configuration Templates

The `config-templates/` directory contains ready-to-use configuration files:

| File | Description |
|------|-------------|
| `serviceregistry-declared.properties` | ServiceRegistry - token auth |
| `serviceregistry-certificate.properties` | ServiceRegistry - mTLS |
| `consumerauthorization-declared.properties` | Authorization - token auth |
| `consumerauthorization-certificate.properties` | Authorization - mTLS |
| `dynamicserviceorchestration-declared.properties` | Orchestrator - token auth |
| `dynamicserviceorchestration-certificate.properties` | Orchestrator - mTLS |

### Key Configuration Differences

| Setting | Declared | Certificate |
|---------|----------|-------------|
| `authentication.policy` | `declared` | `certificate` |
| `server.ssl.enabled` | `false` | `true` |
| `server.ssl.client-auth` | `none` | `need` |

---

## 🌱 Smart Greenhouse Demo

A complete IoT demonstration with 6 systems and 7 services:

| System | Port | Services |
|--------|------|----------|
| greenhouse-sensors | 8301 | `getPlantConditions` |
| weather-station | 8302 | `getWeatherData` |
| climate-controller | 8401 | `getEnergySavingRecommendation` |
| irrigation-controller | 8501 | `getIrrigationStatus`, `controlIrrigation` |
| greenhouse-actuators | 8502 | `getActuatorStatus`, `controlActuator` |
| greenhouse-dashboard | 5200 | Web UI (Blazor) |

See [smart-greenhouse/README.md](smart-greenhouse/README.md) for detailed documentation.

---

## 🛠️ Common Operations

### View Service Registry Contents

```powershell
# Declared mode
Invoke-RestMethod -Uri "http://localhost:8443/serviceregistry/mgmt/systems" `
    -Headers @{ Authorization = "Bearer SYSTEM//sysop" }

# Certificate mode (with client cert)
Invoke-RestMethod -Uri "https://localhost:8443/serviceregistry/mgmt/systems" `
    -Certificate (Get-PfxCertificate -FilePath "certificates\my-system.p12")
```

### Reset Databases

```powershell
# Stop containers
docker compose down

# Remove volumes (deletes all data)
docker volume rm ltu_arrowhead_iot_arrowhead_serviceregistry_db_volume
docker volume rm ltu_arrowhead_iot_arrowhead_serviceorchestration_dynamic_db_volume
docker volume rm ltu_arrowhead_iot_arrowhead_consumerauthorization_db_volume

# Restart
docker compose up -d
```

### View Container Logs

```powershell
# All services
docker compose logs -f

# Specific service
docker compose logs -f serviceregistry
docker compose logs -f serviceorchestration-dynamic
docker compose logs -f consumerauthorization
```

---

## 📚 Documentation

- [Smart Greenhouse README](smart-greenhouse/README.md) - Demo application guide
- [Config Templates README](config-templates/README.md) - Authentication switching guide
- [Smart Greenhouse Docs](smart-greenhouse/docs/) - Full Arrowhead documentation (SoSD, SysD, IDD, SD)

---

## 🔗 References

- [Eclipse Arrowhead](https://arrowhead.eu/)
- [Arrowhead v5.2 Documentation](https://aitia-iiot.github.io/ah5-docs-java-spring/)
- [ah5-core-java-spring GitHub](https://github.com/eclipse-arrowhead/ah5-core-java-spring)


