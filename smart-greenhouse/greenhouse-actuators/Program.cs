using Arrowhead.Provider;
using Arrowhead.Provider.Extensions;
using Greenhouse.Common.Constants;
using Greenhouse.Common.Dto;
using GreenhouseActuators.Services;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// Configure Arrowhead Provider
// ============================================================================
builder.ConfigureArrowheadProvider();

// ============================================================================
// Register Business Services
// ============================================================================
builder.Services.AddSingleton<ActuatorController>();

// ============================================================================
// Register Arrowhead Service Definitions
// ============================================================================
builder.Services.AddArrowheadProviderServices(services =>
{
    // getActuatorStatus service
    services.AddService(GreenhouseConstants.GetActuatorStatusService, svc => svc
        .WithVersion(GreenhouseConstants.ServiceVersion)
        .WithBasePath(GreenhouseConstants.ActuatorPath)
        .WithOperation("get-all", "GET", "/")
        .WithOperation("get-by-type", "GET", "/{type}"));

    // controlActuator service
    services.AddService(GreenhouseConstants.ControlActuatorService, svc => svc
        .WithVersion(GreenhouseConstants.ServiceVersion)
        .WithBasePath(GreenhouseConstants.ActuatorPath)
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
var actuatorController = app.Services.GetRequiredService<ActuatorController>();

// GET /api/actuator - Get status of all actuators
app.MapGet(GreenhouseConstants.ActuatorPath, () =>
{
    var statuses = actuatorController.GetAllStatus();
    return Results.Ok(statuses);
});

// GET /api/actuator/{type} - Get status of specific actuator
app.MapGet($"{GreenhouseConstants.ActuatorPath}/{{type}}", (string type) =>
{
    var status = actuatorController.GetStatus(type);
    return status != null ? Results.Ok(status) : Results.NotFound();
});

// POST /api/actuator/control - Control an actuator
app.MapPost($"{GreenhouseConstants.ActuatorPath}/control", (ActuatorCommandDto command) =>
{
    var response = actuatorController.ExecuteCommand(command);
    return response.Success ? Results.Ok(response) : Results.BadRequest(response);
});

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "greenhouse-actuators" }));

app.Run();
