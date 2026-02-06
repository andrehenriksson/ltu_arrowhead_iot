# Interface Design Description (IDD)

## controlActuator

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Overview

| Property | Value |
|----------|-------|
| Service Definition | `controlActuator` |
| Version | 1.0.0 |
| Provider System | greenhouse-actuators |
| Interface Type | HTTP/REST |
| Encoding | JSON |
| Security | Token (Declared) / Certificate (Production) |

### 1.1 Purpose

Allows authorized consumers to control actuators (fans, humidifiers, heaters) by starting, stopping, or adjusting their power levels.

---

## 2. Interface Specification

### 2.1 Endpoint

| Property | Value |
|----------|-------|
| Method | POST |
| Path | `/api/actuator/control` |
| Base URL | `http://localhost:8502` (Development) |
| Base URL | `https://localhost:8502` (Production) |

### 2.2 Request

#### Headers

| Header | Required | Description |
|--------|----------|-------------|
| Authorization | Yes | `Bearer SYSTEM//{consumer-name}` |
| Content-Type | Yes | `application/json` |

#### Request Body

```json
{
  "actuatorType": "FAN",
  "command": "START",
  "level": 75,
  "durationSeconds": 600
}
```

#### Request Schema

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| actuatorType | string | Yes | FAN, HUMIDIFIER, or HEATER |
| command | string | Yes | START, STOP, or SET_LEVEL |
| level | integer | No | Power level (0-100) for START/SET_LEVEL |
| durationSeconds | integer | No | Auto-stop duration (seconds) |

### 2.3 Response

#### Success Response (200 OK)

```json
{
  "actuatorType": "FAN",
  "command": "START",
  "success": true,
  "message": "Fan started at 75% power"
}
```

#### Response Schema

| Field | Type | Description |
|-------|------|-------------|
| actuatorType | string | Actuator that was controlled |
| command | string | Command that was executed |
| success | boolean | Whether command succeeded |
| message | string | Human-readable result message |

#### Error Responses

| Status | Description |
|--------|-------------|
| 400 Bad Request | Invalid actuator type or command |
| 401 Unauthorized | Missing or invalid authorization |
| 403 Forbidden | Consumer not authorized |

---

## 3. Data Types

### ActuatorCommandDto

```csharp
public record ActuatorCommandDto(
    string ActuatorType,
    string Command,
    int? Level = null,
    int? DurationSeconds = null);
```

### ActuatorCommandResponseDto

```csharp
public record ActuatorCommandResponseDto(
    string ActuatorType,
    string Command,
    bool Success,
    string Message);
```

---

## 4. Commands

| Command | Description | Parameters |
|---------|-------------|------------|
| START | Turn actuator on | level (optional, default 100) |
| STOP | Turn actuator off | None |
| SET_LEVEL | Adjust power level | level (required, 0-100) |

### Command Behavior

**START:**
- Turns on the actuator
- If level specified, sets to that power level
- If level not specified, defaults to 100%
- If durationSeconds specified, auto-stops after duration

**STOP:**
- Turns off the actuator
- Sets level to 0%

**SET_LEVEL:**
- Changes power level without changing on/off state
- If level is 0, effectively stops the actuator
- If actuator is off and level > 0, turns it on

---

## 5. Security

### Authorized Consumers

| Consumer | Access Level |
|----------|--------------|
| climatecontroller | Full control |

---

## 6. Example Usage

### Start Fan at 75% (cURL)

```bash
curl -X POST "http://localhost:8502/api/actuator/control" \
  -H "Authorization: Bearer SYSTEM//climatecontroller" \
  -H "Content-Type: application/json" \
  -d '{"actuatorType": "FAN", "command": "START", "level": 75}'
```

### Stop Humidifier (PowerShell)

```powershell
Invoke-RestMethod -Uri "http://localhost:8502/api/actuator/control" `
  -Method POST `
  -Headers @{ 
    "Authorization" = "Bearer SYSTEM//climatecontroller"
    "Content-Type" = "application/json"
  } `
  -Body '{"actuatorType": "HUMIDIFIER", "command": "STOP"}'
```

### Set Heater Level (C#)

```csharp
var command = new ActuatorCommandDto("HEATER", "SET_LEVEL", Level: 50);
var response = await client.PostAsJsonAsync(
    "http://localhost:8502/api/actuator/control", 
    command);
```

---

## 7. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
