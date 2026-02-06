using GreenhouseDashboard.Configuration;
using GreenhouseDashboard.Services;
using GreenhouseDashboard.Components;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// Configure Services
// ============================================================================

// Add Blazor services
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Configure options from appsettings
builder.Services.Configure<GreenhouseServicesConfig>(
    builder.Configuration.GetSection("GreenhouseServices"));
builder.Services.Configure<DashboardConfig>(
    builder.Configuration.GetSection("Dashboard"));
builder.Services.Configure<CertificateConfig>(
    builder.Configuration.GetSection("Certificate"));

// Register API client and data aggregation service
builder.Services.AddSingleton<GreenhouseApiClient>();
builder.Services.AddSingleton<DataAggregationService>();

var app = builder.Build();

// ============================================================================
// Configure Pipeline
// ============================================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// ============================================================================
// Start Application
// ============================================================================

var logger = app.Services.GetRequiredService<ILogger<Program>>();
var config = builder.Configuration.GetSection("GreenhouseServices").Get<GreenhouseServicesConfig>();

logger.LogInformation("Starting Smart Greenhouse Dashboard");
logger.LogInformation("Authentication Mode: {Mode}", config?.AuthenticationMode ?? "Unknown");
logger.LogInformation("SSL Enabled: {Ssl}", config?.UseSsl ?? false);

app.Run();
