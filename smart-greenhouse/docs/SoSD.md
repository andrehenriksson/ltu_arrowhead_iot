# System of Systems Description (SoSD)

## Smart Greenhouse - Arrowhead v5.2 Local Cloud

**Document Version:** 1.0  
**Date:** February 2026  
**Author:** Smart Greenhouse Development Team

---

## 1. Overview

The Smart Greenhouse System of Systems (SoS) is a dual-zone automated greenhouse management system built on the Eclipse Arrowhead Framework v5.2. The system demonstrates key Arrowhead concepts including service registration, discovery, dynamic orchestration, and authorization-controlled access.

### 1.1 Purpose

The SoS provides automated climate control for a greenhouse facility, optimizing plant growth conditions while minimizing energy consumption. The system monitors environmental conditions, makes intelligent decisions, and controls actuators to maintain optimal growing conditions.

### 1.2 Scope

This SoS consists of:
- 5 application systems providing 7 services
- 1 web dashboard for monitoring and control
- 3 Arrowhead core systems (Service Registry, Orchestrator, Authorization)

---

## 2. Local Cloud Architecture

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                    ARROWHEAD v5.2 CORE SYSTEMS (Docker)                     │
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐              │
│  │ Service Registry│  │  Orchestrator   │  │  Authorization  │              │
│  │     :8443       │  │    :8441        │  │     :8445       │              │
│  └─────────────────┘  └─────────────────┘  └─────────────────┘              │
└─────────────────────────────────────────────────────────────────────────────┘
                                    │
         ┌──────────────────────────┼──────────────────────────┐
         │                          │                          │
         ▼                          ▼                          ▼
┌─────────────────┐      ┌─────────────────┐      ┌─────────────────┐
│ PLANT CHAMBER   │      │ CLIMATE         │      │ CLIMATE CONTROL │
│ (Zone A)        │      │ CONTROLLER      │      │ ROOM (Zone B)   │
├─────────────────┤      ├─────────────────┤      ├─────────────────┤
│ greenhouse-     │◄─────│ climate-        │─────►│ weather-station │
│ sensors :8301   │      │ controller      │      │ :8302           │
│                 │      │ :8401           │      │                 │
│ greenhouse-     │◄─────│ (Consumer +     │─────►│ irrigation-     │
│ actuators :8502 │      │  Provider)      │      │ controller :8501│
└─────────────────┘      └─────────────────┘      └─────────────────┘
         │                                                 │
         └─────────────────────┬───────────────────────────┘
                               │
                               ▼
                    ┌─────────────────┐
                    │ DASHBOARD       │
                    │ (Web UI)        │
                    │ :5200           │
                    └─────────────────┘
