# Smart Greenhouse Documentation

This folder contains the complete Arrowhead Framework documentation for the Smart Greenhouse project.

## Document Structure

```
docs/
├── README.md                           # This file
├── SoSD.md                             # System of Systems Description
├── issues-report.md                    # Issues and errors report
│
├── systems/                            # System Descriptions (SysD)
│   ├── SysD-greenhouse-sensors.md
│   ├── SysD-weather-station.md
│   ├── SysD-climate-controller.md
│   ├── SysD-irrigation-controller.md
│   ├── SysD-greenhouse-actuators.md
│   └── SysD-greenhouse-dashboard.md
│
├── interfaces/                         # Interface Design Descriptions (IDD)
│   ├── IDD-getPlantConditions.md
│   ├── IDD-getWeatherData.md
│   ├── IDD-getEnergySavingRecommendation.md
│   ├── IDD-getIrrigationStatus.md
│   ├── IDD-controlIrrigation.md
│   ├── IDD-getActuatorStatus.md
│   └── IDD-controlActuator.md
│
├── services/                           # Service Descriptions (SD)
│   ├── SD-getPlantConditions.md
│   ├── SD-getWeatherData.md
│   ├── SD-getEnergySavingRecommendation.md
│   ├── SD-getIrrigationStatus.md
│   ├── SD-controlIrrigation.md
│   ├── SD-getActuatorStatus.md
│   └── SD-controlActuator.md
│
└── diagrams/                           # Architecture diagrams (to be added)
    ├── local-cloud-graph.png
    ├── interactions-diagram.png
    └── dataflow-diagram.png
```

## Document Types

### SoSD (System of Systems Description)
Describes the overall local cloud architecture, all systems, services, and their relationships.

### SysD (System Description)
One document per system, describing its purpose, configuration, services provided/consumed, and dependencies.

### IDD (Interface Design Description)
One document per service, describing the technical interface specification including endpoints, request/response formats, and security.

### SD (Service Description)
One document per service, describing the functional aspects including use cases, behavior, and integration details.

## Quick Links

| Document Type | Systems/Services |
|---------------|-----------------|
| **SoSD** | [System of Systems](SoSD.md) |
| **SysD** | [Sensors](systems/SysD-greenhouse-sensors.md) · [Weather](systems/SysD-weather-station.md) · [Climate](systems/SysD-climate-controller.md) · [Irrigation](systems/SysD-irrigation-controller.md) · [Actuators](systems/SysD-greenhouse-actuators.md) · [Dashboard](systems/SysD-greenhouse-dashboard.md) |
| **IDD** | [getPlantConditions](interfaces/IDD-getPlantConditions.md) · [getWeatherData](interfaces/IDD-getWeatherData.md) · [getEnergySaving](interfaces/IDD-getEnergySavingRecommendation.md) · [getIrrigation](interfaces/IDD-getIrrigationStatus.md) · [controlIrrigation](interfaces/IDD-controlIrrigation.md) · [getActuator](interfaces/IDD-getActuatorStatus.md) · [controlActuator](interfaces/IDD-controlActuator.md) |
| **SD** | [getPlantConditions](services/SD-getPlantConditions.md) · [getWeatherData](services/SD-getWeatherData.md) · [getEnergySaving](services/SD-getEnergySavingRecommendation.md) · [getIrrigation](services/SD-getIrrigationStatus.md) · [controlIrrigation](services/SD-controlIrrigation.md) · [getActuator](services/SD-getActuatorStatus.md) · [controlActuator](services/SD-controlActuator.md) |

## Services Summary

| Service | Provider | Type | IDD | SD |
|---------|----------|------|-----|-----|
| getPlantConditions | greenhouse-sensors | Query | ✅ | ✅ |
| getWeatherData | weather-station | Query | ✅ | ✅ |
| getEnergySavingRecommendation | climate-controller | Query | ✅ | ✅ |
| getIrrigationStatus | irrigation-controller | Query | ✅ | ✅ |
| controlIrrigation | irrigation-controller | Control | ✅ | ✅ |
| getActuatorStatus | greenhouse-actuators | Query | ✅ | ✅ |
| controlActuator | greenhouse-actuators | Control | ✅ | ✅ |

## Document Status

| Document | Status | Last Updated |
|----------|--------|--------------|
| SoSD | ✅ Complete | February 2026 |
| SysD (all 6) | ✅ Complete | February 2026 |
| IDD (all 7) | ✅ Complete | February 2026 |
| SD (all 7) | ✅ Complete | February 2026 |
| Issues Report | 📝 Template | February 2026 |
| Diagrams | ⏳ Pending | - |
