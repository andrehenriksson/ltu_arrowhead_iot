namespace Greenhouse.Common.Constants;

/// <summary>
/// Service definitions and constants for the Smart Greenhouse system.
/// </summary>
public static class GreenhouseConstants
{
    // ============================================================================
    // Service Definitions - Plant Chamber (Cloud A)
    // ============================================================================
    
    /// <summary>
    /// Service for reading plant conditions (temperature, humidity, CO2).
    /// Provider: greenhouse-sensors
    /// </summary>
    public const string GetPlantConditionsService = "getPlantConditions";
    
    /// <summary>
    /// Service for getting actuator status (fans, humidifier).
    /// Provider: greenhouse-actuators
    /// </summary>
    public const string GetActuatorStatusService = "getActuatorStatus";
    
    /// <summary>
    /// Service for controlling actuators (fans, humidifier).
    /// Provider: greenhouse-actuators (receives commands from climate-controller)
    /// </summary>
    public const string ControlActuatorService = "controlActuator";

    // ============================================================================
    // Service Definitions - Climate Controller Room (Cloud B)
    // ============================================================================
    
    /// <summary>
    /// Service for reading external weather data.
    /// Provider: weather-station
    /// </summary>
    public const string GetWeatherDataService = "getWeatherData";
    
    /// <summary>
    /// Service for getting irrigation status.
    /// Provider: irrigation-controller
    /// </summary>
    public const string GetIrrigationStatusService = "getIrrigationStatus";
    
    /// <summary>
    /// Service for controlling irrigation (water pump).
    /// Provider: irrigation-controller
    /// </summary>
    public const string ControlIrrigationService = "controlIrrigation";
    
    /// <summary>
    /// Service for getting energy-saving recommendations.
    /// Provider: climate-controller
    /// </summary>
    public const string GetEnergySavingRecommendationService = "getEnergySavingRecommendation";

    // ============================================================================
    // API Paths
    // ============================================================================
    
    public const string PlantConditionsPath = "/api/conditions";
    public const string ActuatorPath = "/api/actuator";
    public const string WeatherPath = "/api/weather";
    public const string IrrigationPath = "/api/irrigation";
    public const string EnergySavingPath = "/api/energy";

    // ============================================================================
    // Service Version
    // ============================================================================
    
    public const string ServiceVersion = "1.0.0";

    // ============================================================================
    // Actuator Types
    // ============================================================================
    
    public const string ActuatorTypeFan = "FAN";
    public const string ActuatorTypeHumidifier = "HUMIDIFIER";
    public const string ActuatorTypeHeater = "HEATER";

    // ============================================================================
    // Command Types
    // ============================================================================
    
    public const string CommandStart = "START";
    public const string CommandStop = "STOP";
    public const string CommandSetLevel = "SET_LEVEL";

    // ============================================================================
    // Thresholds (default values for decision making)
    // ============================================================================
    
    public const double DefaultMinTemperature = 18.0;  // °C
    public const double DefaultMaxTemperature = 28.0;  // °C
    public const double DefaultMinHumidity = 50.0;     // %
    public const double DefaultMaxHumidity = 80.0;     // %
    public const double DefaultMinCo2 = 400.0;         // ppm
    public const double DefaultMaxCo2 = 1200.0;        // ppm
}
