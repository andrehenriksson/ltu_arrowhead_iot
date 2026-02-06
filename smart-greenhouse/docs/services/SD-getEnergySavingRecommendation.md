# Service Description (SD)

## getEnergySavingRecommendation

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Identification

| Property | Value |
|----------|-------|
| Service Definition | `getEnergySavingRecommendation` |
| Version | 1.0.0 |
| Provider | climate-controller |
| Category | Analytics / Optimization |

---

## 2. Functional Description

### 2.1 Overview

The `getEnergySavingRecommendation` service provides intelligent recommendations for reducing energy consumption while maintaining optimal growing conditions. It analyzes current environmental data and actuator states to suggest optimizations.

### 2.2 Use Cases

1. **Energy Optimization**: Identify opportunities to reduce energy usage
2. **Operator Guidance**: Provide actionable suggestions to operators
3. **Automated Control**: Enable automated energy-saving modes

### 2.3 Behavior

- Analyzes current plant conditions vs. outside weather
- Compares actuator states with actual needs
- Generates recommendations with estimated savings
- Recommendations have validity periods

---

## 3. Input/Output Specification

### 3.1 Input Parameters

None required (service uses internal state).

### 3.2 Output Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| recommendationType | string | Category of recommendation |
| reason | string | Human-readable explanation |
| estimatedSavings | double | Estimated savings (%) |
| actions | array | Specific recommended actions |
| validUntil | DateTime | Recommendation expiry |

### 3.3 Example Response

```json
{
  "recommendationType": "USE_NATURAL_VENTILATION",
  "reason": "Outside temperature (18°C) is close to target. Consider natural ventilation instead of running fans.",
  "estimatedSavings": 15.0,
  "actions": [
    {
      "actuatorType": "FAN",
      "suggestedCommand": "STOP",
      "suggestedLevel": null,
      "rationale": "Natural airflow sufficient"
    }
  ],
  "validUntil": "2026-02-05T11:00:00Z"
}
```

---

## 4. Recommendation Types

| Type | Trigger Condition | Typical Savings |
|------|-------------------|-----------------|
| REDUCE_HEATING | Outside temp rising | 10-20% |
| REDUCE_COOLING | Outside temp dropping | 10-20% |
| USE_NATURAL_VENTILATION | Favorable weather | 15-25% |
| OPTIMIZE_HUMIDITY | Humidity imbalance | 5-10% |
| NO_CHANGES | All optimal | 0% |

---

## 5. Decision Logic

### 5.1 Analysis Inputs

| Data Source | Parameters Used |
|-------------|-----------------|
| greenhouse-sensors | temperature, humidity, co2Level |
| weather-station | temperature, humidity, windSpeed, condition |
| greenhouse-actuators | isActive, level for each actuator |

### 5.2 Recommendation Algorithm

1. Compare indoor vs outdoor conditions
2. Check if actuators are running unnecessarily
3. Identify natural alternatives to powered systems
4. Calculate potential energy savings
5. Generate actionable recommendations

### 5.3 Example Scenarios

| Indoor | Outdoor | Actuators | Recommendation |
|--------|---------|-----------|----------------|
| 25°C | 20°C | Fan ON | Use natural ventilation |
| 22°C | 5°C | Heater ON | Continue heating |
| 24°C | 24°C | Fan ON | Stop fan, open vents |

---

## 6. Quality of Service

| Metric | Value |
|--------|-------|
| Availability | 99% |
| Response Time | < 200ms |
| Update Frequency | On-demand + every orchestration cycle |

---

## 7. Access Control

This service has **open access** - any authenticated system can query it. This allows dashboards and monitoring systems to display recommendations without special authorization.

---

## 8. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
