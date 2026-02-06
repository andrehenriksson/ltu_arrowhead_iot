using Arrowhead.Provider;
using Arrowhead.Provider.Extensions;
using Greenhouse.Common.Constants;
using Greenhouse.Common.Dto;
using IrrigationController.Services;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// Configure Arrowhead Provider
// ============================================================================
builder.ConfigureArrowheadProvider();

// ============================================================================
// Register Business Services
// ============================================================================
builder.Services.AddSingleton<PumpController>();

// ============================================================================
// Register Arrowhead Service Definitions
// ============================================================================
builder.Services.AddArrowheadProviderServices(services =>
{
    // getIrrigationStatus service
    services.AddService(GreenhouseConstants.GetIrrigationStatusService, svc => svc
        .WithVersion(GreenhouseConstants.ServiceVersion)
        .WithBasePath(GreenhouseConstants.IrrigationPath)
        .WithOperation("get-status", "GET", "/"));

    // controlIrrigation service
    services.AddService(GreenhouseConstants.ControlIrrigationService, svc => svc
        .WithVersion(GreenhouseConstants.ServiceVersion)
        .WithBasePath(GreenhouseConstants.IrrigationPath)
        .WithOperation("control", "POST", "/control"));
});

var app = builder.Build();

// ============================================================================
// Use Arrowhead Authentication
// ============================================================================
app.UseArrowheadAuthentication();

// ============================================================================
// API Endpoints
// ============================================================================
var pumpController = app.Services.GetRequiredService<PumpController>();

// GET /api/irrigation - Get irrigation status
app.MapGet(GreenhouseConstants.IrrigationPath, () =>
{
    var status = pumpController.GetStatus();
    return Results.Ok(status);
});

// POST /api/irrigation/control - Control irrigation
app.MapPost($"{GreenhouseConstants.IrrigationPath}/control", (IrrigationCommandDto command) =>
{
    var response = pumpController.ExecuteCommand(command);
    return response.Success ? Results.Ok(response) : Results.BadRequest(response);
});

// POST /api/irrigation/refill - Refill reservoir (for testing)
app.MapPost($"{GreenhouseConstants.IrrigationPath}/refill", (double? level) =>
{
    pumpController.RefillReservoir(level ?? 100);
    return Results.Ok(new { message = "Reservoir refilled", status = pumpController.GetStatus() });
});

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "irrigation-controller" }));

app.Run();
