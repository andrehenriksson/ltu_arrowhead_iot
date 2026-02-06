# Interface Design Description (IDD)

## getActuatorStatus

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Overview

| Property | Value |
|----------|-------|
| Service Definition | `getActuatorStatus` |
| Version | 1.0.0 |
| Provider System | greenhouse-actuators |
| Interface Type | HTTP/REST |
| Encoding | JSON |
| Security | Token (Declared) / Certificate (Production) |

### 1.1 Purpose

Provides current status of all actuators (fans, humidifiers, heaters) or a specific actuator in the plant chamber.

---

## 2. Interface Specification

### 2.1 Endpoints

#### Get All Actuators

| Property | Value |
|----------|-------|
| Method | GET |
| Path | `/api/actuator` |
| Base URL | `http://localhost:8502` (Development) |

#### Get Specific Actuator

| Property | Value |
|----------|-------|
| Method | GET |
| Path | `/api/actuator/{type}` |
| Path Parameters | type: FAN, HUMIDIFIER, or HEATER |

### 2.2 Request

#### Headers

| Header | Required | Description |
|--------|----------|-------------|
| Authorization | Yes (Declared mode) | `Bearer SYSTEM//{consumer-name}` |

### 2.3 Response

#### All Actuators Response (200 OK)

```json
[
  {
    "actuatorType": "FAN",
    "actuatorId": "fan-001",
    "isActive": true,
    "level": 75,
    "lastUpdated": "2026-02-05T10:30:00Z"
  },
  {
    "actuatorType": "HUMIDIFIER",
    "actuatorId": "humidifier-001",
    "isActive": false,
    "level": 0,
    "lastUpdated": "2026-02-05T10:00:00Z"
  },
  {
    "actuatorType": "HEATER",
    "actuatorId": "heater-001",
    "isActive": false,
    "level": 0,
    "lastUpdated": "2026-02-05T09:00:00Z"
  }
]
```

#### Single Actuator Response (200 OK)

```json
{
  "actuatorType": "FAN",
  "actuatorId": "fan-001",
  "isActive": true,
  "level": 75,
  "lastUpdated": "2026-02-05T10:30:00Z"
}
```

#### Response Schema

| Field | Type | Unit | Description |
|-------|------|------|-------------|
| actuatorType | string | - | FAN, HUMIDIFIER, or HEATER |
| actuatorId | string | - | Unique identifier |
| isActive | boolean | - | Currently running |
| level | integer | % | Power level (0-100) |
| lastUpdated | string | ISO 8601 | Last state change timestamp |

#### Error Responses

| Status | Description |
|--------|-------------|
| 401 Unauthorized | Missing or invalid authorization |
| 403 Forbidden | Consumer not authorized |
| 404 Not Found | Actuator type not found |

---

## 3. Data Types

### ActuatorStatusDto

```csharp
public record ActuatorStatusDto(
    string ActuatorType,
    string ActuatorId,
    bool IsActive,
    int Level,
    DateTime LastUpdated);
```

### Actuator Types

| Type | ID Format | Description |
|------|-----------|-------------|
| FAN | fan-001 | Ventilation fan |
| HUMIDIFIER | humidifier-001 | Humidity control |
| HEATER | heater-001 | Temperature control |

---

## 4. Security

### Authorized Consumers

| Consumer | Access Level |
|----------|--------------|
| climatecontroller | Full access |

---

## 5. Arrowhead Service Registration

```json
{
  "serviceDefinition": "getActuatorStatus",
  "version": "1.0.0",
  "interfaces": ["HTTP-SECURE-JSON", "HTTP-INSECURE-JSON"],
  "metadata": {
    "actuator-types": "FAN,HUMIDIFIER,HEATER"
  }
}
```

---

## 6. Example Usage

### Get All Actuators (cURL)

```bash
curl -X GET "http://localhost:8502/api/actuator" \
  -H "Authorization: Bearer SYSTEM//climatecontroller"
```

### Get Specific Actuator (PowerShell)

```powershell
Invoke-RestMethod -Uri "http://localhost:8502/api/actuator/FAN" `
  -Headers @{ "Authorization" = "Bearer SYSTEM//climatecontroller" }
```

---

## 7. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
