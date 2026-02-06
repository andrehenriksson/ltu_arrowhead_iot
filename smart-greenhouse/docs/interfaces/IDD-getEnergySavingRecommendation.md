# Interface Design Description (IDD)

## getEnergySavingRecommendation

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Overview

| Property | Value |
|----------|-------|
| Service Definition | `getEnergySavingRecommendation` |
| Version | 1.0.0 |
| Provider System | climate-controller |
| Interface Type | HTTP/REST |
| Encoding | JSON |
| Security | Open (all consumers) |

### 1.1 Purpose

Provides energy-saving recommendations based on current environmental conditions and actuator states. The climate controller analyzes data and suggests optimizations to reduce energy consumption.

---

## 2. Interface Specification

### 2.1 Endpoint

| Property | Value |
|----------|-------|
| Method | GET |
| Path | `/api/energy` |
| Base URL | `http://localhost:8401` (Development) |
| Base URL | `https://localhost:8401` (Production) |

### 2.2 Request

#### Headers

| Header | Required | Description |
|--------|----------|-------------|
| Authorization | Optional | `Bearer SYSTEM//{consumer-name}` |

#### Request Body

None

### 2.3 Response

#### Success Response (200 OK)

```json
{
  "recommendationType": "USE_NATURAL_VENTILATION",
  "reason": "Outside temperature (18°C) is close to target. Consider opening vents instead of running fans.",
  "estimatedSavings": 15.0,
  "actions": [
    {
      "actuatorType": "FAN",
      "suggestedCommand": "STOP",
      "suggestedLevel": null,
      "rationale": "Natural airflow sufficient for current conditions"
    }
  ],
  "validUntil": "2026-02-05T11:00:00Z"
}
```

#### Response Schema

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| recommendationType | string | Yes | Type of recommendation |
| reason | string | Yes | Human-readable explanation |
| estimatedSavings | number | Yes | Estimated energy savings (%) |
| actions | array | Yes | List of recommended actions |
| validUntil | string | Yes | Recommendation expiry (ISO 8601) |

#### Recommendation Types

| Type | Description |
|------|-------------|
| REDUCE_HEATING | Lower heating to save energy |
| REDUCE_COOLING | Lower cooling/fan usage |
| USE_NATURAL_VENTILATION | Use natural airflow instead of fans |
| OPTIMIZE_HUMIDITY | Adjust humidifier settings |
| NO_CHANGES | Current settings are optimal |

#### RecommendedActionDto Schema

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| actuatorType | string | Yes | FAN, HUMIDIFIER, or HEATER |
| suggestedCommand | string | Yes | START, STOP, or SET_LEVEL |
| suggestedLevel | integer | No | Power level (0-100) if applicable |
| rationale | string | Yes | Explanation for this action |

#### No Recommendation Response (200 OK)

```json
{
  "message": "No recommendations at this time"
}
```

---

## 3. Data Types

### EnergySavingRecommendationDto

```csharp
public record EnergySavingRecommendationDto(
    string RecommendationType,
    string Reason,
    double EstimatedSavings,
    List<RecommendedActionDto> Actions,
    DateTime ValidUntil);
```

### RecommendedActionDto

```csharp
public record RecommendedActionDto(
    string ActuatorType,
    string SuggestedCommand,
    int? SuggestedLevel,
    string Rationale);
```

---

## 4. Security

This service has **open access** - any authenticated system can consume it.

### 4.1 Declared Authentication (Development)

```http
GET /api/energy HTTP/1.1
Host: localhost:8401
Authorization: Bearer SYSTEM//greenhouse-dashboard
```

---

## 5. Arrowhead Service Registration

```json
{
  "serviceDefinition": "getEnergySavingRecommendation",
  "version": "1.0.0",
  "interfaces": ["HTTP-SECURE-JSON", "HTTP-INSECURE-JSON"],
  "metadata": {
    "access": "open"
  }
}
```

---

## 6. Example Usage

### cURL

```bash
curl -X GET "http://localhost:8401/api/energy"
```

### PowerShell

```powershell
Invoke-RestMethod -Uri "http://localhost:8401/api/energy"
```

---

## 7. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
