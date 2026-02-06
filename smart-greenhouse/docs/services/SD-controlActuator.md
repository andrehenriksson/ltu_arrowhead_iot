# Service Description (SD)

## controlActuator

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Identification

| Property | Value |
|----------|-------|
| Service Definition | `controlActuator` |
| Version | 1.0.0 |
| Provider | greenhouse-actuators |
| Category | Control / Actuation |

---

## 2. Functional Description

### 2.1 Overview

The `controlActuator` service allows authorized systems to control actuators (fans, humidifiers, heaters) in the greenhouse by starting, stopping, or adjusting their power levels.

### 2.2 Use Cases

1. **Climate Control**: Climate controller adjusts actuators based on conditions
2. **Manual Override**: Operators can directly control actuators
3. **Emergency Response**: Quickly activate cooling/heating in extreme conditions
4. **Energy Management**: Reduce power levels to save energy

### 2.3 Behavior

- START activates an actuator at specified or default power level
- STOP deactivates an actuator immediately
- SET_LEVEL adjusts power without changing on/off state
- Optional timed operations with auto-stop

---

## 3. Input/Output Specification

### 3.1 Input Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| actuatorType | string | Yes | FAN, HUMIDIFIER, or HEATER |
| command | string | Yes | START, STOP, or SET_LEVEL |
| level | int | No | Power level (0-100%) |
| durationSeconds | int | No | Auto-stop timer |

### 3.2 Output Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| actuatorType | string | Controlled actuator |
| command | string | Executed command |
| success | boolean | Execution result |
| message | string | Result description |

### 3.3 Example Request/Response

**Start Fan:**
```json
// Request
{
  "actuatorType": "FAN",
  "command": "START",
  "level": 75
}

// Response
{
  "actuatorType": "FAN",
  "command": "START",
  "success": true,
  "message": "Fan started at 75% power"
}
```

**Stop Heater:**
```json
// Request
{
  "actuatorType": "HEATER",
  "command": "STOP"
}

// Response
{
  "actuatorType": "HEATER",
  "command": "STOP",
  "success": true,
  "message": "Heater stopped"
}
```

**Adjust Humidifier:**
```json
// Request
{
  "actuatorType": "HUMIDIFIER",
  "command": "SET_LEVEL",
  "level": 50
}

// Response
{
  "actuatorType": "HUMIDIFIER",
  "command": "SET_LEVEL",
  "success": true,
  "message": "Humidifier level set to 50%"
}
```

---

## 4. Command Details

### 4.1 START Command

| Aspect | Description |
|--------|-------------|
| Action | Activates the actuator |
| Default Level | 100% if not specified |
| Duration | Optional (runs until stopped) |

### 4.2 STOP Command

| Aspect | Description |
|--------|-------------|
| Action | Deactivates the actuator |
| Effect | Sets level to 0% |

### 4.3 SET_LEVEL Command

| Aspect | Description |
|--------|-------------|
| Action | Adjusts power level |
| Range | 0-100% |
| Side Effect | Level 0 = STOP, Level > 0 on OFF actuator = START |

---

## 5. Climate Control Integration

### 5.1 Automated Decision Flow

```
┌─────────────────────────────────────────────────────────────┐
│                    Climate Controller                        │
└─────────────────────────────────────────────────────────────┘
                            │
                            │ Analyze conditions
                            ▼
              ┌─────────────────────────────┐
              │    Decision: VENTILATE      │
              │    Trigger: High humidity   │
              │    Confidence: 92%          │
              └─────────────────────────────┘
                            │
                            │ Generate action
                            ▼
              ┌─────────────────────────────┐
              │ POST /api/actuator/control  │
              │ {"actuatorType": "FAN",     │
              │  "command": "START",        │
              │  "level": 75}               │
              └─────────────────────────────┘
                            │
                            ▼
              ┌─────────────────────────────┐
              │    Greenhouse Actuators     │
              │    Fan activated at 75%     │
              └─────────────────────────────┘
```

### 5.2 Condition-to-Actuator Mapping

| Condition | Actuator | Command | Level |
|-----------|----------|---------|-------|
| Temp > 28°C | FAN | START | 100% |
| Temp < 18°C | HEATER | START | 75% |
| Humidity < 50% | HUMIDIFIER | START | 50% |
| Humidity > 80% | FAN | START | 50% |
| CO₂ > 1200 ppm | FAN | START | 75% |
| All optimal | ALL | STOP | 0% |

---

## 6. Safety Considerations

### 6.1 Conflict Resolution

Multiple actuators can run simultaneously, but some combinations should be avoided:

| Active | Avoid | Reason |
|--------|-------|--------|
| HEATER | FAN at 100% | Wastes heating energy |
| HUMIDIFIER | FAN at high | Reduces humidification efficiency |

### 6.2 Timed Operations

When `durationSeconds` is specified:
- Actuator auto-stops after the timer expires
- Prevents forgotten actuators from running indefinitely
- Useful for automated cycles

---

## 7. Error Handling

| Error | Cause | Response |
|-------|-------|----------|
| Invalid Type | Unknown actuator | 400 Bad Request |
| Invalid Command | Not START/STOP/SET_LEVEL | 400 Bad Request |
| Invalid Level | < 0 or > 100 | 400 Bad Request |
| Unauthorized | Wrong consumer | 403 Forbidden |

---

## 8. Quality of Service

| Metric | Value |
|--------|-------|
| Availability | 99.5% |
| Response Time | < 100ms |
| Command Reliability | 99.9% |

---

## 9. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
