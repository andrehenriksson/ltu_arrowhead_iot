# Service Description (SD)

## controlIrrigation

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Identification

| Property | Value |
|----------|-------|
| Service Definition | `controlIrrigation` |
| Version | 1.0.0 |
| Provider | irrigation-controller |
| Category | Control / Actuation |

---

## 2. Functional Description

### 2.1 Overview

The `controlIrrigation` service allows authorized systems to control the water pump by starting or stopping irrigation cycles. It supports timed operations and flow rate adjustment.

### 2.2 Use Cases

1. **Automated Control**: Climate controller starts irrigation when humidity is low
2. **Manual Override**: Operators can start/stop irrigation via dashboard
3. **Scheduled Watering**: Timed irrigation cycles with auto-stop
4. **Emergency Stop**: Immediately halt irrigation

### 2.3 Behavior

- START command activates the water pump
- Optional duration for auto-stop functionality
- STOP command immediately halts the pump
- Water level is checked before starting

---

## 3. Input/Output Specification

### 3.1 Input Parameters

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| command | string | Yes | START or STOP |
| durationSeconds | int | No | Auto-stop timer |
| flowRate | double | No | Flow rate override |

### 3.2 Output Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| command | string | Executed command |
| success | boolean | Execution result |
| message | string | Result description |
| currentStatus | object | Updated status |

### 3.3 Example Request/Response

**Start Irrigation:**
```json
// Request
{
  "command": "START",
  "durationSeconds": 300
}

// Response
{
  "command": "START",
  "success": true,
  "message": "Irrigation started for 300 seconds",
  "currentStatus": {
    "isActive": true,
    "waterLevel": 78.0,
    "flowRate": 2.5,
    "remainingSeconds": 300
  }
}
```

**Stop Irrigation:**
```json
// Request
{
  "command": "STOP"
}

// Response
{
  "command": "STOP",
  "success": true,
  "message": "Irrigation stopped"
}
```

---

## 4. Command Details

### 4.1 START Command

| Aspect | Description |
|--------|-------------|
| Action | Activates water pump |
| Duration | Optional (runs indefinitely if not specified) |
| Flow Rate | Default 2.5 L/min (adjustable) |
| Precondition | Water level > 10% |

### 4.2 STOP Command

| Aspect | Description |
|--------|-------------|
| Action | Deactivates water pump immediately |
| Parameters | None required |
| Effect | Stops any running irrigation cycle |

---

## 5. Safety Features

### 5.1 Preconditions

| Check | Condition | Action if Failed |
|-------|-----------|------------------|
| Water Level | > 10% | Reject START, return error |
| Pump State | Valid | Return current state |

### 5.2 Auto-Stop

When `durationSeconds` is specified:
1. Timer starts when pump activates
2. Countdown tracked in `remainingSeconds`
3. Pump automatically stops when timer reaches 0
4. Prevents water waste from forgotten irrigation

---

## 6. Integration Example

### Climate Controller Workflow

```csharp
// Check humidity is low
if (plantConditions.Humidity < 50)
{
    // Check water is available
    var status = await GetIrrigationStatus();
    if (status.WaterLevel > 20)
    {
        // Start irrigation for 5 minutes
        await ControlIrrigation(new IrrigationCommandDto(
            Command: "START",
            DurationSeconds: 300));
    }
}
```

---

## 7. Error Handling

| Error | Cause | Response |
|-------|-------|----------|
| Low Water | waterLevel < 10% | 409 Conflict |
| Invalid Command | Not START/STOP | 400 Bad Request |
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
