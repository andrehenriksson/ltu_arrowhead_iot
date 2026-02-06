# Interface Design Description (IDD)

## controlIrrigation

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Overview

| Property | Value |
|----------|-------|
| Service Definition | `controlIrrigation` |
| Version | 1.0.0 |
| Provider System | irrigation-controller |
| Interface Type | HTTP/REST |
| Encoding | JSON |
| Security | Token (Declared) / Certificate (Production) |

### 1.1 Purpose

Allows authorized consumers to control the irrigation system by starting or stopping the water pump with optional duration and flow rate settings.

---

## 2. Interface Specification

### 2.1 Endpoint

| Property | Value |
|----------|-------|
| Method | POST |
| Path | `/api/irrigation/control` |
| Base URL | `http://localhost:8501` (Development) |
| Base URL | `https://localhost:8501` (Production) |

### 2.2 Request

#### Headers

| Header | Required | Description |
|--------|----------|-------------|
| Authorization | Yes | `Bearer SYSTEM//{consumer-name}` |
| Content-Type | Yes | `application/json` |

#### Request Body

```json
{
  "command": "START",
  "durationSeconds": 300,
  "flowRate": 2.5
}
```

#### Request Schema

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| command | string | Yes | "START" or "STOP" |
| durationSeconds | integer | No | Duration for START (seconds) |
| flowRate | number | No | Flow rate override (L/min) |

### 2.3 Response

#### Success Response (200 OK)

```json
{
  "command": "START",
  "success": true,
  "message": "Irrigation started for 300 seconds",
  "currentStatus": {
    "isActive": true,
    "waterLevel": 78.0,
    "flowRate": 2.5,
    "remainingSeconds": 300,
    "timestamp": "2026-02-05T10:30:00Z"
  }
}
```

#### Response Schema

| Field | Type | Description |
|-------|------|-------------|
| command | string | Command that was executed |
| success | boolean | Whether command succeeded |
| message | string | Human-readable result message |
| currentStatus | object | Current irrigation status (optional) |

#### Error Responses

| Status | Description |
|--------|-------------|
| 400 Bad Request | Invalid command or parameters |
| 401 Unauthorized | Missing or invalid authorization |
| 403 Forbidden | Consumer not authorized |
| 409 Conflict | Cannot start (e.g., water level too low) |

---

## 3. Data Types

### IrrigationCommandDto

```csharp
public record IrrigationCommandDto(
    string Command,
    int? DurationSeconds = null,
    double? FlowRate = null);
```

### IrrigationCommandResponseDto

```csharp
public record IrrigationCommandResponseDto(
    string Command,
    bool Success,
    string Message,
    IrrigationStatusDto? CurrentStatus = null);
```

---

## 4. Commands

| Command | Description | Parameters |
|---------|-------------|------------|
| START | Start irrigation | durationSeconds (optional), flowRate (optional) |
| STOP | Stop irrigation | None |

### Command Behavior

**START:**
- If no duration specified, runs until stopped or water depleted
- If flowRate not specified, uses default (2.5 L/min)
- Fails if water level is critically low (< 10%)

**STOP:**
- Immediately stops the pump
- Preserves remaining water in reservoir

---

## 5. Security

### Authorized Consumers

| Consumer | Access Level |
|----------|--------------|
| climatecontroller | Full control |

---

## 6. Example Usage

### Start Irrigation (cURL)

```bash
curl -X POST "http://localhost:8501/api/irrigation/control" \
  -H "Authorization: Bearer SYSTEM//climatecontroller" \
  -H "Content-Type: application/json" \
  -d '{"command": "START", "durationSeconds": 300}'
```

### Stop Irrigation (PowerShell)

```powershell
Invoke-RestMethod -Uri "http://localhost:8501/api/irrigation/control" `
  -Method POST `
  -Headers @{ 
    "Authorization" = "Bearer SYSTEM//climatecontroller"
    "Content-Type" = "application/json"
  } `
  -Body '{"command": "STOP"}'
```

---

## 7. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
