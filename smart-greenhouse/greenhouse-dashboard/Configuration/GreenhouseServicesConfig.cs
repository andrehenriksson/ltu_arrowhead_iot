namespace GreenhouseDashboard.Configuration;

/// <summary>
/// Configuration for connecting to greenhouse services.
/// </summary>
public class GreenhouseServicesConfig
{
    public string SensorsAddress { get; set; } = "localhost";
    public int SensorsPort { get; set; } = 8301;
    
    public string WeatherStationAddress { get; set; } = "localhost";
    public int WeatherStationPort { get; set; } = 8302;
    
    public string ClimateControllerAddress { get; set; } = "localhost";
    public int ClimateControllerPort { get; set; } = 8401;
    
    public string IrrigationControllerAddress { get; set; } = "localhost";
    public int IrrigationControllerPort { get; set; } = 8501;
    
    public string ActuatorsAddress { get; set; } = "localhost";
    public int ActuatorsPort { get; set; } = 8502;
    
    public bool UseSsl { get; set; } = false;
    
    /// <summary>
    /// Authentication mode: "Declared" or "Certificate"
    /// </summary>
    public string AuthenticationMode { get; set; } = "Declared";
    
    /// <summary>
    /// System name for declared authentication.
    /// </summary>
    public string DeclaredSystemName { get; set; } = "greenhouse-dashboard";
    
    public string GetSensorsBaseUrl() => $"{(UseSsl ? "https" : "http")}://{SensorsAddress}:{SensorsPort}";
    public string GetWeatherStationBaseUrl() => $"{(UseSsl ? "https" : "http")}://{WeatherStationAddress}:{WeatherStationPort}";
    public string GetClimateControllerBaseUrl() => $"{(UseSsl ? "https" : "http")}://{ClimateControllerAddress}:{ClimateControllerPort}";
    public string GetIrrigationControllerBaseUrl() => $"{(UseSsl ? "https" : "http")}://{IrrigationControllerAddress}:{IrrigationControllerPort}";
    public string GetActuatorsBaseUrl() => $"{(UseSsl ? "https" : "http")}://{ActuatorsAddress}:{ActuatorsPort}";
}

/// <summary>
/// Dashboard-specific configuration.
/// </summary>
public class DashboardConfig
{
    public int RefreshIntervalSeconds { get; set; } = 5;
    public int HistoryRetentionMinutes { get; set; } = 60;
}

/// <summary>
/// Certificate configuration for SSL/TLS.
/// </summary>
public class CertificateConfig
{
    public string KeyStorePath { get; set; } = "";
    public string KeyStorePassword { get; set; } = "";
    public string TrustStorePath { get; set; } = "";
    public string TrustStorePassword { get; set; } = "";
}
