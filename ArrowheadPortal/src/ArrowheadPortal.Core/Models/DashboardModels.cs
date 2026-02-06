namespace ArrowheadPortal.Core.Models;

/// <summary>
/// Dashboard statistics model
/// </summary>
public class DashboardStats
{
    public int TotalSystems { get; set; }
    public int TotalDevices { get; set; }
    public int TotalServices { get; set; }
    public int TotalPolicies { get; set; }
    public int TotalSubscriptions { get; set; }
    public CoreSystemHealth ServiceRegistry { get; set; } = new();
    public CoreSystemHealth ConsumerAuthorization { get; set; } = new();
    public CoreSystemHealth DynamicOrchestration { get; set; } = new();
}

/// <summary>
/// Health status for a core system
/// </summary>
public class CoreSystemHealth
{
    public string Name { get; set; } = string.Empty;
    public bool IsHealthy { get; set; }
    public string Url { get; set; } = string.Empty;
    public DateTime LastChecked { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Recent activity item
/// </summary>
public class RecentActivity
{
    public string Type { get; set; } = string.Empty; // System, Service, Device, Policy
    public string Action { get; set; } = string.Empty; // Registered, Updated, Removed
    public string Name { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Icon => Type switch
    {
        "System" => "dns",
        "Service" => "cloud",
        "Device" => "devices",
        "Policy" => "security",
        _ => "info"
    };
    public string Color => Action switch
    {
        "Registered" => "Success",
        "Updated" => "Info",
        "Removed" => "Error",
        _ => "Default"
    };
}
