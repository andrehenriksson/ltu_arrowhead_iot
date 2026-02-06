namespace Arrowhead.Client.Constants;

/// <summary>
/// Constants for Arrowhead v5.2 interface templates, security policies, and protocols.
/// These are generic values that apply to any Arrowhead implementation.
/// </summary>
public static class InterfaceConstants
{
    // ============================================================================
    // Interface Templates (ah5)
    // ============================================================================
    
    /// <summary>
    /// Generic HTTP interface template name.
    /// </summary>
    public const string InterfaceTemplateHttp = "generic_http";
    
    /// <summary>
    /// Generic HTTPS interface template name.
    /// </summary>
    public const string InterfaceTemplateHttps = "generic_https";

    // ============================================================================
    // Security Policies (ah5) - must match InterfacePolicy enum values
    // ============================================================================
    
    /// <summary>
    /// No security policy (insecure, development only).
    /// </summary>
    public const string PolicyNone = "NONE";
    
    /// <summary>
    /// Certificate-based authentication using mTLS.
    /// </summary>
    public const string PolicyCertAuth = "CERT_AUTH";
    
    /// <summary>
    /// Time-limited token authentication.
    /// </summary>
    public const string PolicyTimeLimitedToken = "TIME_LIMITED_TOKEN_AUTH";
    
    /// <summary>
    /// Usage-limited token authentication.
    /// </summary>
    public const string PolicyUsageLimitedToken = "USAGE_LIMITED_TOKEN_AUTH";
    
    /// <summary>
    /// Base64 self-contained token authentication.
    /// </summary>
    public const string PolicyBase64Token = "BASE64_SELF_CONTAINED_TOKEN_AUTH";
    
    /// <summary>
    /// RSA SHA-256 JSON Web Token authentication.
    /// </summary>
    public const string PolicyRsaSha256Jwt = "RSA_SHA256_JSON_WEB_TOKEN_AUTH";
    
    /// <summary>
    /// RSA SHA-512 JSON Web Token authentication.
    /// </summary>
    public const string PolicyRsaSha512Jwt = "RSA_SHA512_JSON_WEB_TOKEN_AUTH";

    // ============================================================================
    // Protocols
    // ============================================================================
    
    /// <summary>
    /// HTTP/1.1 protocol.
    /// </summary>
    public const string ProtocolHttp11 = "HTTP/1.1";
    
    /// <summary>
    /// HTTP/2 protocol.
    /// </summary>
    public const string ProtocolHttp2 = "HTTP/2";
    
    /// <summary>
    /// HTTP protocol string (for interface properties).
    /// </summary>
    public const string ProtocolHttp = "http";
    
    /// <summary>
    /// HTTPS protocol string (for interface properties).
    /// </summary>
    public const string ProtocolHttps = "https";
}

/// <summary>
/// Property keys used in interface properties dictionary.
/// </summary>
public static class InterfaceProperties
{
    /// <summary>
    /// List of addresses where the service is accessible.
    /// </summary>
    public const string AccessAddresses = "accessAddresses";
    
    /// <summary>
    /// Port number for the service.
    /// </summary>
    public const string AccessPort = "accessPort";
    
    /// <summary>
    /// Base path for the service (e.g., "/api/cars").
    /// </summary>
    public const string BasePath = "basePath";
    
    /// <summary>
    /// Operations map with operation names as keys.
    /// </summary>
    public const string Operations = "operations";
}

/// <summary>
/// Orchestration request flags.
/// </summary>
public static class OrchestrationFlags
{
    /// <summary>
    /// Enable matchmaking in orchestration.
    /// </summary>
    public const string Matchmaking = "matchmaking";
    
    /// <summary>
    /// Request only active providers.
    /// </summary>
    public const string OnlyActive = "onlyActive";
    
    /// <summary>
    /// Enable inter-cloud orchestration.
    /// </summary>
    public const string EnableInterCloud = "enableInterCloud";
}
