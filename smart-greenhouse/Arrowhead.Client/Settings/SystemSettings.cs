namespace Arrowhead.Client.Settings;

/// <summary>
/// Represents this application's system in Arrowhead v5.2.
/// A system is a logical service provider or consumer running on a device.
/// Bind to configuration section "System".
/// </summary>
public class SystemSettings
{
    /// <summary>
    /// Name of the system (must be unique within the local cloud).
    /// This name is used for authentication and service registration.
    /// </summary>
    public string SystemName { get; set; } = "demo-system";
    
    /// <summary>
    /// Version of the system (optional).
    /// </summary>
    public string? Version { get; set; } = "1.0.0";
    
    /// <summary>
    /// List of hostnames/IP addresses where this system is accessible.
    /// Port is specified separately and included in interface properties.
    /// </summary>
    public List<string> Addresses { get; set; } = new() { "localhost" };
    
    /// <summary>
    /// Port this system listens on.
    /// </summary>
    public int Port { get; set; } = 8080;
    
    /// <summary>
    /// Optional metadata associated with the system.
    /// </summary>
    public Dictionary<string, object>? Metadata { get; set; }
    
    /// <summary>
    /// Helper to get the primary address (first in list).
    /// </summary>
    public string PrimaryAddress => Addresses.FirstOrDefault() ?? "localhost";
    
    /// <summary>
    /// Helper to get the primary port.
    /// </summary>
    public int PrimaryPort => Port;
}
