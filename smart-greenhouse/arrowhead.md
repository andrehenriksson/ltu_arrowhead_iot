# Arrowhead Framework Documentation Requirements

This document outlines the required documentation for the Smart Greenhouse Arrowhead v5.2 project submission.

## Submission Requirements

The following documentation must be submitted in conjunction with the Arrowhead core documentation:

### 1. Issue Report
- A report of issues or errors found in the core systems (if any)
- Document any bugs, unexpected behavior, or configuration challenges encountered

### 2. SoS Local Cloud Diagrams
- **Local Cloud Graph** - Visual representation of the local cloud topology
- **Interactions Diagram** - System-to-system communication flows
- **Service Dataflow Diagrams** - Data flow between services

### 3. Required Documentation

| Document | Description | Quantity |
|----------|-------------|----------|
| **SoSD** | System of Systems Description | 1 |
| **SysD** | System Description | 1 per system |
| **IDD** | Interface Design Description | 1 per service produced |
| **SD** | Service Description | 1 per service produced |

#### Systems requiring SysD documents:
- `greenhouse-sensors`
- `weather-station`
- `climate-controller`
- `irrigation-controller`
- `greenhouse-actuators`
- `greenhouse-dashboard`

#### Services requiring IDD and SD documents:
| System | Service | IDD | SD |
|--------|---------|-----|-----|
| greenhouse-sensors | `getPlantConditions` | ✓ | ✓ |
| weather-station | `getWeatherData` | ✓ | ✓ |
| climate-controller | `getEnergySavingRecommendation` | ✓ | ✓ |
| irrigation-controller | `getIrrigationStatus` | ✓ | ✓ |
| irrigation-controller | `controlIrrigation` | ✓ | ✓ |
| greenhouse-actuators | `getActuatorStatus` | ✓ | ✓ |
| greenhouse-actuators | `controlActuator` | ✓ | ✓ |

### 4. Source Code
- Upload to a **public GitHub repository**
- Include README with setup instructions
- Document any dependencies and prerequisites

### 5. SysML Model (if applicable)
- System architecture diagrams
- Sequence diagrams
- State machine diagrams
- Use case diagrams

## Document Templates

### SoSD (System of Systems Description)
Should include:
- Overview of the local cloud
- List of all systems and their roles
- Authorization rules
- Network topology
- Security configuration (certificate/declared mode)

### SysD (System Description)
Should include for each system:
- System name and purpose
- Port and address configuration
- Services provided/consumed
- Dependencies
- Authentication method

### IDD (Interface Design Description)
Should include for each service:
- Service definition name
- Interface type (HTTP/REST, CoAP, etc.)
- Encoding (JSON, XML, etc.)
- Security requirements
- Request/Response schemas

### SD (Service Description)
Should include for each service:
- Service functionality
- Input/output parameters
- Data types and formats
- Example requests and responses
- Error handling

## Project Structure for Documentation

```
smart-greenhouse/
├── docs/
│   ├── SoSD.md                          # System of Systems Description
│   ├── systems/
│   │   ├── SysD-greenhouse-sensors.md
│   │   ├── SysD-weather-station.md
│   │   ├── SysD-climate-controller.md
│   │   ├── SysD-irrigation-controller.md
│   │   ├── SysD-greenhouse-actuators.md
│   │   └── SysD-greenhouse-dashboard.md
│   ├── interfaces/
│   │   ├── IDD-getPlantConditions.md
│   │   ├── IDD-getWeatherData.md
│   │   ├── IDD-getEnergySavingRecommendation.md
│   │   ├── IDD-getIrrigationStatus.md
│   │   ├── IDD-controlIrrigation.md
│   │   ├── IDD-getActuatorStatus.md
│   │   └── IDD-controlActuator.md
│   ├── services/
│   │   ├── SD-getPlantConditions.md
│   │   ├── SD-getWeatherData.md
│   │   ├── SD-getEnergySavingRecommendation.md
│   │   ├── SD-getIrrigationStatus.md
│   │   ├── SD-controlIrrigation.md
│   │   ├── SD-getActuatorStatus.md
│   │   └── SD-controlActuator.md
│   ├── diagrams/
│   │   ├── local-cloud-graph.png
│   │   ├── interactions-diagram.png
│   │   └── dataflow-diagram.png
│   └── issues-report.md
└── sysml/                               # If applicable
    └── ...
```

## References

- [Arrowhead Framework Documentation](https://arrowhead.2d04.2022.2.2)
- [Eclipse Arrowhead GitHub](https://github.com/eclipse-arrowhead)
- [Arrowhead Tools](https://arrowhead.2d04.2022.2.2)