```

---

## 3. Systems Inventory

| System Name | Port | Role | Technology |
|-------------|------|------|------------|
| greenhouse-sensors | 8301 | Provider | .NET 10 / ASP.NET Core |
| weather-station | 8302 | Provider | .NET 10 / ASP.NET Core |
| climate-controller | 8401 | Consumer + Provider | .NET 10 / ASP.NET Core |
| irrigation-controller | 8501 | Provider | .NET 10 / ASP.NET Core |
| greenhouse-actuators | 8502 | Provider | .NET 10 / ASP.NET Core |
| greenhouse-dashboard | 5200 | Web UI (Consumer) | Blazor Server |

---

## 4. Services Inventory

| Service Definition | Provider | Consumers | Interface | Encoding |
|-------------------|----------|-----------|-----------|----------|
| `getPlantConditions` | greenhouse-sensors | climate-controller | HTTP/REST | JSON |
| `getWeatherData` | weather-station | climate-controller | HTTP/REST | JSON |
| `getEnergySavingRecommendation` | climate-controller | (open) | HTTP/REST | JSON |
| `getIrrigationStatus` | irrigation-controller | climate-controller | HTTP/REST | JSON |
| `controlIrrigation` | irrigation-controller | climate-controller | HTTP/REST | JSON |
| `getActuatorStatus` | greenhouse-actuators | climate-controller | HTTP/REST | JSON |
| `controlActuator` | greenhouse-actuators | climate-controller | HTTP/REST | JSON |

---

## 5. Authorization Rules

The following authorization rules define which consumers can access which services:

| Provider System | Service | Authorized Consumers |
|-----------------|---------|---------------------|
| greenhouse-sensors | getPlantConditions | climatecontroller |
| weather-station | getWeatherData | climatecontroller |
| irrigation-controller | getIrrigationStatus | climatecontroller |
| irrigation-controller | controlIrrigation | climatecontroller |
| greenhouse-actuators | getActuatorStatus | climatecontroller |
| greenhouse-actuators | controlActuator | climatecontroller |
| climate-controller | getEnergySavingRecommendation | (all - open access) |

---

## 6. Data Flow

### 6.1 Monitoring Flow

1. `greenhouse-sensors` continuously monitors temperature, humidity, and CO₂ levels
2. `weather-station` monitors external weather conditions
3. `climate-controller` periodically queries sensor data via orchestration
4. Dashboard displays real-time data to operators

### 6.2 Control Flow

1. `climate-controller` analyzes sensor data against optimal thresholds
2. Based on analysis, `climate-controller` generates control decisions
3. Commands are sent to `irrigation-controller` and/or `greenhouse-actuators`
4. Actuators execute commands (start/stop fans, humidifiers, irrigation)
5. Feedback is provided via status services

### 6.3 Decision Thresholds

| Parameter | Minimum | Maximum | Unit |
|-----------|---------|---------|------|
| Temperature | 18.0 | 28.0 | °C |
| Humidity | 50.0 | 80.0 | % |
| CO₂ Level | 400 | 1200 | ppm |

---

## 7. Security Configuration

### 7.1 Development Mode (Declared Authentication)

- SSL/TLS: Disabled
- Authentication: Bearer token with system name
- Format: `Authorization: Bearer SYSTEM//{system-name}`

### 7.2 Production Mode (Certificate Authentication)

- SSL/TLS: Enabled (mTLS)
- Authentication: X.509 client certificates
- Certificate format: PKCS#12 (.p12)
- Trust chain: Cloud CA → System certificates

---

## 8. Network Configuration

### 8.1 Arrowhead Core Systems (Docker)

| Service | Internal Port | External Port |
|---------|--------------|---------------|
| Service Registry | 8443 | 8443 |
| Orchestrator | 8441 | 8441 |
| Authorization | 8445 | 8445 |

### 8.2 Application Systems (Local)

| System | Address | Port |
|--------|---------|------|
| greenhouse-sensors | localhost | 8301 |
| weather-station | localhost | 8302 |
| climate-controller | localhost | 8401 |
| irrigation-controller | localhost | 8501 |
| greenhouse-actuators | localhost | 8502 |
| greenhouse-dashboard | localhost | 5200 |

---

## 9. Dependencies

### 9.1 Runtime Dependencies

- .NET 10 SDK
- Docker (for Arrowhead core systems)
- Windows Terminal (optional, for startup script)

### 9.2 Arrowhead Core Systems

- ah5-core-java-spring (Service Registry, Orchestrator, Authorization)
- ah5-common-java-spring (Common libraries)

---

## 10. Operational Procedures

### 10.1 Startup Sequence

1. Start Docker containers with Arrowhead core systems
2. Start provider systems (sensors, weather, irrigation, actuators)
3. Start consumer/provider systems (climate-controller)
4. Start dashboard (optional)

### 10.2 Shutdown Sequence

1. Stop dashboard
2. Stop climate-controller
3. Stop provider systems
4. Stop Docker containers

---

## 11. Version History

| Version | Date | Changes |
|---------|------|---------|
| 1.0 | February 2026 | Initial release |
