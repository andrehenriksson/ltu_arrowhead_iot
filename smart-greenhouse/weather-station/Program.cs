using Arrowhead.Provider;
using Arrowhead.Provider.Extensions;
using Greenhouse.Common.Constants;
using Greenhouse.Common.Dto;
using WeatherStation.Services;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// Configure Arrowhead Provider
// ============================================================================
builder.ConfigureArrowheadProvider();

// ============================================================================
// Register Business Services
// ============================================================================
builder.Services.AddSingleton<WeatherSimulator>();

// ============================================================================
// Register Arrowhead Service Definitions
// ============================================================================
builder.Services.AddArrowheadProviderServices(services =>
{
    // getWeatherData service
    services.AddService(GreenhouseConstants.GetWeatherDataService, svc => svc
        .WithVersion(GreenhouseConstants.ServiceVersion)
        .WithBasePath(GreenhouseConstants.WeatherPath)
        .WithOperation("get-current", "GET", "/")
        .WithMetadata("unit-temperature", "celsius")
        .WithMetadata("unit-windspeed", "m/s")
        .WithMetadata("unit-precipitation", "mm"));
});

var app = builder.Build();

// ============================================================================
// Use Arrowhead Authentication
// ============================================================================
app.UseArrowheadAuthentication();

// ============================================================================
// API Endpoints
// ============================================================================
var weatherSimulator = app.Services.GetRequiredService<WeatherSimulator>();

// GET /api/weather - Get current weather data
app.MapGet(GreenhouseConstants.WeatherPath, () =>
{
    var weather = weatherSimulator.GetCurrentWeather();
    return Results.Ok(weather);
});

// POST /api/weather/simulate - Set test weather (for demo/testing)
app.MapPost($"{GreenhouseConstants.WeatherPath}/simulate", (WeatherDataDto testWeather) =>
{
    weatherSimulator.SetWeather(
        temperature: testWeather.Temperature,
        humidity: testWeather.Humidity,
        windSpeed: testWeather.WindSpeed,
        precipitation: testWeather.Precipitation,
        condition: testWeather.Condition);
    return Results.Ok(new { message = "Test weather applied" });
});

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "weather-station" }));

app.Run();
