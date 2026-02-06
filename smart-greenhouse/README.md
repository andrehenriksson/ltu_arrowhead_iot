# Smart Greenhouse - Arrowhead v5.2 Demo

A dual-zone smart greenhouse system demonstrating Arrowhead Framework v5.2 concepts:
- Service registration and discovery
- Dynamic orchestration
- Authorization-controlled access
- Cross-zone communication

## Architecture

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
```

## Services

| System | Port | Type | Services Provided |
|--------|------|------|-------------------|
| greenhouse-sensors | 8301 | Provider | `getPlantConditions` |
| weather-station | 8302 | Provider | `getWeatherData` |
| climate-controller | 8401 | Consumer + Provider | `getEnergySavingRecommendation` |
| irrigation-controller | 8501 | Provider | `getIrrigationStatus`, `controlIrrigation` |
| greenhouse-actuators | 8502 | Provider | `getActuatorStatus`, `controlActuator` |
| greenhouse-dashboard | 5200 | Web UI | Dashboard (Blazor Server) |

## Authorization Rules

| Provider | Authorized Consumers |
|----------|---------------------|
| greenhouse-sensors | `climatecontroller` |
| weather-station | `climatecontroller` |
| irrigation-controller | `climatecontroller` |
| greenhouse-actuators | `climatecontroller` |
| climate-controller | (all - open) |

## Data Flow

1. **greenhouse-sensors** publishes temperature, humidity, CO₂ readings
2. **weather-station** publishes external weather conditions
3. **climate-controller** consumes both, analyzes data, makes decisions
4. **climate-controller** commands **irrigation-controller** to start/stop watering
5. **climate-controller** commands **greenhouse-actuators** to control fans/humidifiers

## Prerequisites

1. Arrowhead Core Systems running (Docker):
   ```bash
   docker-compose up -d
   ```

2. For SSL mode: Generate certificates for each system

## Running the System

### Option 1: Docker Compose (Recommended)

The easiest way to run the entire system with a single command:

```bash
# Development mode (Declared authentication, no SSL)
docker compose up --build

# Production mode (Certificate authentication, SSL)
docker compose -f compose.yaml -f compose.production.yaml up --build -d
```

| Mode | Authentication | SSL | Command |
|------|---------------|-----|---------|
| Development | Declared (Bearer token) | No | `docker compose up` |
| Production | Certificate (mTLS) | Yes | `docker compose -f compose.yaml -f compose.production.yaml up` |

See [DOCKER.md](DOCKER.md) for detailed Docker deployment instructions.

### Option 2: PowerShell Script

Start all services in Windows Terminal tabs:

```powershell
# Interactive mode - prompts for authentication mode
.\Start-SmartGreenhouse.ps1

# Declared mode (token-based, no SSL - for development)
.\Start-SmartGreenhouse.ps1 -AuthMode Declared

# Certificate mode (mTLS, SSL - for production)
.\Start-SmartGreenhouse.ps1 -AuthMode Certificate

# Force restart (kills existing processes on required ports)
.\Start-SmartGreenhouse.ps1 -AuthMode Declared -Force

# Without the dashboard
.\Start-SmartGreenhouse.ps1 -AuthMode Declared -NoDashboard
```

Stop all services:

```powershell
# Stop all Smart Greenhouse services
.\Stop-SmartGreenhouse.ps1 -All
```

| Parameter | Description |
|-----------|-------------|
| `-AuthMode` | `Declared` (Development) or `Certificate` (Production) |
| `-Force` | Kill existing processes on required ports before starting |
| `-NoDashboard` | Skip starting the dashboard UI |

> **Note:** When using Certificate mode, ensure Arrowhead Core is also running in Certificate mode.
> Run `.\Switch-AuthenticationMode.ps1` in the `config-templates` folder to switch core modes.

### Option 3: Manual Terminal Startup

Start each system in separate terminals:

```powershell
# Terminal 1 - Sensors
cd greenhouse-sensors
dotnet run

# Terminal 2 - Weather Station  
cd weather-station
dotnet run

# Terminal 3 - Irrigation Controller
cd irrigation-controller
dotnet run

# Terminal 4 - Actuators
cd greenhouse-actuators
dotnet run

# Terminal 5 - Climate Controller (start after providers)
cd climate-controller
dotnet run

# Terminal 6 - Dashboard (start after all services)
cd greenhouse-dashboard
dotnet run --urls http://localhost:5200
```

Then open the dashboard at: http://localhost:5200

## API Endpoints

### greenhouse-sensors (:8301)
- `GET /api/conditions` - Get current plant conditions
- `POST /api/conditions/simulate` - Set test conditions
- `GET /health` - Health check

### weather-station (:8302)
- `GET /api/weather` - Get current weather
- `POST /api/weather/simulate` - Set test weather
- `GET /health` - Health check

### irrigation-controller (:8501)
- `GET /api/irrigation` - Get irrigation status
- `POST /api/irrigation/control` - Control irrigation
- `POST /api/irrigation/refill` - Refill reservoir (testing)
- `GET /health` - Health check

### greenhouse-actuators (:8502)
- `GET /api/actuator` - Get all actuator statuses
- `GET /api/actuator/{type}` - Get specific actuator (FAN, HUMIDIFIER, HEATER)
- `POST /api/actuator/control` - Control actuator
- `GET /health` - Health check

### climate-controller (:8401)
- `GET /api/energy` - Get energy saving recommendations
- `GET /api/status` - Get current orchestration status
- `POST /api/trigger` - Manually trigger orchestration cycle
- `GET /health` - Health check

## Example: Trigger Low Humidity Scenario

```powershell
# Set low humidity on sensors
Invoke-RestMethod -Uri "http://localhost:8301/api/conditions/simulate" -Method POST `
    -ContentType "application/json" -Body '{"temperature": 24, "humidity": 45, "co2Level": 600, "timestamp": "2026-02-02T00:00:00Z"}'

# Trigger orchestration
Invoke-RestMethod -Uri "http://localhost:8401/api/trigger" -Method POST

# Check climate controller status
Invoke-RestMethod -Uri "http://localhost:8401/api/status"

# Check irrigation status (should be active)
Invoke-RestMethod -Uri "http://localhost:8501/api/irrigation"
```

## Project Structure

```
smart-greenhouse/
├── SmartGreenhouse.sln
├── Greenhouse.Common/          # Shared DTOs and constants
│   ├── Constants/
│   └── Dto/
├── greenhouse-sensors/         # Plant condition sensors
├── weather-station/            # External weather monitoring
├── irrigation-controller/      # Water pump control
├── greenhouse-actuators/       # Fans, humidifier, heater control
└── climate-controller/         # Orchestration and decision making
```

## Certificate Authentication

To run in certificate (mTLS) mode:

1. **Generate certificates** for all services:
   ```powershell
   cd scripts
   .\Generate-Certificates.ps1
   ```

2. **Switch Arrowhead Core** to certificate mode:
   ```powershell
   cd ..\config-templates
   .\Switch-AuthenticationMode.ps1
   # Select option [2] Certificate Authentication
   ```

3. **Start Smart Greenhouse** in certificate mode:
   ```powershell
   .\Start-SmartGreenhouse.ps1 -AuthMode Certificate
   ```

> **Note:** The certificates include the proper `DNQ=sy` (DN Qualifier for SYSTEM type) required by Arrowhead,
> and the truststore contains the full CA chain (TestCloud → Company → arrowhead.eu root).
