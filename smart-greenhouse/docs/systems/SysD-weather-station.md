# System Description (SysD)

## weather-station

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. System Overview

| Property | Value |
|----------|-------|
| System Name | weather-station |
| System Type | Provider |
| Port | 8302 |
| Technology | .NET 10 / ASP.NET Core |
| Location | Climate Control Room (Zone B) |

### 1.1 Purpose

The `weather-station` system simulates and provides external weather data. It monitors outside temperature, humidity, wind speed, precipitation, and weather conditions, making this data available to the climate controller for decision-making.

### 1.2 Responsibilities

- Monitor external weather conditions
- Provide weather data via REST API
- Register services with Arrowhead Service Registry
- Support simulation mode for testing

---

## 2. Services Provided

| Service Definition | Version | Interface | Path |
|-------------------|---------|-----------|------|
| `getWeatherData` | 1.0.0 | HTTP/REST | `/api/weather` |

---

## 3. Services Consumed

This system does not consume any services.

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
    "Port": 8302
  }
}
```

### 4.2 Production Mode (appsettings.json)

```json
{
  "Arrowhead": {
    "SslEnabled": true,
    "AuthenticationPolicy": "Certificate"
  },
  "System": {
    "SystemName": "weatherstation",
    "Port": 8302
  },
  "Certificate": {
    "KeyStorePath": "certificates/weatherstation.p12",
    "KeyStorePassword": "123456"
  }
}
```

---

## 5. API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/weather` | Get current weather data |
| POST | `/api/weather/simulate` | Set test weather (simulation) |
| GET | `/health` | Health check endpoint |

---

## 6. Data Model

### WeatherDataDto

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

| Field | Type | Unit | Description |
|-------|------|------|-------------|
| temperature | double | °C | Outside temperature |
| humidity | double | % | Outside humidity |
| windSpeed | double | m/s | Wind speed |
| precipitation | double | mm | Precipitation amount |
| condition | string | - | Weather condition (sunny, cloudy, rainy, etc.) |
| timestamp | DateTime | ISO 8601 | Reading timestamp |

---

## 7. Authorization

| Authorized Consumer | Service |
|--------------------|---------|
| climatecontroller | getWeatherData |

---

## 8. Dependencies

- Arrowhead.Provider library
- Greenhouse.Common (shared DTOs)

---

## 9. Startup

```powershell
cd weather-station
dotnet run
```

The system will:
1. Start HTTP server on port 8302
2. Register `getWeatherData` service with Service Registry
3. Begin serving weather data requests
