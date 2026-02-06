# System Description (SysD)

## irrigation-controller

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. System Overview

| Property | Value |
|----------|-------|
| System Name | irrigation-controller |
| System Type | Provider |
| Port | 8501 |
| Technology | .NET 10 / ASP.NET Core |
| Location | Climate Control Room (Zone B) |

### 1.1 Purpose

The `irrigation-controller` system manages the greenhouse irrigation/watering system. It controls the water pump, monitors water reservoir levels, and tracks irrigation schedules and status.

### 1.2 Responsibilities

- Control water pump (start/stop)
- Monitor water reservoir level
- Track flow rate and irrigation duration
- Provide irrigation status via REST API
- Register services with Arrowhead Service Registry

---

## 2. Services Provided

| Service Definition | Version | Interface | Path |
|-------------------|---------|-----------|------|
| `getIrrigationStatus` | 1.0.0 | HTTP/REST | `/api/irrigation` (GET) |
| `controlIrrigation` | 1.0.0 | HTTP/REST | `/api/irrigation/control` (POST) |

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
    "Port": 8501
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
    "SystemName": "irrigationcontroller",
    "Port": 8501
  },
  "Certificate": {
    "KeyStorePath": "certificates/irrigationcontroller.p12",
    "KeyStorePassword": "123456"
  }
}
```

---

## 5. API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/irrigation` | Get irrigation status |
| POST | `/api/irrigation/control` | Control irrigation (START/STOP) |
| POST | `/api/irrigation/refill` | Refill water reservoir (testing) |
| GET | `/health` | Health check endpoint |

---

## 6. Data Models

### IrrigationStatusDto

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

| Field | Type | Unit | Description |
|-------|------|------|-------------|
| isActive | bool | - | Pump currently running |
| waterLevel | double | % | Reservoir level (0-100) |
| flowRate | double | L/min | Current flow rate |
| lastIrrigationTime | DateTime? | ISO 8601 | Last irrigation timestamp |
| remainingSeconds | int? | seconds | Time remaining in current cycle |
| timestamp | DateTime | ISO 8601 | Status timestamp |

### IrrigationCommandDto

```json
{
  "command": "START",
  "durationSeconds": 300,
  "flowRate": 2.5
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| command | string | Yes | "START" or "STOP" |
| durationSeconds | int? | No | Duration for START command |
| flowRate | double? | No | Optional flow rate override |

### IrrigationCommandResponseDto

```json
{
  "command": "START",
  "success": true,
  "message": "Irrigation started for 300 seconds",
  "currentStatus": {...}
}
```

---

## 7. Authorization

| Authorized Consumer | Service |
|--------------------|---------|
| climatecontroller | getIrrigationStatus |
| climatecontroller | controlIrrigation |

---

## 8. State Management

The irrigation controller maintains internal state:

- **Pump State**: ON/OFF
- **Water Level**: Simulated reservoir level (decreases during irrigation)
- **Timer**: Countdown for timed irrigation cycles
- **History**: Last irrigation timestamp and duration

---

## 9. Dependencies

- Arrowhead.Provider library
- Greenhouse.Common (shared DTOs)

---

## 10. Startup

```powershell
cd irrigation-controller
dotnet run
```

The system will:
1. Start HTTP server on port 8501
2. Register `getIrrigationStatus` and `controlIrrigation` services
3. Initialize with pump OFF and full water reservoir
4. Begin serving requests
