# Arrowhead Certificate Validator

A .NET Core console application that validates X.509 certificates according to Eclipse Arrowhead 5.x requirements.

## Certificate Format Requirements

Arrowhead certificates must have a Common Name (CN) with the correct number of dot-separated parts:

| Certificate Type | Parts | Format |
|------------------|-------|--------|
| System | 5 | `<system>.<cloud>.<organization>.<suffix1>.<suffix2>` |
| Cloud | 4 | `<cloud>.<organization>.<suffix1>.<suffix2>` |

### Domain Suffix is Customizable!

**Important:** Arrowhead only validates the **number of parts**, NOT the actual suffix values.

While the default/convention is `arrowhead.eu`, you can use **any domain suffix**:

| Example CN | Valid? |
|------------|--------|
| `MyClient.TestCloud.Company.arrowhead.eu` | ✅ Yes (default) |
| `MyClient.TestCloud.Company.mycompany.com` | ✅ Yes |
| `MyClient.TestCloud.Company.private.local` | ✅ Yes |
| `MyClient.TestCloud.Company.iot.internal` | ✅ Yes |

This is verified in the Arrowhead source code (`Constants.java`):
```java
public static final int SYSTEM_CERT_CN_LENGTH = 5;  // Only checks count!
public static final int CLOUD_CERT_CN_LENGTH = 4;
```

### Identity Types

| Type | DN Qualifier | Description |
|------|--------------|-------------|
| SYSTEM | `2.5.4.46=#7379` | Application/service identity |
| CLOUD | (none) | Cloud-level CA certificate |
| OPERATOR | (none) | Human operator identity |

## Build

```bash
cd ArrowheadCertificateValidator
dotnet build
```

## Usage

### Validate a single certificate

```bash
# PEM/CRT file
dotnet run -- MyClient.crt

# PKCS12 with password
dotnet run -- MyClient.p12 123456

# Validate against expected cloud
dotnet run -- MyClient.p12 123456 --cloud TestCloud
```

### Example Output

```
Arrowhead Certificate Validator
================================

Certificate Subject: CN=MyClient.TestCloud.Company.arrowhead.eu, OU=2.5.4.46=#7379
Common Name (CN):    MyClient.TestCloud.Company.arrowhead.eu

✓ Certificate is VALID for Arrowhead

  System Name:   MyClient
  Cloud Name:    TestCloud
  Organization:  Company
  Identity Type: SYSTEM
```

### Invalid Certificate Output

```
Certificate Subject: CN=invalid.cert
Common Name (CN):    invalid.cert

✗ Certificate is INVALID for Arrowhead

Errors:
  - Common Name must have exactly 5 parts (found 2): <system>.<cloud>.<organization>.arrowhead.eu
```

## Programmatic Usage

```csharp
using ArrowheadCertificateValidator;
using System.Security.Cryptography.X509Certificates;

// Load certificate
var cert = new X509Certificate2("MyClient.p12", "password");

// Validate
var result = ArrowheadCertificateValidator.Validate(cert);

if (result.IsValid)
{
    Console.WriteLine($"System: {result.SystemName}");
    Console.WriteLine($"Cloud: {result.CloudName}");
    Console.WriteLine($"Type: {result.IdentityType}");
}
else
{
    foreach (var error in result.Errors)
    {
        Console.WriteLine($"Error: {error}");
    }
}
```

### Validate with Truststore

```csharp
// Create validator with truststore
var validator = new TruststoreValidator("truststore.p12", "password", expectedCloud: "TestCloud");

// List all trusted certificates
validator.ListTrustedCertificates();

// Validate a certificate against the truststore
var result = validator.ValidateFromFile("MyClient.p12", "password");
```

## Validation Rules

1. **CN Part Count**: System certs need 5 parts, Cloud certs need 4 parts
2. **Valid Characters**: Names can only contain `a-z`, `A-Z`, `0-9`, `-`, `_`
3. **Cloud Matching**: Client cloud must match server cloud (if specified)
4. **Chain Validation**: Certificate must chain to trusted CA
5. **Domain Suffix**: Any suffix is valid (not limited to `arrowhead.eu`)

## Exit Codes

| Code | Meaning |
|------|---------|
| 0 | Certificate is valid |
| 1 | Certificate is invalid or error occurred |
