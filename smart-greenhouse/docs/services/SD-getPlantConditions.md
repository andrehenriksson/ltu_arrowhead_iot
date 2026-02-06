# Service Description (SD)

## getPlantConditions

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Identification

| Property | Value |
|----------|-------|
| Service Definition | `getPlantConditions` |
| Version | 1.0.0 |
| Provider | greenhouse-sensors |
| Category | Sensor Data |

---

## 2. Functional Description

### 2.1 Overview

The `getPlantConditions` service provides real-time environmental sensor data from the greenhouse plant chamber. It returns the current temperature, humidity, and CO₂ concentration levels.

### 2.2 Use Cases

1. **Climate Monitoring**: Climate controller queries conditions to make control decisions
2. **Dashboard Display**: Web dashboard displays current conditions to operators
3. **Threshold Alerting**: Systems can check if conditions are outside optimal ranges

### 2.3 Behavior

- Returns the most recent sensor readings
- Readings are updated continuously by internal sensor simulation
- In simulation mode, values drift naturally over time
- Simulation can be overridden via `/api/conditions/simulate` endpoint

---

## 3. Input/Output Specification

### 3.1 Input Parameters

None required. This is a simple query service.

### 3.2 Output Parameters

| Parameter | Type | Unit | Description |
|-----------|------|------|-------------|
| temperature | double | °C | Plant chamber temperature |
| humidity | double | % | Relative humidity (0-100) |
| co2Level | double | ppm | CO₂ concentration |
| timestamp | DateTime | UTC | Time of reading |

### 3.3 Example Response

```json
{
  "temperature": 24.5,
  "humidity": 65.0,
  "co2Level": 800.0,
  "timestamp": "2026-02-05T10:30:00Z"
}
```

---

## 4. Operational Parameters

### 4.1 Optimal Ranges

| Parameter | Minimum | Maximum | Description |
|-----------|---------|---------|-------------|
| temperature | 18.0°C | 28.0°C | Optimal growing temperature |
| humidity | 50% | 80% | Optimal humidity range |
| co2Level | 400 ppm | 1200 ppm | Optimal CO₂ range |

### 4.2 Alert Thresholds

| Condition | Threshold | Action |
|-----------|-----------|--------|
| Low Temperature | < 18°C | Activate heater |
| High Temperature | > 28°C | Activate fans/cooling |
| Low Humidity | < 50% | Activate irrigation/humidifier |
| High Humidity | > 80% | Activate ventilation |
| High CO₂ | > 1200 ppm | Activate ventilation |

---

## 5. Quality of Service

| Metric | Value |
|--------|-------|
| Availability | 99.5% |
| Response Time | < 100ms |
| Update Frequency | Continuous (real-time) |
| Data Freshness | < 5 seconds |

---

## 6. Error Handling

| Scenario | Response |
|----------|----------|
| Sensor failure | Returns last known good value with stale timestamp |
| Service unavailable | HTTP 503 Service Unavailable |
| Authorization failure | HTTP 401/403 |

---

## 7. Dependencies

- Internal sensor simulation service
- Arrowhead Service Registry (for registration)

---

## 8. Simulation Mode

For testing purposes, conditions can be set manually:

```http
POST /api/conditions/simulate
Content-Type: application/json

{
  "temperature": 30.0,
  "humidity": 45.0,
  "co2Level": 1500.0,
  "timestamp": "2026-02-05T12:00:00Z"
}
```

This allows testing of climate controller decision logic.

---

## 9. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
