using Arrowhead.Provider;
using Arrowhead.Provider.Extensions;
using Greenhouse.Common.Constants;
using Greenhouse.Common.Dto;
using GreenhouseSensors.Services;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// Configure Arrowhead Provider
// ============================================================================
builder.ConfigureArrowheadProvider();

// ============================================================================
// Register Business Services
// ============================================================================
builder.Services.AddSingleton<SensorSimulator>();

// ============================================================================
// Register Arrowhead Service Definitions
// ============================================================================
builder.Services.AddArrowheadProviderServices(services =>
{
    // getPlantConditions service
    services.AddService(GreenhouseConstants.GetPlantConditionsService, svc => svc
        .WithVersion(GreenhouseConstants.ServiceVersion)
        .WithBasePath(GreenhouseConstants.PlantConditionsPath)
        .WithOperation("get-current", "GET", "/")
        .WithMetadata("unit-temperature", "celsius")
        .WithMetadata("unit-humidity", "percent")
        .WithMetadata("unit-co2", "ppm"));
});

var app = builder.Build();

// ============================================================================
// Use Arrowhead Authentication
// ============================================================================
app.UseArrowheadAuthentication();

// ============================================================================
// API Endpoints
// ============================================================================
var sensorSimulator = app.Services.GetRequiredService<SensorSimulator>();

// GET /api/conditions - Get current plant conditions
app.MapGet(GreenhouseConstants.PlantConditionsPath, () =>
{
    var conditions = sensorSimulator.GetCurrentConditions();
    return Results.Ok(conditions);
});

// POST /api/conditions/simulate - Set test conditions (for demo/testing)
app.MapPost($"{GreenhouseConstants.PlantConditionsPath}/simulate", (PlantConditionsDto testConditions) =>
{
    sensorSimulator.SetConditions(
        temperature: testConditions.Temperature,
        humidity: testConditions.Humidity,
        co2: testConditions.Co2Level);
    return Results.Ok(new { message = "Test conditions applied" });
});

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "greenhouse-sensors" }));

app.Run();
