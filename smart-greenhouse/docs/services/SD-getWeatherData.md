# Service Description (SD)

## getWeatherData

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Identification

| Property | Value |
|----------|-------|
| Service Definition | `getWeatherData` |
| Version | 1.0.0 |
| Provider | weather-station |
| Category | Sensor Data |

---

## 2. Functional Description

### 2.1 Overview

The `getWeatherData` service provides external weather conditions from the weather station. This data is used by the climate controller to make intelligent decisions about greenhouse climate management.

### 2.2 Use Cases

1. **Energy Optimization**: Use natural conditions when outdoor weather is favorable
2. **Predictive Control**: Anticipate heating/cooling needs based on weather trends
3. **Dashboard Display**: Show operators the external conditions

### 2.3 Behavior

- Returns current external weather readings
- Weather conditions affect climate control decisions
- Simulation mode available for testing scenarios

---

## 3. Input/Output Specification

### 3.1 Input Parameters

None required.

### 3.2 Output Parameters

| Parameter | Type | Unit | Description |
|-----------|------|------|-------------|
| temperature | double | °C | Outside temperature |
| humidity | double | % | Outside relative humidity |
| windSpeed | double | m/s | Wind speed |
| precipitation | double | mm | Current precipitation |
| condition | string | - | Weather description |
| timestamp | DateTime | UTC | Time of reading |

### 3.3 Example Response

```json
{
  "temperature": 18.2,
  "humidity": 72.0,
  "windSpeed": 5.2,
  "precipitation": 0.0,
  "condition": "sunny",
  "timestamp": "2026-02-05T10:30:00Z"
}
```

---

## 4. Weather Conditions

| Condition | Icon | Description |
|-----------|------|-------------|
| sunny | ☀️ | Clear sky |
| cloudy | ☁️ | Overcast |
| partly cloudy | ⛅ | Mixed |
| rainy | 🌧️ | Precipitation |
| stormy | ⛈️ | Thunderstorm |
| snowy | ❄️ | Snow |
| foggy | 🌫️ | Low visibility |
| windy | 💨 | High winds |

---

## 5. Climate Control Integration

### 5.1 Decision Factors

| Weather Factor | Greenhouse Impact |
|----------------|-------------------|
| High outside temp | Reduce heating, consider natural ventilation |
| Low outside temp | Increase heating needs |
| High outside humidity | May affect dehumidification |
| High wind | Affects ventilation efficiency |
| Rain | No irrigation needed (outdoor plants) |

### 5.2 Energy Saving Scenarios

| Scenario | Recommendation |
|----------|----------------|
| Outside temp ≈ target temp | Use natural ventilation |
| Sunny day, mild weather | Reduce artificial heating |
| Rainy/humid | Monitor indoor humidity |

---

## 6. Quality of Service

| Metric | Value |
|--------|-------|
| Availability | 99.5% |
| Response Time | < 100ms |
| Update Frequency | Every 5 minutes |

---

## 7. Simulation Mode

For testing:

```http
POST /api/weather/simulate
Content-Type: application/json

{
  "temperature": 5.0,
  "humidity": 90.0,
  "windSpeed": 15.0,
  "precipitation": 5.0,
  "condition": "rainy",
  "timestamp": "2026-02-05T12:00:00Z"
}
```

---

## 8. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
