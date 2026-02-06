# Arrowhead Connection Tester

An interactive .NET Core console application that guides users through testing access to Eclipse Arrowhead core services.

## Features

- **Interactive Setup** - Step-by-step guidance through authentication configuration
- **Multiple Auth Methods** - Supports Certificate, Declared, Outsourced, and No-Auth modes
- **Configuration Guidance** - Shows exactly what needs to be configured and where
- **Connection Testing** - Tests echo, OpenAPI, and discovery endpoints
- **Troubleshooting** - Provides helpful tips when connections fail
- **Management Testing** - Tests Sysop/whitelist access to /mgmt/ endpoints

## Build

```bash
cd ArrowheadConnectionTester
dotnet build
```

## Run

```bash
dotnet run
```

## Usage Flow

```
╔══════════════════════════════════════════════════════════════╗
║       Arrowhead Local Cloud - Connection Tester              ║
╚══════════════════════════════════════════════════════════════╝

Step 1: Enter the base URL (e.g., http://localhost:8443)

Step 2: Choose authentication method:
  [1] Certificate (mTLS)
  [2] Declared (Header-based)
  [3] Outsourced (Token-based)
  [4] No Authentication

Step 3: View configuration guidance for your chosen method

Step 4: Enter credentials (certificate path, system name, or token)

Step 5: Test connection and view results

Step 6: Optionally run additional tests
```

## Authentication Methods

### 1. Certificate (mTLS)

**Server Configuration:**
```properties
server.ssl.enabled=true
server.ssl.client-auth=need
authentication.policy=certificate
```

**Client Requirements:**
- PKCS12 (.p12) keystore with client certificate
- Certificate CN format: `<system>.<cloud>.<org>.<suffix1>.<suffix2>`
- Truststore with server's CA

### 2. Declared (Header-based)

**Server Configuration:**
```properties
server.ssl.enabled=false
authentication.policy=declared
```

**Header Format:**
```
Authorization: Bearer SYSTEM//<system-name>
```

### 3. Outsourced (Token-based)

**Server Configuration:**
```properties
authentication.policy=outsourced
```

**Header Format:**
```
Authorization: Bearer IDENTITY-TOKEN//<token>
```

### 4. No Authentication

**Server Configuration:**
```properties
server.ssl.enabled=false
```

## Example Session

```
Base URL [http://localhost:8443]: http://localhost:8443
Choose option [1-4]: 2

┌─ Configuration Guidance ────────────────────────────────────┐
│  DECLARED AUTHENTICATION (Header-based)                      │
│  Server: authentication.policy=declared                      │
│  Client: Authorization: Bearer SYSTEM//<system-name>         │
└───────────────────────────────────────────────────────────────┘

System name [test-system]: my-client

Testing Connection...
──────────────────────────────────────────────────────────────
  Detected service: serviceregistry
  Echo Endpoint (/monitor/echo): ✓ SUCCESS - "Got it!"
  OpenAPI Docs (/v3/api-docs):   ✓ SUCCESS

┌─ Additional Tests ──────────────────────────────────────────┐
│  [1] Test Service Discovery                                  │
│  [2] Test System Discovery                                   │
│  [3] Test Management Endpoint                                │
│  [4] Show all available endpoints                            │
│  [5] Exit                                                     │
└───────────────────────────────────────────────────────────────┘
```

## Troubleshooting

The tool provides automatic troubleshooting tips based on errors:

| Error | Possible Causes | Tips Shown |
|-------|-----------------|------------|
| Connection refused | Service not running | Check service, port, firewall |
| SSL/TLS errors | Certificate issues | Use https://, check truststore |
| 401 Unauthorized | Auth failed | Check header format, cert validity |
| 403 Forbidden | No permission | Use Sysop, check whitelist |
| 404 Not Found | Wrong path | Check service path |

## Exit Codes

| Code | Meaning |
|------|---------|
| 0 | Connection successful |
| 1 | Connection failed or error |
