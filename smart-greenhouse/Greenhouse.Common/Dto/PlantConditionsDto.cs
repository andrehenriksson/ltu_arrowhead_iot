namespace Greenhouse.Common.Dto;

/// <summary>
/// Plant chamber environmental conditions (sensor data).
/// </summary>
public record PlantConditionsDto(
    double Temperature,     // °C
    double Humidity,        // %
    double Co2Level,        // ppm
    DateTime Timestamp);

/// <summary>
/// Request to get plant conditions with optional zone filter.
/// </summary>
public record PlantConditionsRequestDto(
    string? Zone = null);
