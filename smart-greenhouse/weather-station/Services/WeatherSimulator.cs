using Greenhouse.Common.Dto;

namespace WeatherStation.Services;

/// <summary>
/// Simulates an external weather station.
/// In a real system, this would fetch data from a weather API or hardware sensors.
/// </summary>
public class WeatherSimulator
{
    private readonly Random _random = new();
    private readonly ILogger<WeatherSimulator> _logger;
    
    // Base weather values
    private double _baseTemperature = 15.0;
    private double _baseHumidity = 50.0;
    private double _baseWindSpeed = 5.0;
    private double _basePrecipitation = 0.0;
    private string _condition = "partly_cloudy";
    private DateTime _lastUpdate = DateTime.UtcNow;

    private static readonly string[] Conditions = 
    {
        "sunny", "partly_cloudy", "cloudy", "overcast", "light_rain", "rain", "heavy_rain"
    };

    public WeatherSimulator(ILogger<WeatherSimulator> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Get current weather data with realistic variations.
    /// </summary>
    public WeatherDataDto GetCurrentWeather()
    {
        // Simulate gradual weather changes
        var elapsed = (DateTime.UtcNow - _lastUpdate).TotalMinutes;
        if (elapsed > 5)
        {
            _baseTemperature += (_random.NextDouble() - 0.5) * 2.0;
            _baseHumidity += (_random.NextDouble() - 0.5) * 5.0;
            _baseWindSpeed += (_random.NextDouble() - 0.5) * 2.0;
            
            // Random weather condition changes
            if (_random.NextDouble() < 0.1)
            {
                var currentIndex = Array.IndexOf(Conditions, _condition);
                var newIndex = Math.Clamp(currentIndex + (_random.NextDouble() > 0.5 ? 1 : -1), 0, Conditions.Length - 1);
                _condition = Conditions[newIndex];
            }
            
            // Precipitation based on condition
            _basePrecipitation = _condition switch
            {
                "light_rain" => _random.NextDouble() * 2.0,
                "rain" => 2.0 + _random.NextDouble() * 5.0,
                "heavy_rain" => 7.0 + _random.NextDouble() * 10.0,
                _ => 0.0
            };
            
            // Clamp values
            _baseTemperature = Math.Clamp(_baseTemperature, -10.0, 40.0);
            _baseHumidity = Math.Clamp(_baseHumidity, 20.0, 100.0);
            _baseWindSpeed = Math.Clamp(_baseWindSpeed, 0.0, 30.0);
            
            _lastUpdate = DateTime.UtcNow;
        }

        // Add sensor noise
        var weather = new WeatherDataDto(
            Temperature: Math.Round(_baseTemperature + (_random.NextDouble() - 0.5) * 0.5, 1),
            Humidity: Math.Round(_baseHumidity + (_random.NextDouble() - 0.5) * 2.0, 1),
            WindSpeed: Math.Round(_baseWindSpeed + (_random.NextDouble() - 0.5) * 1.0, 1),
            Precipitation: Math.Round(_basePrecipitation, 1),
            Condition: _condition,
            Timestamp: DateTime.UtcNow);

        _logger.LogDebug("Weather reading: Temp={Temp}°C, Humidity={Humidity}%, Wind={Wind}m/s, Condition={Condition}",
            weather.Temperature, weather.Humidity, weather.WindSpeed, weather.Condition);

        return weather;
    }

    /// <summary>
    /// Force specific weather conditions (for testing scenarios).
    /// </summary>
    public void SetWeather(
        double? temperature = null, 
        double? humidity = null, 
        double? windSpeed = null,
        double? precipitation = null,
        string? condition = null)
    {
        if (temperature.HasValue) _baseTemperature = temperature.Value;
        if (humidity.HasValue) _baseHumidity = humidity.Value;
        if (windSpeed.HasValue) _baseWindSpeed = windSpeed.Value;
        if (precipitation.HasValue) _basePrecipitation = precipitation.Value;
        if (condition != null) _condition = condition;
        
        _logger.LogInformation("Weather manually set: Temp={Temp}°C, Condition={Condition}",
            _baseTemperature, _condition);
    }
}
