# System Description (SysD)

## greenhouse-actuators

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. System Overview

| Property | Value |
|----------|-------|
| System Name | greenhouse-actuators |
| System Type | Provider |
| Port | 8502 |
| Technology | .NET 10 / ASP.NET Core |
| Location | Plant Chamber (Zone A) |

### 1.1 Purpose

The `greenhouse-actuators` system controls physical actuators in the plant chamber including fans, humidifiers, and heaters. It receives commands from the climate controller and maintains actuator state.

### 1.2 Responsibilities

- Control fans (ventilation)
- Control humidifiers (humidity management)
- Control heaters (temperature management)
- Report actuator status via REST API
- Register services with Arrowhead Service Registry

---

## 2. Services Provided

| Service Definition | Version | Interface | Path |
|-------------------|---------|-----------|------|
| `getActuatorStatus` | 1.0.0 | HTTP/REST | `/api/actuator` (GET) |
| `controlActuator` | 1.0.0 | HTTP/REST | `/api/actuator/control` (POST) |

---

## 3. Services Consumed

This system does not consume any services.

---

## 4. Configuration

### 4.1 Development Mode (appsettings.Development.json)

```json
{
  "Arrowhead": {
    "SslEnabled": false,
    "AuthenticationPolicy": "Declared"
  },
  "System": {
    "Addresses": ["localhost"],
    "Port": 8502
  }
}
```

### 4.2 Production Mode (appsettings.json)

```json
{
  "Arrowhead": {
    "SslEnabled": true,
    "AuthenticationPolicy": "Certificate"
  },
  "System": {
    "SystemName": "greenhouseactuators",
    "Port": 8502
  },
  "Certificate": {
    "KeyStorePath": "certificates/greenhouseactuators.p12",
    "KeyStorePassword": "123456"
  }
}
```

---

## 5. API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/actuator` | Get all actuator statuses |
| GET | `/api/actuator/{type}` | Get specific actuator (FAN, HUMIDIFIER, HEATER) |
| POST | `/api/actuator/control` | Control an actuator |
| GET | `/health` | Health check endpoint |

---

## 6. Data Models

### ActuatorStatusDto

```json
{
  "actuatorType": "FAN",
  "actuatorId": "fan-001",
  "isActive": true,
  "level": 75,
  "lastUpdated": "2026-02-05T10:30:00Z"
}
```

| Field | Type | Unit | Description |
|-------|------|------|-------------|
| actuatorType | string | - | FAN, HUMIDIFIER, or HEATER |
| actuatorId | string | - | Unique identifier |
| isActive | bool | - | Currently running |
| level | int | % | Power level (0-100) |
| lastUpdated | DateTime | ISO 8601 | Last state change |

### ActuatorCommandDto

```json
{
  "actuatorType": "FAN",
  "command": "START",
  "level": 75,
  "durationSeconds": 600
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| actuatorType | string | Yes | FAN, HUMIDIFIER, or HEATER |
| command | string | Yes | START, STOP, or SET_LEVEL |
| level | int? | No | Power level for SET_LEVEL (0-100) |
| durationSeconds | int? | No | Optional timed operation |

### ActuatorCommandResponseDto

```json
{
  "actuatorType": "FAN",
  "command": "START",
  "success": true,
  "message": "Fan started at 75% power"
}
```

---

## 7. Actuator Types

| Type | Constant | Purpose |
|------|----------|---------|
| FAN | `FAN` | Ventilation, cooling, CO₂ exchange |
| HUMIDIFIER | `HUMIDIFIER` | Increase humidity |
| HEATER | `HEATER` | Increase temperature |

---

## 8. Command Types

| Command | Description |
|---------|-------------|
| START | Turn actuator on (optionally at specified level) |
| STOP | Turn actuator off |
| SET_LEVEL | Adjust power level without changing on/off state |

---

## 9. Authorization

| Authorized Consumer | Service |
|--------------------|---------|
| climatecontroller | getActuatorStatus |
| climatecontroller | controlActuator |

---

## 10. State Management

The actuator controller maintains state for each actuator:

- **Power State**: ON/OFF
- **Level**: 0-100% power
- **Timer**: Optional countdown for timed operations
- **Last Updated**: Timestamp of last state change

All actuators initialize in OFF state with 0% power level.

---

## 11. Dependencies

- Arrowhead.Provider library
- Greenhouse.Common (shared DTOs)

---

## 12. Startup

```powershell
cd greenhouse-actuators
dotnet run
```

The system will:
1. Start HTTP server on port 8502
2. Register `getActuatorStatus` and `controlActuator` services
3. Initialize all actuators in OFF state
4. Begin serving requests
