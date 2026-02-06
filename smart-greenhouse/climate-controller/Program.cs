using Arrowhead.Consumer;
using Arrowhead.Consumer.Extensions;
using Arrowhead.Provider;
using Arrowhead.Provider.Extensions;
using ClimateController.Services;
using Greenhouse.Common.Constants;
using Greenhouse.Common.Dto;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// Configure Arrowhead Provider (for services we expose)
// ============================================================================
builder.ConfigureArrowheadProvider();

// ============================================================================
// Configure Arrowhead Consumer (for services we consume)
// ============================================================================
builder.Services.AddArrowheadConsumer(builder.Configuration);

// ============================================================================
// Register Business Services
// ============================================================================
builder.Services.AddSingleton<PredictiveEngine>();
builder.Services.AddSingleton<ClimateOrchestrationService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<ClimateOrchestrationService>());

// ============================================================================
// Register Arrowhead Service Definitions (services we provide)
// ============================================================================
builder.Services.AddArrowheadProviderServices(services =>
{
    // getEnergySavingRecommendation service
    services.AddService(GreenhouseConstants.GetEnergySavingRecommendationService, svc => svc
        .WithVersion(GreenhouseConstants.ServiceVersion)
        .WithBasePath(GreenhouseConstants.EnergySavingPath)
        .WithOperation("get-recommendation", "GET", "/"));
});

// ============================================================================
// Configure Logging
// ============================================================================
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.IncludeScopes = false;
    options.TimestampFormat = null;
});

var app = builder.Build();

// ============================================================================
// Use Arrowhead Authentication
// ============================================================================
app.UseArrowheadAuthentication();

// ============================================================================
// API Endpoints
// ============================================================================
var orchestrationService = app.Services.GetRequiredService<ClimateOrchestrationService>();

// GET /api/energy - Get energy saving recommendations
app.MapGet(GreenhouseConstants.EnergySavingPath, () =>
{
    var recommendation = orchestrationService.LatestRecommendation;
    return recommendation != null 
        ? Results.Ok(recommendation) 
        : Results.Ok(new { message = "No recommendations at this time" });
});

// GET /api/status - Get current orchestration status
app.MapGet("/api/status", () =>
{
    return Results.Ok(new
    {
        plantConditions = orchestrationService.LatestPlantConditions,
        weatherData = orchestrationService.LatestWeatherData,
        latestDecision = orchestrationService.LatestDecision,
        recommendation = orchestrationService.LatestRecommendation,
        timestamp = DateTime.UtcNow
    });
});

// POST /api/trigger - Manually trigger orchestration cycle
app.MapPost("/api/trigger", async () =>
{
    await orchestrationService.TriggerOrchestrationAsync();
    return Results.Ok(new { message = "Orchestration cycle triggered" });
});

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "climate-controller" }));

app.Run();
