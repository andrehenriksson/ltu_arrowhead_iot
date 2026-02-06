# Interface Design Description (IDD)

## getWeatherData

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. Service Overview

| Property | Value |
|----------|-------|
| Service Definition | `getWeatherData` |
| Version | 1.0.0 |
| Provider System | weather-station |
| Interface Type | HTTP/REST |
| Encoding | JSON |
| Security | Token (Declared) / Certificate (Production) |

### 1.1 Purpose

Provides current external weather conditions including temperature, humidity, wind speed, precipitation, and weather condition description.

---

## 2. Interface Specification

### 2.1 Endpoint

| Property | Value |
|----------|-------|
| Method | GET |
| Path | `/api/weather` |
| Base URL | `http://localhost:8302` (Development) |
| Base URL | `https://localhost:8302` (Production) |

### 2.2 Request

#### Headers

| Header | Required | Description |
|--------|----------|-------------|
| Authorization | Yes (Declared mode) | `Bearer SYSTEM//{consumer-name}` |

#### Query Parameters

None

#### Request Body

None

### 2.3 Response

#### Success Response (200 OK)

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

#### Response Schema

| Field | Type | Required | Unit | Description |
|-------|------|----------|------|-------------|
| temperature | number | Yes | °C | Outside temperature |
| humidity | number | Yes | % | Outside relative humidity |
| windSpeed | number | Yes | m/s | Wind speed |
| precipitation | number | Yes | mm | Precipitation amount |
| condition | string | Yes | - | Weather condition description |
| timestamp | string | Yes | ISO 8601 | Reading timestamp (UTC) |

#### Condition Values

| Value | Description |
|-------|-------------|
| sunny | Clear sky, bright sun |
| cloudy | Overcast sky |
| partly cloudy | Mix of sun and clouds |
| rainy | Precipitation occurring |
| stormy | Thunderstorm conditions |
| snowy | Snow falling |
| foggy | Low visibility due to fog |
| windy | High wind conditions |

#### Error Responses

| Status | Description |
|--------|-------------|
| 401 Unauthorized | Missing or invalid authorization |
| 403 Forbidden | Consumer not authorized |
| 500 Internal Server Error | Server error |

---

## 3. Data Types

### WeatherDataDto

```csharp
public record WeatherDataDto(
    double Temperature,        // °C (outside)
    double Humidity,           // % (outside)
    double WindSpeed,          // m/s
    double Precipitation,      // mm
    string Condition,          // e.g., "sunny", "cloudy", "rainy"
    DateTime Timestamp);
```

---

## 4. Security

### 4.1 Declared Authentication (Development)

```http
GET /api/weather HTTP/1.1
Host: localhost:8302
Authorization: Bearer SYSTEM//climatecontroller
```

### 4.2 Certificate Authentication (Production)

- Requires valid X.509 client certificate
- mTLS connection required

---

## 5. Arrowhead Service Registration

```json
{
  "serviceDefinition": "getWeatherData",
  "version": "1.0.0",
  "interfaces": ["HTTP-SECURE-JSON", "HTTP-INSECURE-JSON"],
  "metadata": {
    "unit-temperature": "celsius",
    "unit-humidity": "percent",
    "unit-windspeed": "m/s",
    "unit-precipitation": "mm"
  }
}
```

---

## 6. Example Usage

### cURL

```bash
curl -X GET "http://localhost:8302/api/weather" \
  -H "Authorization: Bearer SYSTEM//climatecontroller"
```

### PowerShell

```powershell
Invoke-RestMethod -Uri "http://localhost:8302/api/weather" `
  -Headers @{ "Authorization" = "Bearer SYSTEM//climatecontroller" }
```

---

## 7. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0.0 | February 2026 | Initial release |
