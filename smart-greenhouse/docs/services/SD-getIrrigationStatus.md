# Service Description (SD)

## getIrrigationStatus

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Identification

| Property | Value |
|----------|-------|
| Service Definition | `getIrrigationStatus` |
| Version | 1.0.0 |
| Provider | irrigation-controller |
| Category | Status / Monitoring |

---

## 2. Functional Description

### 2.1 Overview

The `getIrrigationStatus` service provides the current state of the irrigation system including pump status, water reservoir level, flow rate, and timing information.

### 2.2 Use Cases

1. **Monitoring**: Track irrigation system state in real-time
2. **Decision Making**: Climate controller checks status before issuing commands
3. **Maintenance**: Monitor water levels for refill alerts
4. **Dashboard**: Display irrigation status to operators

### 2.3 Behavior

- Returns current pump state (running/stopped)
- Tracks water reservoir level (decreases during operation)
- Shows remaining time for timed irrigation cycles
- Records last irrigation timestamp

---

## 3. Input/Output Specification

### 3.1 Input Parameters

None required.

### 3.2 Output Parameters

| Parameter | Type | Unit | Description |
|-----------|------|------|-------------|
| isActive | boolean | - | Pump currently running |
| waterLevel | double | % | Reservoir level (0-100) |
| flowRate | double | L/min | Current flow rate |
| lastIrrigationTime | DateTime? | UTC | Last irrigation start |
| remainingSeconds | int? | seconds | Time left in cycle |
| timestamp | DateTime | UTC | Status timestamp |

### 3.3 Example Response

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

---

## 4. Status Indicators

### 4.1 Water Level States

| Level | Status | Action |
|-------|--------|--------|
| 80-100% | Full | Normal operation |
| 40-79% | Adequate | Normal operation |
| 20-39% | Low | Consider refill |
| 10-19% | Critical | Refill soon |
| < 10% | Empty | Cannot irrigate |

### 4.2 Pump States

| State | isActive | Description |
|-------|----------|-------------|
| Running | true | Pump actively watering |
| Stopped | false | Pump idle |

---

## 5. Integration with Climate Controller

The climate controller uses this service to:

1. **Pre-check** before issuing START command
2. **Verify** commands were executed
3. **Monitor** ongoing irrigation cycles
4. **Track** water consumption

### Decision Flow

```
Climate Controller                    Irrigation Controller
       │                                      │
       │──── GET /api/irrigation ────────────►│
       │◄─── Status (waterLevel: 78%) ────────│
       │                                      │
       │ [Analyze: humidity low, water OK]    │
       │                                      │
       │──── POST /api/irrigation/control ───►│
       │     {"command": "START"}             │
       │◄─── Response (success: true) ────────│
       │                                      │
```

---

## 6. Quality of Service

| Metric | Value |
|--------|-------|
| Availability | 99.5% |
| Response Time | < 50ms |
| Data Freshness | Real-time |

---

## 7. Water Consumption Model

| Flow Rate | Duration | Consumption |
|-----------|----------|-------------|
| 2.5 L/min | 5 min | 12.5 L |
| 2.5 L/min | 10 min | 25 L |
| 1.0 L/min | 5 min | 5 L |

Water level decreases proportionally during irrigation.

---

## 8. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
