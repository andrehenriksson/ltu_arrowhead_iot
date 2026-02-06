using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace ArrowheadCertificateGenerator;

public class CertificateInfo
{
    public string? Subject { get; set; }
    public string? CommonName { get; set; }
    public string? Issuer { get; set; }
    public DateTime NotBefore { get; set; }
    public DateTime NotAfter { get; set; }
    public string? Thumbprint { get; set; }
    public bool HasPrivateKey { get; set; }
}

public static class CertificateHelper
{
    public static CertificateInfo? GetCertificateInfo(string path, string? password)
    {
        try
        {
            X509Certificate2 cert;
            string ext = Path.GetExtension(path).ToLower();
            
            if (ext == ".p12" || ext == ".pfx")
            {
                cert = new X509Certificate2(path, password ?? "", 
                    X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.Exportable);
            }
            else
            {
                cert = new X509Certificate2(path);
            }

            return new CertificateInfo
            {
                Subject = cert.Subject,
                CommonName = ExtractCommonName(cert.Subject),
                Issuer = cert.Issuer,
                NotBefore = cert.NotBefore,
                NotAfter = cert.NotAfter,
                Thumbprint = cert.Thumbprint,
                HasPrivateKey = cert.HasPrivateKey
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading certificate: {ex.Message}");
            return null;
        }
    }

    public static string? ExtractCommonName(string subject)
    {
        var match = Regex.Match(subject, @"CN=([^,]+)");
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    public static bool CheckOpenSslAvailable()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "openssl",
                Arguments = "version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(psi);
            process?.WaitForExit(5000);
            return process?.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    public static bool CheckKeytoolAvailable()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "keytool",
                Arguments = "-help",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(psi);
            process?.WaitForExit(5000);
            return true; // keytool returns non-zero for -help but still works
        }
        catch
        {
            return false;
        }
    }
}
