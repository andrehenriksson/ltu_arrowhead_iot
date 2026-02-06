# Interface Design Description (IDD)

## getIrrigationStatus

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Overview

| Property | Value |
|----------|-------|
| Service Definition | `getIrrigationStatus` |
| Version | 1.0.0 |
| Provider System | irrigation-controller |
| Interface Type | HTTP/REST |
| Encoding | JSON |
| Security | Token (Declared) / Certificate (Production) |

### 1.1 Purpose

Provides current status of the irrigation system including pump state, water reservoir level, flow rate, and timing information.

---

## 2. Interface Specification

### 2.1 Endpoint

| Property | Value |
|----------|-------|
| Method | GET |
| Path | `/api/irrigation` |
| Base URL | `http://localhost:8501` (Development) |
| Base URL | `https://localhost:8501` (Production) |

### 2.2 Request

#### Headers

| Header | Required | Description |
|--------|----------|-------------|
| Authorization | Yes (Declared mode) | `Bearer SYSTEM//{consumer-name}` |

#### Request Body

None

### 2.3 Response

#### Success Response (200 OK)

```json
{
  "isActive": true,
  "waterLevel": 78.0,
  "flowRate": 2.5,
  "lastIrrigationTime": "2026-02-05T09:00:00Z",
  "remainingSeconds": 180,
  "timestamp": "2026-02-05T10:30:00Z"
}
```

#### Response Schema

| Field | Type | Required | Unit | Description |
|-------|------|----------|------|-------------|
| isActive | boolean | Yes | - | Pump currently running |
| waterLevel | number | Yes | % | Reservoir level (0-100) |
| flowRate | number | Yes | L/min | Current water flow rate |
| lastIrrigationTime | string | No | ISO 8601 | Last irrigation start time |
| remainingSeconds | integer | No | seconds | Time remaining in current cycle |
| timestamp | string | Yes | ISO 8601 | Status timestamp |

#### Error Responses

| Status | Description |
|--------|-------------|
| 401 Unauthorized | Missing or invalid authorization |
| 403 Forbidden | Consumer not authorized |
| 500 Internal Server Error | Server error |

---

## 3. Data Types

### IrrigationStatusDto

```csharp
public record IrrigationStatusDto(
    bool IsActive,
    double WaterLevel,
    double FlowRate,
    DateTime? LastIrrigationTime,
    int? RemainingSeconds,
    DateTime Timestamp);
```

---

## 4. Security

### Authorized Consumers

| Consumer | Access Level |
|----------|--------------|
| climatecontroller | Full access |

### 4.1 Declared Authentication

```http
GET /api/irrigation HTTP/1.1
Host: localhost:8501
Authorization: Bearer SYSTEM//climatecontroller
```

---

## 5. Arrowhead Service Registration

```json
{
  "serviceDefinition": "getIrrigationStatus",
  "version": "1.0.0",
  "interfaces": ["HTTP-SECURE-JSON", "HTTP-INSECURE-JSON"],
  "metadata": {
    "unit-waterLevel": "percent",
    "unit-flowRate": "L/min"
  }
}
```

---

## 6. Example Usage

### cURL

```bash
curl -X GET "http://localhost:8501/api/irrigation" \
  -H "Authorization: Bearer SYSTEM//climatecontroller"
```

### PowerShell

```powershell
Invoke-RestMethod -Uri "http://localhost:8501/api/irrigation" `
  -Headers @{ "Authorization" = "Bearer SYSTEM//climatecontroller" }
```

---

## 7. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
