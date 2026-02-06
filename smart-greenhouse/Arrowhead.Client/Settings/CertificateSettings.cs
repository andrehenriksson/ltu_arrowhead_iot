namespace Arrowhead.Client.Settings;

/// <summary>
/// SSL/TLS certificate settings for secure communication with Arrowhead core systems.
/// Bind to configuration section "Certificate".
/// </summary>
public class CertificateSettings
{
    /// <summary>
    /// Path to the PKCS12 (.p12) keystore containing the client certificate and private key.
    /// Used for mTLS authentication with Arrowhead core systems.
    /// </summary>
    public string KeyStorePath { get; set; } = string.Empty;

    /// <summary>
    /// Password for the keystore.
    /// </summary>
    public string KeyStorePassword { get; set; } = string.Empty;

    /// <summary>
    /// Path to the PKCS12 (.p12) truststore containing trusted CA certificates.
    /// Used to validate server certificates from Arrowhead core systems.
    /// </summary>
    public string TrustStorePath { get; set; } = string.Empty;

    /// <summary>
    /// Password for the truststore.
    /// </summary>
    public string TrustStorePassword { get; set; } = string.Empty;
}
