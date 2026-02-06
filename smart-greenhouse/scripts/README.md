# Smart Greenhouse Scripts

This folder contains utility scripts for managing the Smart Greenhouse solution.

## Generate-Certificates.ps1

Generates X.509 certificates for all Smart Greenhouse services, enabling mTLS authentication with the Arrowhead Core System.

### Prerequisites

- **OpenSSL** must be installed and available in PATH
  ```powershell
  # Install on Windows
  winget install OpenSSL.Light
  ```

### Usage

```powershell
# Basic usage (uses TestCloud.p12 from scripts folder)
.\Generate-Certificates.ps1

# Specify custom password
.\Generate-Certificates.ps1 -Password "mypassword"

# Specify custom CA path and password
.\Generate-Certificates.ps1 -CloudCAPath "C:\path\to\TestCloud.p12" -CloudCAPassword "capassword"
```

### What it does

1. Extracts the Cloud CA (TestCloud) from the P12 file
2. For each service, generates:
   - 2048-bit RSA private key
   - Certificate Signing Request (CSR) with proper DN Qualifier (`sy` for SYSTEM type)
   - X.509 certificate signed by the Cloud CA with SAN extensions
   - PKCS12 keystore (`.p12`) containing cert + key + CA chain
   - Truststore with the full CA chain (TestCloud → Company → arrowhead.eu root)
3. Copies certificates to each service's `certificates/` folder

### Generated Certificates

| Service | Certificate File | Destination |
|---------|------------------|-------------|
| greenhouse-sensors | `greenhouse-sensors.p12` | `greenhouse-sensors/certificates/` |
| greenhouse-actuators | `greenhouse-actuators.p12` | `greenhouse-actuators/certificates/` |
| climate-controller | `climate-controller.p12` | `climate-controller/certificates/` |
| irrigation-controller | `irrigation-controller.p12` | `irrigation-controller/certificates/` |
| weather-station | `weather-station.p12` | `weather-station/certificates/` |
| greenhouse-dashboard | `greenhouse-dashboard.p12` | `greenhouse-dashboard/certificates/` |

### Certificate Details

- **Type**: SYSTEM certificates (DN Qualifier = `sy`)
- **Validity**: 365 days
- **Key Size**: 2048-bit RSA
- **Default Password**: `123456`
- **Cloud CA**: `TestCloud.Company.arrowhead.eu`

### SAN (Subject Alternative Name) Extensions

Each certificate includes the following SANs for Docker and localhost compatibility:
- `localhost`
- `<systemname>`
- `arrowhead-<systemname>`
- Arrowhead core service names
- `127.0.0.1` (IPv4)
- `::1` (IPv6)

## Included Files

- `TestCloud.p12` - Cloud CA certificate for signing (from Arrowhead default certificates)
- `truststore.p12` - Truststore with full CA chain (TestCloud → Company → arrowhead.eu root)

## Troubleshooting

### "OpenSSL not found"
Install OpenSSL and ensure it's in your PATH:
```powershell
winget install OpenSSL.Light
# Restart terminal after installation
```

### "Cloud CA certificate not found"
The script looks for `TestCloud.p12` in:
1. The scripts folder (default)
2. `../ah5-common-java-spring/certificates/`
3. `../certs/`

### "Failed to extract CA private key"
Check that the Cloud CA password is correct (default: `123456`)
