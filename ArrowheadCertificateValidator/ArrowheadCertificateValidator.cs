using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace ArrowheadCertificateValidator;

/// <summary>
/// Validates X.509 certificates according to Eclipse Arrowhead 5.x requirements.
/// </summary>
public static class ArrowheadCertificateValidator
{
    /// <summary>
    /// OID for DN Qualifier (2.5.4.46) used to identify SYSTEM vs CLOUD certificates.
    /// </summary>
    private const string DnQualifierOid = "2.5.4.46";
    
    /// <summary>
    /// Hex-encoded value indicating SYSTEM type certificate.
    /// </summary>
    private const string SystemDnQualifierValue = "7379"; // "sy" in hex (for "system")
    
    /// <summary>
    /// Expected number of parts in the Common Name for SYSTEM certificates.
    /// Format: system.cloud.organization.suffix1.suffix2
    /// Default: system.cloud.organization.arrowhead.eu
    /// NOTE: Arrowhead only validates the COUNT of parts (5), not the actual suffix values!
    /// You can use any domain suffix like: mycompany.com, private.local, etc.
    /// </summary>
    private const int SystemCertCnLength = 5;
    
    /// <summary>
    /// Expected number of parts in the Common Name for CLOUD certificates.
    /// Format: cloud.organization.suffix1.suffix2
    /// </summary>
    private const int CloudCertCnLength = 4;

    /// <summary>
    /// Validates a certificate against Arrowhead requirements.
    /// </summary>
    /// <param name="certificate">The X.509 certificate to validate.</param>
    /// <param name="expectedCloud">Optional cloud name to match against.</param>
    /// <returns>Validation result with details.</returns>
    public static ValidationResult Validate(X509Certificate2 certificate, string? expectedCloud = null)
    {
        var result = new ValidationResult
        {
            Subject = certificate.Subject
        };

        // Extract Common Name
        string? commonName = ExtractCommonName(certificate);
        result.CommonName = commonName;

        if (string.IsNullOrEmpty(commonName))
        {
            result.Errors.Add("Certificate does not contain a Common Name (CN)");
            return result;
        }

        // Parse CN into parts
        string[] parts = commonName.Split('.');

        // Arrowhead validates ONLY the count, not the suffix content
        // System certs need 5 parts, Cloud certs need 4 parts
        if (parts.Length != SystemCertCnLength && parts.Length != CloudCertCnLength)
        {
            result.Errors.Add(
                $"Common Name must have exactly {SystemCertCnLength} parts (system) or {CloudCertCnLength} parts (cloud). " +
                $"Found {parts.Length} parts. Format: <system>.<cloud>.<organization>.<suffix1>.<suffix2>");
            return result;
        }

        bool isSystemCert = parts.Length == SystemCertCnLength;
        
        if (isSystemCert)
        {
            result.SystemName = parts[0];
            result.CloudName = parts[1];
            result.OrganizationName = parts[2];
            result.DomainSuffix = $"{parts[3]}.{parts[4]}";
        }
        else
        {
            // Cloud certificate (4 parts)
            result.SystemName = null;
            result.CloudName = parts[0];
            result.OrganizationName = parts[1];
            result.DomainSuffix = $"{parts[2]}.{parts[3]}";
        }

        // NOTE: Arrowhead does NOT validate that suffix is "arrowhead.eu"
        // Any domain suffix is valid as long as the part count is correct

        // Validate system name (only for system certs)
        if (isSystemCert && !IsValidName(result.SystemName!))
        {
            result.Errors.Add($"System name contains invalid characters: '{result.SystemName}'");
        }

        // Validate cloud name
        if (!IsValidName(result.CloudName!))
        {
            result.Errors.Add($"Cloud name contains invalid characters: '{result.CloudName}'");
        }

        // Validate organization name
        if (!IsValidName(result.OrganizationName!))
        {
            result.Errors.Add($"Organization name contains invalid characters: '{result.OrganizationName}'");
        }

        // Check cloud matching if expected cloud is provided
        if (!string.IsNullOrEmpty(expectedCloud) && 
            !result.CloudName!.Equals(expectedCloud, StringComparison.OrdinalIgnoreCase))
        {
            result.Errors.Add(
                $"Cloud name mismatch: expected '{expectedCloud}', " +
                $"found '{result.CloudName}'");
        }

        // Determine identity type from DN Qualifier
        result.IdentityType = isSystemCert 
            ? DetermineIdentityType(certificate) 
            : "CLOUD";

        return result;
    }

