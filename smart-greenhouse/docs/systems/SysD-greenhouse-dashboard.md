# System Description (SysD)

## greenhouse-dashboard

**Document Version:** 1.0  
**Date:** February 2026

---

## 1. System Overview

| Property | Value |
|----------|-------|
| System Name | greenhouse-dashboard |
| System Type | Web UI (Consumer) |
| Port | 5200 |
| Technology | .NET 10 / Blazor Server |
| Location | Operator Workstation |

### 1.1 Purpose

The `greenhouse-dashboard` is a web-based monitoring and control interface for the Smart Greenhouse system. It provides real-time visualization of sensor data, actuator status, and climate controller decisions, along with manual override capabilities.

### 1.2 Responsibilities

- Display real-time sensor data (temperature, humidity, CO₂)
- Display weather station data
- Show actuator and irrigation status
- Provide manual control interface
- Display climate decisions and energy recommendations
- Monitor service health status

---

## 2. Services Provided

This system does not provide Arrowhead services (it is a pure consumer/UI).

---

## 3. Services Consumed (Direct HTTP)

The dashboard consumes data directly from greenhouse services via HTTP (not through Arrowhead orchestration):

| Service | System | Purpose |
|---------|--------|---------|
| `/api/conditions` | greenhouse-sensors | Plant conditions |
| `/api/weather` | weather-station | Weather data |
| `/api/status` | climate-controller | Climate status |
| `/api/energy` | climate-controller | Energy recommendations |
| `/api/irrigation` | irrigation-controller | Irrigation status |
| `/api/actuator` | greenhouse-actuators | Actuator statuses |

---

## 4. Configuration

### 4.1 Development Mode (appsettings.Development.json)

```json
{
  "Arrowhead": {
    "SslEnabled": false,
    "AuthenticationPolicy": "Declared"
  },
  "GreenhouseServices": {
    "SensorsAddress": "localhost",
    "SensorsPort": 8301,
    "WeatherStationAddress": "localhost",
    "WeatherStationPort": 8302,
    "ClimateControllerAddress": "localhost",
    "ClimateControllerPort": 8401,
    "IrrigationControllerAddress": "localhost",
    "IrrigationControllerPort": 8501,
    "ActuatorsAddress": "localhost",
    "ActuatorsPort": 8502,
    "UseSsl": false,
    "AuthenticationMode": "Declared",
    "DeclaredSystemName": "greenhouse-dashboard"
  },
  "Dashboard": {
    "RefreshIntervalSeconds": 3,
    "HistoryRetentionMinutes": 30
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
  "GreenhouseServices": {
    "UseSsl": true,
    "AuthenticationMode": "Certificate"
  },
  "Certificate": {
    "KeyStorePath": "certificates/greenhouse-dashboard.p12",
    "KeyStorePassword": "123456"
  }
}
```

---

## 5. User Interface Components

### 5.1 Dashboard Layout

```
┌─────────────────────────────────────────────────────────────────────────────┐
│  🌱 SMART GREENHOUSE DASHBOARD                          [Live] 🟢 Connected │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ┌─────────────────────────────────┐  ┌─────────────────────────────────┐   │
│  │  🌡️ PLANT CHAMBER (Zone A)      │  │  🌤️ WEATHER STATION             │   │
│  │  Temperature: 24.5°C            │  │  Outside Temp: 18.2°C           │   │
│  │  Humidity:    65%               │  │  Outside Hum:  72%              │   │
│  │  CO₂ Level:   800ppm            │  │  Wind: 5.2 m/s                  │   │
│  │  Status: OPTIMAL ✅             │  │  Condition: ☀️ Sunny             │   │
│  └─────────────────────────────────┘  └─────────────────────────────────┘   │
│                                                                              │
│  ┌─────────────────┐  ┌─────────────────┐  ┌───────────────────────────┐    │
│  │  🌬️ ACTUATORS    │  │  💧 IRRIGATION   │  │  💡 ENERGY SAVING          │    │
│  │  FAN:    [ON]   │  │  Status: ACTIVE │  │  Recommendation:          │    │
│  │  HUMID:  [OFF]  │  │  Water:  78%    │  │  USE NATURAL VENTILATION  │    │
│  │  HEATER: [OFF]  │  │  Flow: 2.5 L/m  │  │  Savings: ~15%            │    │
│  └─────────────────┘  └─────────────────┘  └───────────────────────────┘    │
│                                                                              │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │  🧠 CLIMATE DECISIONS                                    [Trigger]  │    │
│  │  14:32:15  VENTILATE   High humidity (78%)           Confidence: 92%│    │
│  │  14:28:00  IRRIGATE    Low soil moisture             Confidence: 88%│    │
│  │  14:15:00  IDLE        All conditions normal         Confidence: 95%│    │
│  └─────────────────────────────────────────────────────────────────────┘    │
│                                                                              │
│  ┌─────────────────────────────────────────────────────────────────────┐    │
│  │  🔗 ARROWHEAD SERVICES                                              │    │
│  │  🟢 Sensors  🟢 Weather  🟢 Actuators  🟢 Irrigation  🟢 Controller  │    │
│  └─────────────────────────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────────────────────────┘
```

### 5.2 Components

| Component | Description |
|-----------|-------------|
| SensorCard | Displays plant chamber conditions with status indicator |
| WeatherCard | Shows external weather data with condition icons |
| ActuatorCard | Lists actuators with manual control buttons |
| IrrigationCard | Shows irrigation status with start/stop controls |
| EnergyCard | Displays energy saving recommendations |
| DecisionLogCard | Shows climate decision history with trigger button |
| ServiceStatusBar | Displays health status of all services |

---

## 6. Features

### 6.1 Real-time Monitoring
- Auto-refresh every 3-5 seconds
- Visual status indicators (optimal/warning/critical)
- Connection status display

### 6.2 Manual Control
- Start/Stop actuators (fans, humidifiers, heaters)
- Start/Stop irrigation
- Trigger orchestration cycle manually

### 6.3 Historical Data
- Decision log with timestamps
- Configurable history retention (default 30 minutes)

---

## 7. Technology Stack

| Layer | Technology |
|-------|------------|
| UI Framework | Blazor Server (.NET 10) |
| Styling | Custom CSS (dark theme) |
| HTTP Client | HttpClient with certificate support |
| Real-time Updates | Server-side rendering with SignalR |

---

## 8. Dependencies

- Greenhouse.Common (shared DTOs)
- Microsoft.AspNetCore.Components (Blazor)

---

## 9. Startup

```powershell
cd greenhouse-dashboard
dotnet run --urls http://localhost:5200
```

Then open a browser and navigate to: http://localhost:5200

---

## 10. Browser Support

- Microsoft Edge (recommended)
- Google Chrome
- Mozilla Firefox
- Safari
