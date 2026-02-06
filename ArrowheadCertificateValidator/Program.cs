using System.Security.Cryptography.X509Certificates;

namespace ArrowheadCertificateValidator;

class Program
{
    static int Main(string[] args)
    {
        Console.WriteLine("Arrowhead Certificate Validator");
        Console.WriteLine("================================\n");

        if (args.Length < 1)
        {
            Console.WriteLine("Usage: ArrowheadCertificateValidator <certificate-path> [password] [--cloud <cloud-name>]");
            Console.WriteLine("\nExamples:");
            Console.WriteLine("  ArrowheadCertificateValidator MyClient.p12 123456");
            Console.WriteLine("  ArrowheadCertificateValidator MyClient.crt");
            Console.WriteLine("  ArrowheadCertificateValidator MyClient.p12 123456 --cloud TestCloud");
            return 1;
        }

        string certPath = args[0];
        string? password = args.Length > 1 && !args[1].StartsWith("--") ? args[1] : null;
        string? expectedCloud = null;

        // Parse --cloud argument
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--cloud")
            {
                expectedCloud = args[i + 1];
                break;
            }
        }

        try
        {
            var certificate = LoadCertificate(certPath, password);
            var result = ArrowheadCertificateValidator.Validate(certificate, expectedCloud);
            
            PrintResult(result);
            
            return result.IsValid ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    static X509Certificate2 LoadCertificate(string path, string? password)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Certificate file not found: {path}");
        }

        string extension = Path.GetExtension(path).ToLowerInvariant();

        return extension switch
        {
            ".p12" or ".pfx" => new X509Certificate2(path, password, 
                X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.PersistKeySet),
            ".crt" or ".cer" or ".pem" => new X509Certificate2(path),
            _ => throw new ArgumentException($"Unsupported certificate format: {extension}")
        };
    }

    static void PrintResult(ValidationResult result)
    {
        Console.WriteLine($"Certificate Subject: {result.Subject}");
        Console.WriteLine($"Common Name (CN):    {result.CommonName ?? "Not found"}");
        Console.WriteLine();

        if (result.IsValid)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✓ Certificate is VALID for Arrowhead");
            Console.ResetColor();
            Console.WriteLine();
            Console.WriteLine($"  System Name:   {result.SystemName ?? "(cloud certificate)"}");
            Console.WriteLine($"  Cloud Name:    {result.CloudName}");
            Console.WriteLine($"  Organization:  {result.OrganizationName}");
            Console.WriteLine($"  Domain Suffix: {result.DomainSuffix}");
            Console.WriteLine($"  Identity Type: {result.IdentityType}");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("✗ Certificate is INVALID for Arrowhead");
            Console.ResetColor();
            Console.WriteLine();
            Console.WriteLine("Errors:");
            foreach (var error in result.Errors)
            {
                Console.WriteLine($"  - {error}");
            }
        }
    }
}
