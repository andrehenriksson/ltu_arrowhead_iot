# System Description (SysD)

## greenhouse-sensors

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. System Overview

| Property | Value |
|----------|-------|
| System Name | greenhouse-sensors |
| System Type | Provider |
| Port | 8301 |
| Technology | .NET 10 / ASP.NET Core |
| Location | Plant Chamber (Zone A) |

### 1.1 Purpose

The `greenhouse-sensors` system simulates and provides environmental sensor data from the plant chamber. It monitors temperature, humidity, and CO₂ levels, making this data available to authorized consumers via the Arrowhead Framework.

### 1.2 Responsibilities

- Monitor plant chamber environmental conditions
- Provide sensor readings via REST API
- Register services with Arrowhead Service Registry
- Support simulation mode for testing

---

## 2. Services Provided

| Service Definition | Version | Interface | Path |
|-------------------|---------|-----------|------|
| `getPlantConditions` | 1.0.0 | HTTP/REST | `/api/conditions` |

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
    "Port": 8301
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
    "SystemName": "greenhousesensors",
    "Port": 8301
  },
  "Certificate": {
    "KeyStorePath": "certificates/greenhousesensors.p12",
    "KeyStorePassword": "123456"
  }
}
```

---

## 5. API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/conditions` | Get current plant conditions |
| POST | `/api/conditions/simulate` | Set test conditions (simulation) |
| GET | `/health` | Health check endpoint |

---

## 6. Data Model

### PlantConditionsDto

```json
{
  "temperature": 24.5,
  "humidity": 65.0,
  "co2Level": 800.0,
  "timestamp": "2026-02-05T10:30:00Z"
}
```

| Field | Type | Unit | Description |
|-------|------|------|-------------|
| temperature | double | °C | Current temperature |
| humidity | double | % | Relative humidity |
| co2Level | double | ppm | CO₂ concentration |
| timestamp | DateTime | ISO 8601 | Reading timestamp |

---

## 7. Authorization

| Authorized Consumer | Service |
|--------------------|---------|
| climatecontroller | getPlantConditions |

---

## 8. Dependencies

- Arrowhead.Provider library
- Greenhouse.Common (shared DTOs)

---

## 9. Startup

```powershell
cd greenhouse-sensors
dotnet run
```

The system will:
1. Start HTTP server on port 8301
2. Register `getPlantConditions` service with Service Registry
3. Begin serving sensor data requests
