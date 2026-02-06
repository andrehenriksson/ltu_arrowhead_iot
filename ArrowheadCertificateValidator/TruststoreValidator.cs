using System.Security.Cryptography.X509Certificates;

namespace ArrowheadCertificateValidator;

/// <summary>
/// Loads and validates certificates against a truststore.
/// </summary>
public class TruststoreValidator
{
    private readonly X509Certificate2Collection _trustedCertificates;
    private readonly string? _expectedCloud;

    /// <summary>
    /// Creates a new TruststoreValidator with certificates from a PKCS12 truststore.
    /// </summary>
    /// <param name="truststorePath">Path to the .p12 truststore file.</param>
    /// <param name="password">Password for the truststore.</param>
    /// <param name="expectedCloud">Optional cloud name that all certificates must match.</param>
    public TruststoreValidator(string truststorePath, string password, string? expectedCloud = null)
    {
        _expectedCloud = expectedCloud;
        _trustedCertificates = new X509Certificate2Collection();
        
        LoadTruststore(truststorePath, password);
    }

    /// <summary>
    /// Creates a new TruststoreValidator with a collection of trusted certificates.
    /// </summary>
    public TruststoreValidator(X509Certificate2Collection trustedCertificates, string? expectedCloud = null)
    {
        _trustedCertificates = trustedCertificates;
        _expectedCloud = expectedCloud;
    }

    private void LoadTruststore(string path, string password)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Truststore not found: {path}");
        }

        // Load PKCS12 file
        var store = new X509Certificate2Collection();
        store.Import(path, password, X509KeyStorageFlags.MachineKeySet);
        
        foreach (var cert in store)
        {
            _trustedCertificates.Add(cert);
            Console.WriteLine($"  Loaded trusted certificate: {cert.Subject}");
        }
    }

    /// <summary>
    /// Gets the number of certificates in the truststore.
    /// </summary>
    public int TrustedCertificateCount => _trustedCertificates.Count;

    /// <summary>
    /// Validates a certificate against Arrowhead requirements and the truststore.
    /// </summary>
    public ValidationResult Validate(X509Certificate2 certificate)
    {
        return ArrowheadCertificateValidator.ValidateWithTruststore(
            certificate, 
            _trustedCertificates, 
            _expectedCloud);
    }

    /// <summary>
    /// Validates a certificate loaded from a file.
    /// </summary>
    public ValidationResult ValidateFromFile(string certificatePath, string? password = null)
    {
        X509Certificate2 cert;
        
        string ext = Path.GetExtension(certificatePath).ToLowerInvariant();
        if (ext == ".p12" || ext == ".pfx")
        {
            cert = new X509Certificate2(certificatePath, password ?? "", 
                X509KeyStorageFlags.MachineKeySet);
        }
        else
        {
            cert = new X509Certificate2(certificatePath);
        }

        return Validate(cert);
    }

    /// <summary>
    /// Lists all certificates in the truststore with their Arrowhead details.
    /// </summary>
    public void ListTrustedCertificates()
    {
        Console.WriteLine($"\nTruststore contains {_trustedCertificates.Count} certificate(s):\n");

        int i = 1;
        foreach (var cert in _trustedCertificates)
        {
            var result = ArrowheadCertificateValidator.Validate(cert);
            
            Console.WriteLine($"[{i}] {cert.Subject}");
            Console.WriteLine($"    Thumbprint: {cert.Thumbprint}");
            Console.WriteLine($"    Valid:      {cert.NotBefore:yyyy-MM-dd} to {cert.NotAfter:yyyy-MM-dd}");
            
            if (result.IsValid)
            {
                Console.WriteLine($"    Arrowhead:  {result.SystemName}.{result.CloudName}.{result.OrganizationName}");
                Console.WriteLine($"    Type:       {result.IdentityType}");
            }
            else
            {
                Console.WriteLine($"    Arrowhead:  Not a valid Arrowhead certificate");
            }
            Console.WriteLine();
            i++;
        }
    }

    /// <summary>
    /// Extracts the cloud name from the truststore's CA certificate.
    /// </summary>
    public string? GetCloudName()
    {
        foreach (var cert in _trustedCertificates)
        {
            var result = ArrowheadCertificateValidator.Validate(cert);
            if (!string.IsNullOrEmpty(result.CloudName))
            {
                return result.CloudName;
            }
        }
        return null;
    }
}
