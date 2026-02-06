namespace Greenhouse.Common.Dto;

/// <summary>
/// External weather station data.
/// </summary>
public record WeatherDataDto(
    double Temperature,        // °C (outside)
    double Humidity,           // % (outside)
    double WindSpeed,          // m/s
    double Precipitation,      // mm
    string Condition,          // e.g., "sunny", "cloudy", "rainy"
    DateTime Timestamp);
