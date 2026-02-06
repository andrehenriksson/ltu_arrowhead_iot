using Arrowhead.Client.Settings;
using ArrowheadPortal.Core.Models;
using Microsoft.Extensions.Options;

namespace ArrowheadPortal.Core.Services;

/// <summary>
/// Service for dashboard data
/// </summary>
public class DashboardService
{
    private readonly ArrowheadManagementService _mgmtService;
    private readonly ArrowheadSettings _settings;

    public DashboardService(
        ArrowheadManagementService mgmtService,
        IOptions<ArrowheadSettings> settings)
    {
        _mgmtService = mgmtService;
        _settings = settings.Value;
    }

    public async Task<DashboardStats> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var stats = new DashboardStats();

        // Check health of all core systems
        var protocol = _settings.SslEnabled ? "https" : "http";
        
        stats.ServiceRegistry = new CoreSystemHealth
        {
            Name = "Service Registry",
            Url = $"{protocol}://{_settings.ServiceRegistryAddress}:{_settings.ServiceRegistryPort}",
            LastChecked = DateTime.UtcNow,
            IsHealthy = false
        };
        
        stats.ConsumerAuthorization = new CoreSystemHealth
        {
            Name = "Consumer Authorization",
            Url = $"{protocol}://{_settings.AuthorizationAddress}:{_settings.AuthorizationPort}",
            LastChecked = DateTime.UtcNow,
            IsHealthy = false
        };
        
        stats.DynamicOrchestration = new CoreSystemHealth
        {
            Name = "Dynamic Orchestration",
            Url = $"{protocol}://{_settings.OrchestratorAddress}:{_settings.OrchestratorPort}",
            LastChecked = DateTime.UtcNow,
            IsHealthy = false
        };

        // Check health in parallel
        var healthTasks = new[]
        {
            _mgmtService.CheckServiceRegistryHealthAsync(),
            _mgmtService.CheckAuthorizationHealthAsync(),
            _mgmtService.CheckOrchestrationHealthAsync()
        };

        try
        {
            var results = await Task.WhenAll(healthTasks);
            stats.ServiceRegistry.IsHealthy = results[0];
            stats.ConsumerAuthorization.IsHealthy = results[1];
            stats.DynamicOrchestration.IsHealthy = results[2];
        }
        catch
        {
            // Ignore - health will remain false
        }

        // Get counts if Service Registry is healthy
        if (stats.ServiceRegistry.IsHealthy)
        {
            try
            {
                var systemsTask = _mgmtService.QuerySystemsAsync();
                var devicesTask = _mgmtService.QueryDevicesAsync();
                var servicesTask = _mgmtService.QueryServicesAsync();

                await Task.WhenAll(systemsTask, devicesTask, servicesTask);

                stats.TotalSystems = systemsTask.Result.Systems.Count;
                stats.TotalDevices = devicesTask.Result.Devices.Count;
                stats.TotalServices = servicesTask.Result.ServiceInstances.Count;
            }
            catch
            {
                // Counts remain 0
            }
        }

        return stats;
    }
}
