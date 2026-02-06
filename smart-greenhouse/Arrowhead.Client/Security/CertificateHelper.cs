using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using Arrowhead.Client.Settings;
using Microsoft.Extensions.Logging;

namespace Arrowhead.Client.Security;

/// <summary>
/// Factory for creating HttpClientHandler instances configured with mTLS certificates.
/// </summary>
public static class CertificateHelper
{
    /// <summary>
    /// Creates an HttpClientHandler configured for mutual TLS authentication.
    /// </summary>
    /// <param name="certSettings">Certificate settings containing keystore and truststore paths.</param>
    /// <param name="logger">Optional logger for diagnostic messages.</param>
    /// <returns>HttpClientHandler configured for mTLS.</returns>
    public static HttpClientHandler CreateMtlsHandler(
        CertificateSettings certSettings,
        ILogger? logger = null)
    {
        var handler = new HttpClientHandler();

        // Load client certificate (for authentication)
        if (!string.IsNullOrEmpty(certSettings.KeyStorePath))
        {
            var clientCert = X509CertificateLoader.LoadPkcs12FromFile(
                certSettings.KeyStorePath,
                certSettings.KeyStorePassword);

            handler.ClientCertificates.Add(clientCert);
            logger?.LogInformation("Loaded client certificate: {Subject}", clientCert.Subject);
        }

        // Load trusted certificates from truststore
        if (!string.IsNullOrEmpty(certSettings.TrustStorePath))
        {
            var trustStore = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                certSettings.TrustStorePath,
                certSettings.TrustStorePassword);

            logger?.LogInformation("Loaded {Count} certificate(s) from truststore", trustStore.Count);

            // Custom server certificate validation using the truststore
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) =>
            {
                // If no SSL errors, we're good
                if (sslPolicyErrors == SslPolicyErrors.None)
                    return true;

                if (cert == null)
                {
                    logger?.LogWarning("Server certificate is null");
                    return false;
                }

                logger?.LogDebug("Validating server certificate: {Subject}, Errors: {Errors}", 
                    cert.Subject, sslPolicyErrors);

                // Check if the server certificate is directly in our truststore
                foreach (var trustedCert in trustStore)
                {
                    if (cert.Thumbprint == trustedCert.Thumbprint)
                    {
                        logger?.LogDebug("Server certificate directly trusted");
                        return true;
                    }
                }

                // Build chain with custom trust anchors
                using var customChain = new X509Chain();
                customChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                customChain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
                
                foreach (var trustedCert in trustStore)
                {
                    customChain.ChainPolicy.ExtraStore.Add(trustedCert);
                }

                var chainBuilt = customChain.Build(new X509Certificate2(cert));
                
                logger?.LogDebug("Chain built: {Result}, Chain length: {Length}", 
                    chainBuilt, customChain.ChainElements.Count);

                // Check if ANY certificate in the chain is in our truststore
                foreach (var chainElement in customChain.ChainElements)
                {
                    foreach (var trustedCert in trustStore)
                    {
                        if (chainElement.Certificate.Thumbprint == trustedCert.Thumbprint)
                        {
                            logger?.LogDebug("Server certificate chain validated - trusted cert found: {Subject}", 
                                trustedCert.Subject);
                            return true;
                        }
                    }
                }

                // Log why validation failed
                foreach (var status in customChain.ChainStatus)
                {
                    logger?.LogWarning("Chain status: {Status} - {Info}", 
                        status.Status, status.StatusInformation);
                }

                logger?.LogWarning("Server certificate validation failed: {Errors}", sslPolicyErrors);
                return false;
            };
        }

        return handler;
    }

    /// <summary>
    /// Gets the public key from the client certificate in Base64 format.
    /// Used for Arrowhead system authentication info.
    /// </summary>
    /// <param name="certSettings">Certificate settings.</param>
    /// <returns>Base64 encoded public key, or null if no certificate.</returns>
    public static string? GetPublicKeyBase64(CertificateSettings certSettings)
    {
        if (string.IsNullOrEmpty(certSettings.KeyStorePath))
            return null;

        var cert = X509CertificateLoader.LoadPkcs12FromFile(
            certSettings.KeyStorePath,
            certSettings.KeyStorePassword);

        return Convert.ToBase64String(cert.GetPublicKey());
    }

    /// <summary>
    /// Extracts the common name (CN) from a certificate's subject.
    /// </summary>
    /// <param name="certificate">X509 certificate.</param>
    /// <returns>Common name or null if not found.</returns>
    public static string? GetCommonName(X509Certificate2 certificate)
    {
        var subject = certificate.Subject;
        var parts = subject.Split(',');
        
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (trimmed.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Substring(3);
            }
        }
        
        return null;
    }
}
