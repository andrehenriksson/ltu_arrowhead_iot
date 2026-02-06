namespace Arrowhead.Client.Settings;

/// <summary>
/// Authentication policy for Arrowhead v5.2.
/// </summary>
public enum AuthenticationPolicy
{
    /// <summary>
    /// No authentication required (insecure, testing only).
    /// </summary>
    None,
    
    /// <summary>
    /// Certificate-based authentication using mTLS.
    /// </summary>
    Certificate,
    
    /// <summary>
    /// Declared authentication using Authorization header (development only).
    /// Format: Bearer SYSTEM//&lt;system-name&gt;
    /// </summary>
    Declared,
    
    /// <summary>
    /// Token-based authentication via Authentication core service.
    /// </summary>
    Outsourced
}

/// <summary>
/// Configuration settings for connecting to Arrowhead v5.2 core systems.
/// Bind to configuration section "Arrowhead".
/// </summary>
public class ArrowheadSettings
{
    /// <summary>
    /// Address of the Service Registry core system.
    /// </summary>
    public string ServiceRegistryAddress { get; set; } = "localhost";
    
    /// <summary>
    /// Port of the Service Registry core system.
    /// </summary>
    public int ServiceRegistryPort { get; set; } = 8443;
    
    /// <summary>
    /// Address of the Orchestrator core system.
    /// </summary>
    public string OrchestratorAddress { get; set; } = "localhost";
    
    /// <summary>
    /// Port of the Orchestrator core system.
    /// </summary>
    public int OrchestratorPort { get; set; } = 8441;
    
    /// <summary>
    /// Address of the Authorization core system.
    /// </summary>
    public string AuthorizationAddress { get; set; } = "localhost";
    
    /// <summary>
    /// Port of the Authorization core system.
    /// </summary>
    public int AuthorizationPort { get; set; } = 8445;
    
    /// <summary>
    /// Whether SSL/TLS is enabled for communication with core systems.
    /// </summary>
    public bool SslEnabled { get; set; } = false;
    
    /// <summary>
    /// Orchestration type: "SimpleStore" or "Dynamic".
    /// SimpleStore requires pre-configured mappings, Dynamic does real-time matching.
    /// </summary>
    public string OrchestrationType { get; set; } = "SimpleStore";
    
    /// <summary>
    /// Authentication policy: "None", "Certificate", "Declared", or "Outsourced".
    /// When SslEnabled is false, this typically should be "Declared" or "None".
    /// When SslEnabled is true, this typically should be "Certificate".
    /// </summary>
    public AuthenticationPolicy AuthenticationPolicy { get; set; } = AuthenticationPolicy.Declared;
    
    /// <summary>
    /// List of consumer system names that should be authorized to consume this provider's services.
    /// Used with Simple Store orchestration to create store entries automatically.
    /// </summary>
    public List<string> AuthorizedConsumers { get; set; } = new();
}
