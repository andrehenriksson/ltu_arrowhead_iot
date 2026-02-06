using Greenhouse.Common.Dto;

namespace GreenhouseSensors.Services;

/// <summary>
/// Simulates plant chamber sensors (temperature, humidity, CO2).
/// In a real system, this would interface with actual hardware.
/// </summary>
public class SensorSimulator
{
    private readonly Random _random = new();
    private readonly ILogger<SensorSimulator> _logger;
    
    // Base values that drift over time
    private double _baseTemperature = 23.0;
    private double _baseHumidity = 65.0;
    private double _baseCo2 = 600.0;
    private DateTime _lastUpdate = DateTime.UtcNow;

    public SensorSimulator(ILogger<SensorSimulator> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Get current plant conditions with realistic sensor noise.
    /// </summary>
    public PlantConditionsDto GetCurrentConditions()
    {
        // Simulate gradual drift over time
        var elapsed = (DateTime.UtcNow - _lastUpdate).TotalMinutes;
        if (elapsed > 1)
        {
            _baseTemperature += (_random.NextDouble() - 0.5) * 0.5;
            _baseHumidity += (_random.NextDouble() - 0.5) * 2.0;
            _baseCo2 += (_random.NextDouble() - 0.5) * 20.0;
            
            // Keep within realistic bounds
            _baseTemperature = Math.Clamp(_baseTemperature, 15.0, 35.0);
            _baseHumidity = Math.Clamp(_baseHumidity, 30.0, 95.0);
            _baseCo2 = Math.Clamp(_baseCo2, 300.0, 2000.0);
            
            _lastUpdate = DateTime.UtcNow;
        }

        // Add sensor noise
        var temperature = _baseTemperature + (_random.NextDouble() - 0.5) * 0.2;
        var humidity = _baseHumidity + (_random.NextDouble() - 0.5) * 1.0;
        var co2 = _baseCo2 + (_random.NextDouble() - 0.5) * 10.0;

        var conditions = new PlantConditionsDto(
            Temperature: Math.Round(temperature, 1),
            Humidity: Math.Round(humidity, 1),
            Co2Level: Math.Round(co2, 0),
            Timestamp: DateTime.UtcNow);

        _logger.LogDebug("Sensor reading: Temp={Temp}°C, Humidity={Humidity}%, CO2={Co2}ppm",
            conditions.Temperature, conditions.Humidity, conditions.Co2Level);

        return conditions;
    }

    /// <summary>
    /// Simulate external factors affecting the environment.
    /// Called by actuators to simulate their effect on the environment.
    /// </summary>
    public void ApplyExternalEffect(string effectType, double magnitude)
    {
        switch (effectType.ToUpperInvariant())
        {
            case "COOLING":
                _baseTemperature -= magnitude * 0.5;
                _logger.LogInformation("Applied cooling effect: temperature reduced by {Amount}°C", magnitude * 0.5);
                break;
            case "HEATING":
                _baseTemperature += magnitude * 0.5;
                _logger.LogInformation("Applied heating effect: temperature increased by {Amount}°C", magnitude * 0.5);
                break;
            case "HUMIDIFYING":
                _baseHumidity += magnitude * 2.0;
                _logger.LogInformation("Applied humidifying effect: humidity increased by {Amount}%", magnitude * 2.0);
                break;
            case "VENTILATING":
                _baseHumidity -= magnitude * 1.0;
                _baseCo2 -= magnitude * 50.0;
                _logger.LogInformation("Applied ventilation effect: humidity reduced, CO2 reduced");
                break;
        }
        
        // Clamp to realistic values
        _baseTemperature = Math.Clamp(_baseTemperature, 15.0, 35.0);
        _baseHumidity = Math.Clamp(_baseHumidity, 30.0, 95.0);
        _baseCo2 = Math.Clamp(_baseCo2, 300.0, 2000.0);
    }

    /// <summary>
    /// Force specific conditions (for testing scenarios).
    /// </summary>
    public void SetConditions(double? temperature = null, double? humidity = null, double? co2 = null)
    {
        if (temperature.HasValue) _baseTemperature = temperature.Value;
        if (humidity.HasValue) _baseHumidity = humidity.Value;
        if (co2.HasValue) _baseCo2 = co2.Value;
        
        _logger.LogInformation("Conditions manually set: Temp={Temp}°C, Humidity={Humidity}%, CO2={Co2}ppm",
            _baseTemperature, _baseHumidity, _baseCo2);
    }
}
