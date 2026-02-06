# System Description (SysD)

## climate-controller

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. System Overview

| Property | Value |
|----------|-------|
| System Name | climate-controller |
| System Type | Consumer + Provider |
| Port | 8401 |
| Technology | .NET 10 / ASP.NET Core |
| Location | Central Control |

### 1.1 Purpose

The `climate-controller` is the central orchestration system of the Smart Greenhouse. It consumes data from sensors and weather station, makes intelligent decisions based on environmental thresholds, and controls actuators and irrigation systems to maintain optimal growing conditions.

### 1.2 Responsibilities

- Consume sensor data from greenhouse-sensors
- Consume weather data from weather-station
- Analyze environmental conditions against thresholds
- Generate climate control decisions
- Command irrigation-controller and greenhouse-actuators
- Provide energy-saving recommendations
- Orchestrate all climate-related operations

---

## 2. Services Provided

| Service Definition | Version | Interface | Path |
|-------------------|---------|-----------|------|
| `getEnergySavingRecommendation` | 1.0.0 | HTTP/REST | `/api/energy` |

---

## 3. Services Consumed

| Service Definition | Provider | Purpose |
|-------------------|----------|---------|
| `getPlantConditions` | greenhouse-sensors | Read plant chamber conditions |
| `getWeatherData` | weather-station | Read external weather |
| `getIrrigationStatus` | irrigation-controller | Check irrigation state |
| `controlIrrigation` | irrigation-controller | Control water pump |
| `getActuatorStatus` | greenhouse-actuators | Check actuator states |
| `controlActuator` | greenhouse-actuators | Control fans/humidifiers |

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
    "Port": 8401
  }
}
```

### 4.2 Production Mode (appsettings.json)

```json
{
  "Arrowhead": {
    "SslEnabled": true,
    "OrchestrationType": "Dynamic",
    "AuthenticationPolicy": "Certificate"
  },
  "System": {
    "SystemName": "climatecontroller",
    "Port": 8401
  },
  "Certificate": {
    "KeyStorePath": "certificates/climatecontroller.p12",
    "KeyStorePassword": "123456"
  }
}
```

---

## 5. API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/energy` | Get energy saving recommendations |
| GET | `/api/status` | Get current orchestration status |
| POST | `/api/trigger` | Manually trigger orchestration cycle |
| GET | `/health` | Health check endpoint |

---

## 6. Data Models

### ClimateStatusDto (GET /api/status)

```json
{
  "plantConditions": {
    "temperature": 24.5,
    "humidity": 65.0,
    "co2Level": 800.0,
    "timestamp": "2026-02-05T10:30:00Z"
  },
  "weatherData": {
    "temperature": 18.2,
    "humidity": 72.0,
    "windSpeed": 5.2,
    "precipitation": 0.0,
    "condition": "sunny",
    "timestamp": "2026-02-05T10:30:00Z"
  },
  "latestDecision": {
    "decisionType": "VENTILATE",
    "trigger": "High humidity detected (78%)",
    "confidence": 0.92,
    "actions": [...],
    "timestamp": "2026-02-05T10:30:00Z"
  },
  "recommendation": {...},
  "timestamp": "2026-02-05T10:30:00Z"
}
```

### ClimateDecisionDto

```json
{
  "decisionType": "IRRIGATE",
  "trigger": "Low soil moisture",
  "confidence": 0.88,
  "actions": [
    {
      "targetSystem": "irrigation-controller",
      "serviceToCall": "controlIrrigation",
      "command": {"command": "START", "durationSeconds": 300}
    }
  ],
  "timestamp": "2026-02-05T10:30:00Z"
}
```

| Decision Type | Trigger Condition |
|---------------|-------------------|
| IRRIGATE | Humidity < 50% |
| VENTILATE | Humidity > 80% or CO₂ > 1200 ppm |
| HEAT | Temperature < 18°C |
| COOL | Temperature > 28°C |
| HUMIDIFY | Humidity < 50% (alternative to irrigation) |
| IDLE | All conditions within optimal range |

---

## 7. Decision Logic

### 7.1 Thresholds

| Parameter | Min | Max | Unit |
|-----------|-----|-----|------|
| Temperature | 18.0 | 28.0 | °C |
| Humidity | 50.0 | 80.0 | % |
| CO₂ Level | 400 | 1200 | ppm |

### 7.2 Orchestration Cycle

1. Query `getPlantConditions` from greenhouse-sensors
2. Query `getWeatherData` from weather-station
3. Analyze data against thresholds
4. Generate decision with confidence score
5. Execute actions via `controlIrrigation` or `controlActuator`
6. Update energy recommendation
7. Wait for next cycle (configurable interval)

---

## 8. Authorization

### Services Provided (Open Access)

| Service | Authorized Consumers |
|---------|---------------------|
| getEnergySavingRecommendation | All systems |

### Services Consumed (Authorized)

This system is authorized to consume services from:
- greenhouse-sensors
- weather-station
- irrigation-controller
- greenhouse-actuators

---

## 9. Dependencies

- Arrowhead.Provider library
- Arrowhead.Consumer library
- Greenhouse.Common (shared DTOs)

---

## 10. Startup

```powershell
cd climate-controller
dotnet run
```

The system will:
1. Start HTTP server on port 8401
2. Register `getEnergySavingRecommendation` service
3. Request orchestration rules for consumed services
4. Begin periodic orchestration cycles
