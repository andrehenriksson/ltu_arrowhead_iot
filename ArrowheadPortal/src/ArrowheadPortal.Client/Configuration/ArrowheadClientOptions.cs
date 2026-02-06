namespace ArrowheadPortal.Client.Configuration;

/// <summary>
/// Configuration options for Arrowhead 5.2 client
/// </summary>
public class ArrowheadClientOptions
{
    public const string SectionName = "Arrowhead";

    /// <summary>
    /// Service Registry configuration
    /// </summary>
    public ServiceRegistryOptions ServiceRegistry { get; set; } = new();

    /// <summary>
    /// Consumer Authorization configuration
    /// </summary>
    public ConsumerAuthorizationOptions ConsumerAuthorization { get; set; } = new();

    /// <summary>
    /// Dynamic Service Orchestration configuration
    /// </summary>
    public DynamicOrchestrationOptions DynamicOrchestration { get; set; } = new();

    /// <summary>
    /// Portal system configuration
    /// </summary>
    public PortalOptions Portal { get; set; } = new();

    /// <summary>
    /// Certificate configuration
    /// </summary>
    public CertificateOptions? Certificate { get; set; }
}

public class ServiceRegistryOptions
{
    public string BaseUrl { get; set; } = "https://localhost:8443";
    public string BasePath { get; set; } = "/serviceregistry";
}

public class ConsumerAuthorizationOptions
{
    public string BaseUrl { get; set; } = "https://localhost:8445";
    public string BasePath { get; set; } = "/consumerauthorization";
}

public class DynamicOrchestrationOptions
{
    public string BaseUrl { get; set; } = "https://localhost:8446";
    public string BasePath { get; set; } = "/serviceorchestration";
}

public class PortalOptions
{
    public string SystemName { get; set; } = "management-portal";
    public string AuthenticationMode { get; set; } = "declared";
}

public class CertificateOptions
{
    public string? Path { get; set; }
    public string? Password { get; set; }
}
