namespace Arrowhead.Client.Settings;

/// <summary>
/// Device settings for Arrowhead v5.2 entity hierarchy.
/// A device is the physical machine hosting one or more systems.
/// Bind to configuration section "Device".
/// </summary>
public class DeviceSettings
{
    /// <summary>
    /// Name of the device (must be unique within the local cloud).
    /// </summary>
    public string DeviceName { get; set; } = "demo-device";
    
    /// <summary>
    /// Network addresses (hostnames or IPs) where the device is reachable.
    /// </summary>
    public List<string> Addresses { get; set; } = new() { "localhost" };
    
    /// <summary>
    /// Optional metadata associated with the device.
    /// </summary>
    public Dictionary<string, object>? Metadata { get; set; }
}