    /// <summary>
    /// Extracts the Common Name from a certificate subject.
    /// </summary>
    private static string? ExtractCommonName(X509Certificate2 certificate)
    {
        // Try using the SubjectName
        var subject = certificate.SubjectName;
        
        // Parse CN from the distinguished name
        string subjectString = certificate.Subject;
        
        // Match CN=value pattern (handles escaped commas)
        var match = Regex.Match(subjectString, @"CN=([^,]+)");
        if (match.Success)
        {
            return match.Groups[1].Value.Trim();
        }

        return null;
    }

    /// <summary>
    /// Determines if the certificate represents a SYSTEM, CLOUD, or OPERATOR identity.
    /// </summary>
    private static string DetermineIdentityType(X509Certificate2 certificate)
    {
        string subject = certificate.Subject;

        // Look for DN Qualifier in subject
        // Format in subject: OID.2.5.4.46=#7379 or similar
        if (subject.Contains(DnQualifierOid) || subject.Contains("OID.2.5.4.46"))
        {
            // Check if it contains the SYSTEM marker
            if (subject.Contains(SystemDnQualifierValue, StringComparison.OrdinalIgnoreCase) ||
                subject.Contains("#7379", StringComparison.OrdinalIgnoreCase))
            {
                return "SYSTEM";
            }
        }

        // Check for OU field which sometimes indicates type
        var ouMatch = Regex.Match(subject, @"OU=([^,]+)");
        if (ouMatch.Success)
        {
            string ou = ouMatch.Groups[1].Value;
            if (ou.Contains("2.5.4.46") || ou.Contains("#7379"))
            {
                return "SYSTEM";
            }
        }

        // Default: could be CLOUD or OPERATOR
        // CLOUD certificates typically have 4 parts in CN
        // OPERATOR certificates are for human users
        return "UNKNOWN (no DN Qualifier found)";
    }

    /// <summary>
    /// Validates that a name contains only allowed characters.
    /// </summary>
    private static bool IsValidName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        // Arrowhead allows alphanumeric, dash, and underscore
        return Regex.IsMatch(name, @"^[a-zA-Z0-9_-]+$");
    }

    /// <summary>
    /// Validates a certificate chain against a truststore.
    /// </summary>
    public static ValidationResult ValidateWithTruststore(
        X509Certificate2 certificate, 
        X509Certificate2Collection truststore,
        string? expectedCloud = null)
    {
        var result = Validate(certificate, expectedCloud);

        // Build and validate chain
        using var chain = new X509Chain();
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
        
        // Add truststore certificates as extra store
        chain.ChainPolicy.ExtraStore.AddRange(truststore);

        bool chainBuilt = chain.Build(certificate);

        if (!chainBuilt)
        {
            foreach (var status in chain.ChainStatus)
            {
                result.Errors.Add($"Chain error: {status.StatusInformation}");
            }
        }
        else
        {
            // Verify root is in truststore
            var root = chain.ChainElements[^1].Certificate;
            bool rootTrusted = truststore.Cast<X509Certificate2>()
                .Any(t => t.Thumbprint == root.Thumbprint);

            if (!rootTrusted)
            {
                result.Errors.Add("Certificate chain root is not in truststore");
            }
        }

        return result;
    }
}

/// <summary>
/// Result of certificate validation.
/// </summary>
public class ValidationResult
{
    public string Subject { get; set; } = string.Empty;
    public string? CommonName { get; set; }
    public string? SystemName { get; set; }
    public string? CloudName { get; set; }
    public string? OrganizationName { get; set; }
    public string? DomainSuffix { get; set; }
    public string IdentityType { get; set; } = "UNKNOWN";
    public List<string> Errors { get; } = new();
    public bool IsValid => Errors.Count == 0;
}
