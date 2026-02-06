# Interface Design Description (IDD)

## getPlantConditions

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Overview

| Property | Value |
|----------|-------|
| Service Definition | `getPlantConditions` |
| Version | 1.0.0 |
| Provider System | greenhouse-sensors |
| Interface Type | HTTP/REST |
| Encoding | JSON |
| Security | Token (Declared) / Certificate (Production) |

### 1.1 Purpose

Provides current environmental conditions from the plant chamber including temperature, humidity, and CO₂ levels.

---

## 2. Interface Specification

### 2.1 Endpoint

| Property | Value |
|----------|-------|
| Method | GET |
| Path | `/api/conditions` |
| Base URL | `http://localhost:8301` (Development) |
| Base URL | `https://localhost:8301` (Production) |

### 2.2 Request

#### Headers

| Header | Required | Description |
|--------|----------|-------------|
| Authorization | Yes (Declared mode) | `Bearer SYSTEM//{consumer-name}` |
| Content-Type | No | Not required for GET |

#### Query Parameters

None

#### Request Body

None

### 2.3 Response

#### Success Response (200 OK)

```json
{
  "temperature": 24.5,
  "humidity": 65.0,
  "co2Level": 800.0,
  "timestamp": "2026-02-05T10:30:00Z"
}
```

#### Response Schema

| Field | Type | Required | Unit | Description |
|-------|------|----------|------|-------------|
| temperature | number | Yes | °C | Current temperature (double precision) |
| humidity | number | Yes | % | Relative humidity (0-100) |
| co2Level | number | Yes | ppm | CO₂ concentration |
| timestamp | string | Yes | ISO 8601 | Reading timestamp (UTC) |

#### Error Responses

| Status | Description |
|--------|-------------|
| 401 Unauthorized | Missing or invalid authorization |
| 403 Forbidden | Consumer not authorized for this service |
| 500 Internal Server Error | Server error |

---

## 3. Data Types

### PlantConditionsDto

```csharp
public record PlantConditionsDto(
    double Temperature,     // °C
    double Humidity,        // %
    double Co2Level,        // ppm
    DateTime Timestamp);
```

### Value Ranges

| Field | Min | Max | Typical |
|-------|-----|-----|---------|
| temperature | -10.0 | 50.0 | 18.0 - 28.0 |
| humidity | 0.0 | 100.0 | 50.0 - 80.0 |
| co2Level | 300.0 | 5000.0 | 400.0 - 1200.0 |

---

## 4. Security

### 4.1 Declared Authentication (Development)

```http
GET /api/conditions HTTP/1.1
Host: localhost:8301
Authorization: Bearer SYSTEM//climatecontroller
```

### 4.2 Certificate Authentication (Production)

- Requires valid X.509 client certificate
- Certificate CN must match authorized consumer system name
- mTLS connection required

---

## 5. Arrowhead Service Registration

### Service Definition

```json
{
  "serviceDefinition": "getPlantConditions",
  "version": "1.0.0",
  "interfaces": ["HTTP-SECURE-JSON", "HTTP-INSECURE-JSON"],
  "metadata": {
    "unit-temperature": "celsius",
    "unit-humidity": "percent",
    "unit-co2": "ppm"
  }
}
```

### Orchestration Request

```json
{
  "requesterSystem": {
    "systemName": "climatecontroller",
    "address": "localhost",
    "port": 8401
  },
  "requestedService": {
    "serviceDefinitionRequirement": "getPlantConditions"
  }
}
```

---

## 6. Example Usage

### cURL (Development)

```bash
curl -X GET "http://localhost:8301/api/conditions" \
  -H "Authorization: Bearer SYSTEM//climatecontroller"
```

### PowerShell

```powershell
Invoke-RestMethod -Uri "http://localhost:8301/api/conditions" `
  -Headers @{ "Authorization" = "Bearer SYSTEM//climatecontroller" }
```

### C# HttpClient

```csharp
var client = new HttpClient();
client.DefaultRequestHeaders.Add("Authorization", "Bearer SYSTEM//climatecontroller");
var response = await client.GetFromJsonAsync<PlantConditionsDto>(
    "http://localhost:8301/api/conditions");
```

---

## 7. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
