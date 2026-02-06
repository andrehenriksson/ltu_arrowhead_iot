# Service Description (SD)

## getActuatorStatus

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Identification

| Property | Value |
|----------|-------|
| Service Definition | `getActuatorStatus` |
| Version | 1.0.0 |
| Provider | greenhouse-actuators |
| Category | Status / Monitoring |

---

## 2. Functional Description

### 2.1 Overview

The `getActuatorStatus` service provides the current state of all actuators (fans, humidifiers, heaters) or a specific actuator in the greenhouse plant chamber.

### 2.2 Use Cases

1. **Monitoring**: Track which actuators are running
2. **Decision Making**: Check current state before issuing commands
3. **Dashboard Display**: Show actuator states to operators
4. **Energy Tracking**: Monitor active actuators for energy analysis

### 2.3 Behavior

- Returns status for all actuators (GET /api/actuator)
- Returns status for specific actuator (GET /api/actuator/{type})
- Includes power level and last update timestamp

---

## 3. Input/Output Specification

### 3.1 Input Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| type | string | No (path param) | FAN, HUMIDIFIER, or HEATER |

### 3.2 Output Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| actuatorType | string | Type of actuator |
| actuatorId | string | Unique identifier |
| isActive | boolean | Currently running |
| level | int | Power level (0-100%) |
| lastUpdated | DateTime | Last state change |

### 3.3 Example Response

**All Actuators:**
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

---

## 4. Actuator Specifications

### 4.1 FAN

| Property | Value |
|----------|-------|
| Purpose | Ventilation, cooling, CO₂ exchange |
| Power Levels | 0-100% (variable speed) |
| Effect | Reduces temperature, reduces humidity, reduces CO₂ |

### 4.2 HUMIDIFIER

| Property | Value |
|----------|-------|
| Purpose | Increase humidity |
| Power Levels | 0-100% (mist intensity) |
| Effect | Increases humidity |

### 4.3 HEATER

| Property | Value |
|----------|-------|
| Purpose | Increase temperature |
| Power Levels | 0-100% (heating intensity) |
| Effect | Increases temperature |

---

## 5. State Model

### 5.1 Actuator States

```
                    ┌─────────┐
                    │   OFF   │
                    │ level=0 │
                    └────┬────┘
                         │
            START        │         STOP
         ┌───────────────┴───────────────┐
         ▼                               │
    ┌─────────┐                          │
    │   ON    │◄─────────────────────────┘
    │ level>0 │
    └────┬────┘
         │
    SET_LEVEL
         │
         ▼
    ┌─────────┐
    │   ON    │
    │level=N% │
    └─────────┘
```

### 5.2 Initialization

All actuators start in OFF state (isActive=false, level=0).

---

## 6. Integration with Climate Controller

### Decision Logic

| Condition | Actuator | Action |
|-----------|----------|--------|
| Temp > 28°C | FAN | START at 100% |
| Temp < 18°C | HEATER | START at 75% |
| Humidity < 50% | HUMIDIFIER | START at 50% |
| Humidity > 80% | FAN | START at 50% |
| CO₂ > 1200 ppm | FAN | START at 75% |

---

## 7. Quality of Service

| Metric | Value |
|--------|-------|
| Availability | 99.5% |
| Response Time | < 50ms |
| Data Freshness | Real-time |

---

## 8. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
