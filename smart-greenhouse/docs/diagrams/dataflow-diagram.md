# Data Flow Diagram

## Smart Greenhouse - Complete Data Flow

```mermaid
flowchart TB
    subgraph SENSORS ["📊 Data Collection Layer"]
        GS[🌡️ Greenhouse Sensors<br/>:8301]
        WS[🌤️ Weather Station<br/>:8302]
    end

    subgraph CORE ["☁️ Arrowhead Core (Docker)"]
        SR[(Service Registry<br/>:8443)]
        OR[Orchestrator<br/>:8441]
        AZ[Authorization<br/>:8445]
    end

    subgraph CONTROL ["🧠 Decision Layer"]
        CC[Climate Controller<br/>:8401]
        PE[Predictive Engine]
    end

    subgraph ACTUATORS ["⚙️ Actuation Layer"]
        GA[🌀 Greenhouse Actuators<br/>:8502<br/>Fan / Humidifier / Heater]
        IC[💧 Irrigation Controller<br/>:8501]
    end

    subgraph UI ["👁️ Monitoring Layer"]
        DB[📱 Dashboard<br/>:5200]
    end

    %% Registration Flow
    GS -.->|1. Register| SR
    WS -.->|1. Register| SR
    CC -.->|1. Register| SR
    GA -.->|1. Register| SR
    IC -.->|1. Register| SR

    %% Orchestration Flow
    CC -->|2. Request Orchestration| OR
    OR -->|3. Check Authorization| AZ
    OR -->|4. Lookup Provider| SR
    OR -->|5. Return Endpoint| CC

    %% Data Flow
    GS -->|Temperature, Humidity, CO₂| CC
    WS -->|Weather Conditions| CC
    CC --> PE
    PE -->|Climate Decision| CC

    %% Control Flow
    CC -->|Control Commands| GA
    CC -->|Irrigation Commands| IC

    %% Dashboard Flow
    DB -->|Poll Status| GS
    DB -->|Poll Status| WS
    DB -->|Poll Status| CC
    DB -->|Poll Status| GA
    DB -->|Poll Status| IC
```

## Monitoring Data Flow

```mermaid
flowchart LR
    subgraph Sensors
        GS[Greenhouse Sensors]
        WS[Weather Station]
    end

    subgraph Data
        PC[PlantConditionsDto<br/>• temperature<br/>• humidity<br/>• co2Level]
        WD[WeatherDataDto<br/>• temperature<br/>• humidity<br/>• condition<br/>• windSpeed]
    end

    subgraph Consumer
        CC[Climate Controller]
    end

    GS -->|GET /api/conditions| PC
    WS -->|GET /api/weather| WD
    PC --> CC
    WD --> CC
```

## Control Decision Flow

```mermaid
flowchart TD
    subgraph Input ["Input Data"]
        PC[Plant Conditions]
        WD[Weather Data]
    end

    subgraph Analysis ["Analysis"]
        PE[Predictive Engine]
        TH{Temperature<br/>18-28°C?}
        HU{Humidity<br/>50-80%?}
        CO{CO₂<br/>400-1200 ppm?}
    end

    subgraph Decisions ["Climate Decisions"]
        D1[🌀 FAN Control]
        D2[💨 HUMIDIFIER Control]
        D3[🔥 HEATER Control]
        D4[💧 IRRIGATION Control]
    end

    subgraph Output ["Commands"]
        GA[Greenhouse Actuators]
        IC[Irrigation Controller]
    end

    PC --> PE
    WD --> PE
    PE --> TH
    PE --> HU
    PE --> CO

    TH -->|Too Hot| D1
    TH -->|Too Cold| D3
    HU -->|Too Dry| D2
    HU -->|Too Dry| D4
    CO -->|Too High| D1

    D1 --> GA
    D2 --> GA
    D3 --> GA
    D4 --> IC
```

## Energy Saving Recommendation Flow

```mermaid
flowchart LR
    subgraph Conditions
        IN[Inside: 28°C]
        OUT[Outside: 18°C]
    end

    subgraph Analysis
        CMP{Outside<br/>Cooler?}
        REC[Generate<br/>Recommendation]
    end

    subgraph Recommendation
        R[USE_NATURAL_VENTILATION<br/>~30% savings<br/>Use fans instead of AC]
    end

    IN --> CMP
    OUT --> CMP
    CMP -->|Yes| REC
    REC --> R
```

## Service Registration & Discovery

```mermaid
sequenceDiagram
    participant GS as Greenhouse Sensors
    participant SR as Service Registry
    participant OR as Orchestrator
    participant AZ as Authorization
    participant CC as Climate Controller

    Note over GS,CC: Startup Phase
    GS->>SR: Register(getPlantConditions)
    SR-->>GS: OK (serviceId)
    
    Note over GS,CC: Runtime Phase
    CC->>OR: Orchestrate(getPlantConditions)
    OR->>AZ: CheckAuthorization(climatecontroller → getPlantConditions)
    AZ-->>OR: Authorized ✓
    OR->>SR: LookupProvider(getPlantConditions)
    SR-->>OR: greenhouse-sensors:8301
    OR-->>CC: OrchestrationResult(endpoint, authInfo)
    CC->>GS: GET /api/conditions
    GS-->>CC: PlantConditionsDto
```

## Data Types Summary

| DTO | Fields | Source |
|-----|--------|--------|
| `PlantConditionsDto` | temperature, humidity, co2Level, timestamp | greenhouse-sensors |
| `WeatherDataDto` | temperature, humidity, condition, windSpeed, timestamp | weather-station |
| `ClimateDecisionDto` | actions[], reasoning, confidence, timestamp | climate-controller |
| `ActuatorCommandDto` | actuatorType, command, level | climate-controller → actuators |
| `IrrigationCommandDto` | command, durationSeconds | climate-controller → irrigation |
| `EnergySavingRecommendationDto` | type, reason, savings, actions[], validUntil | climate-controller |
