namespace ArrowheadCertificateGenerator;

class Program
{
    static async Task<int> Main(string[] args)
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║     Arrowhead Certificate Generator                          ║");
        Console.WriteLine("║                   Version 1.0                                ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        while (true)
        {
            Console.WriteLine("What would you like to do?");
            Console.WriteLine();
            Console.WriteLine("  [1] Create new System/Operator certificate");
            Console.WriteLine("      (Using existing Cloud CA from Arrowhead setup)");
            Console.WriteLine();
            Console.WriteLine("  [2] Create complete certificate chain from scratch");
            Console.WriteLine("      (Master → Organization → Cloud → System certificates)");
            Console.WriteLine();
            Console.WriteLine("  [3] View certificate information");
            Console.WriteLine("      (Inspect existing .p12 or .crt files)");
            Console.WriteLine();
            Console.WriteLine("  [4] Generate deployment guide");
            Console.WriteLine("      (Where to place certificates in Arrowhead services)");
            Console.WriteLine();
            Console.WriteLine("  [5] Exit");
            Console.WriteLine();

            Console.Write("Choose option [1-5]: ");
            string? choice = Console.ReadLine()?.Trim();

            Console.WriteLine();

            switch (choice)
            {
                case "1":
                    await CreateSystemCertificate();
                    break;
                case "2":
                    await CreateFullCertificateChain();
                    break;
                case "3":
                    await ViewCertificateInfo();
                    break;
                case "4":
                    ShowDeploymentGuide();
                    break;
                case "5":
                    Console.WriteLine("Goodbye!");
                    return 0;
                default:
                    Console.WriteLine("Invalid choice. Please enter 1-5.");
                    break;
            }

            Console.WriteLine();
            Console.WriteLine("Press Enter to continue...");
            Console.ReadLine();
            Console.Clear();
        }
    }

    static async Task CreateSystemCertificate()
    {
        Console.WriteLine("┌─ Create System/Operator Certificate ───────────────────────────┐");
        Console.WriteLine("│                                                                 │");
        Console.WriteLine("│  This will create a new certificate signed by your existing    │");
        Console.WriteLine("│  Cloud CA certificate from the Arrowhead default setup.        │");
        Console.WriteLine("│                                                                 │");
        Console.WriteLine("└─────────────────────────────────────────────────────────────────┘");
        Console.WriteLine();

        // Get Cloud CA certificate
        Console.Write("Path to Cloud CA certificate (.p12): ");
        string? cloudCaPath = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(cloudCaPath) || !File.Exists(cloudCaPath))
        {
            Console.WriteLine("Error: Cloud CA certificate not found.");
            return;
        }

        Console.Write("Cloud CA password: ");
        string cloudCaPassword = ReadPassword();
        Console.WriteLine();

        // Verify Cloud CA
        var cloudCaInfo = CertificateHelper.GetCertificateInfo(cloudCaPath, cloudCaPassword);
        if (cloudCaInfo == null)
        {
            Console.WriteLine("Error: Could not load Cloud CA certificate. Check password.");
            return;
        }

        Console.WriteLine($"  Cloud CA loaded: {cloudCaInfo.CommonName}");
        
        // Parse cloud info from CA
        var caParts = cloudCaInfo.CommonName?.Split('.') ?? Array.Empty<string>();
        if (caParts.Length < 4)
        {
            Console.WriteLine("Error: Cloud CA CN doesn't have expected format.");
            return;
        }

        string cloudName = caParts[0];
        string orgName = caParts[1];
        string suffix = string.Join(".", caParts.Skip(2));

        Console.WriteLine($"  Cloud: {cloudName}");
        Console.WriteLine($"  Organization: {orgName}");
        Console.WriteLine($"  Domain suffix: {suffix}");
        Console.WriteLine();

        // Certificate type
        Console.WriteLine("Certificate type:");
        Console.WriteLine("  [1] SYSTEM - For applications/services (requires DN Qualifier)");
        Console.WriteLine("  [2] OPERATOR - For admin/Sysop access (no DN Qualifier)");
        Console.Write("Choose [1-2]: ");
        string? typeChoice = Console.ReadLine()?.Trim();
        bool isSystem = typeChoice != "2";

        Console.WriteLine();

        // System name
        Console.Write($"Enter system/operator name (e.g., MyClient): ");
        string? systemName = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(systemName))
        {
            Console.WriteLine("Error: Name is required.");
            return;
        }

        // Output path
        Console.Write($"Output directory [{Environment.CurrentDirectory}]: ");
        string? outputDir = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(outputDir))
        {
            outputDir = Environment.CurrentDirectory;
        }

        Console.Write("Certificate password [changeit]: ");
        string certPassword = ReadPassword();
        if (string.IsNullOrEmpty(certPassword))
        {
            certPassword = "changeit";
        }
        Console.WriteLine();

        // Generate CN
        string cn = $"{systemName}.{cloudName}.{orgName}.{suffix}";
        string outputPath = Path.Combine(outputDir, $"{systemName}.p12");

        Console.WriteLine();
        Console.WriteLine("Certificate details:");
        Console.WriteLine($"  Common Name: {cn}");
        Console.WriteLine($"  Type: {(isSystem ? "SYSTEM" : "OPERATOR")}");
        Console.WriteLine($"  Output: {outputPath}");
        Console.WriteLine();

        Console.Write("Generate certificate? [Y/n]: ");
        if (Console.ReadLine()?.Trim().ToLower() == "n")
        {
            Console.WriteLine("Cancelled.");
            return;
        }

        // Generate using OpenSSL commands
        var generator = new CertificateGenerator();
        bool success = await generator.GenerateSignedCertificate(
            cloudCaPath, cloudCaPassword,
            cn, isSystem,
            outputPath, certPassword);

        if (success)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n✓ Certificate generated: {outputPath}");
            Console.ResetColor();

            Console.WriteLine("\nTo use this certificate:");
            if (isSystem)
            {
                Console.WriteLine($"  - For declared auth: Authorization: Bearer SYSTEM//{systemName}");
                Console.WriteLine($"  - For certificate auth: Use {systemName}.p12 as client certificate");
            }
            else
            {
                Console.WriteLine($"  - This certificate grants Sysop (admin) access");
                Console.WriteLine($"  - Use {systemName}.p12 as client certificate for management operations");
            }
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n✗ Failed to generate certificate. See errors above.");
            Console.ResetColor();
        }
    }

    static async Task CreateFullCertificateChain()
    {
        Console.WriteLine("┌─ Create Complete Certificate Chain ───────────────────────────┐");
        Console.WriteLine("│                                                                │");
        Console.WriteLine("│  This will create all certificates from scratch:               │");
        Console.WriteLine("│    1. Master Certificate (root)                               │");
        Console.WriteLine("│    2. Organization Certificate                                │");
        Console.WriteLine("│    3. Cloud Certificate (CA for your local cloud)             │");
        Console.WriteLine("│    4. System Certificates (for core services)                 │");
        Console.WriteLine("│    5. Truststore (for all services)                           │");
        Console.WriteLine("│                                                                │");
        Console.WriteLine("└────────────────────────────────────────────────────────────────┘");
        Console.WriteLine();

        // Get configuration
        Console.Write("Organization name (e.g., Company): ");
        string? orgName = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(orgName))
        {
            Console.WriteLine("Error: Organization name required.");
            return;
        }

        Console.Write("Cloud name (e.g., TestCloud): ");
        string? cloudName = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(cloudName))
        {
            Console.WriteLine("Error: Cloud name required.");
            return;
        }

        Console.Write("Domain suffix [arrowhead.eu]: ");
        string? suffix = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(suffix))
        {
            suffix = "arrowhead.eu";
        }

        Console.Write("Output directory [./certificates]: ");
        string? outputDir = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(outputDir))
        {
            outputDir = "./certificates";
        }

        Console.Write("Master password for all certificates [changeit]: ");
        string password = ReadPassword();
        if (string.IsNullOrEmpty(password))
        {
            password = "changeit";
        }
        Console.WriteLine();

        // Core services to create
        Console.WriteLine("\nCore service certificates to generate:");
        Console.WriteLine("  - ServiceRegistry");
        Console.WriteLine("  - Authorization");
        Console.WriteLine("  - Orchestration");
        Console.WriteLine("  - Authentication");
        Console.WriteLine("  - Sysop (Operator certificate)");
        Console.WriteLine();

        Console.Write("Add additional systems (comma-separated, or press Enter to skip): ");
        string? additionalSystems = Console.ReadLine()?.Trim();
        var extraSystems = string.IsNullOrEmpty(additionalSystems) 
            ? new List<string>() 
            : additionalSystems.Split(',').Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();

        Console.WriteLine();
        Console.WriteLine("Certificate chain to be created:");
        Console.WriteLine($"  Master:       {suffix}");
        Console.WriteLine($"  Organization: {orgName}.{suffix}");
        Console.WriteLine($"  Cloud:        {cloudName}.{orgName}.{suffix}");
        Console.WriteLine($"  Systems:      ServiceRegistry, Authorization, Orchestration, Authentication");
        if (extraSystems.Any())
        {
            Console.WriteLine($"  Additional:   {string.Join(", ", extraSystems)}");
        }
        Console.WriteLine($"  Operator:     Sysop");
        Console.WriteLine($"  Output:       {outputDir}");
        Console.WriteLine();

        Console.Write("Generate all certificates? [Y/n]: ");
        if (Console.ReadLine()?.Trim().ToLower() == "n")
        {
            Console.WriteLine("Cancelled.");
            return;
        }

        Directory.CreateDirectory(outputDir);

        var generator = new CertificateGenerator();
        var config = new ChainConfig
        {
            OrganizationName = orgName,
            CloudName = cloudName,
            DomainSuffix = suffix,
            OutputDirectory = outputDir,
            Password = password,
            CoreServices = new[] { "ServiceRegistry", "Authorization", "Orchestration", "Authentication" },
            AdditionalSystems = extraSystems,
            OperatorName = "Sysop"
        };

        bool success = await generator.GenerateFullChain(config);

        if (success)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n✓ All certificates generated successfully!");
            Console.ResetColor();

            ShowDeploymentInstructions(config);
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n✗ Certificate generation failed. See errors above.");
            Console.ResetColor();
        }
    }

    static async Task ViewCertificateInfo()
    {
        Console.Write("Path to certificate (.p12, .pfx, .crt, .cer): ");
        string? certPath = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(certPath) || !File.Exists(certPath))
        {
            Console.WriteLine("Error: File not found.");
            return;
        }

        string? password = null;
        string ext = Path.GetExtension(certPath).ToLower();
        if (ext == ".p12" || ext == ".pfx")
        {
            Console.Write("Password: ");
            password = ReadPassword();
            Console.WriteLine();
        }

        var info = CertificateHelper.GetCertificateInfo(certPath, password);
        if (info == null)
        {
            Console.WriteLine("Error: Could not load certificate.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Certificate Information:");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        Console.WriteLine($"  Subject:      {info.Subject}");
        Console.WriteLine($"  Common Name:  {info.CommonName}");
        Console.WriteLine($"  Issuer:       {info.Issuer}");
        Console.WriteLine($"  Valid From:   {info.NotBefore:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"  Valid To:     {info.NotAfter:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"  Thumbprint:   {info.Thumbprint}");
        Console.WriteLine($"  Has Private Key: {info.HasPrivateKey}");
        Console.WriteLine();

        // Parse Arrowhead structure
        if (!string.IsNullOrEmpty(info.CommonName))
        {
            var parts = info.CommonName.Split('.');
            Console.WriteLine("Arrowhead Structure:");
            if (parts.Length == 5)
            {
                Console.WriteLine($"  System:       {parts[0]}");
                Console.WriteLine($"  Cloud:        {parts[1]}");
                Console.WriteLine($"  Organization: {parts[2]}");
                Console.WriteLine($"  Suffix:       {parts[3]}.{parts[4]}");
                Console.WriteLine($"  Type:         SYSTEM certificate (5 parts)");
            }
            else if (parts.Length == 4)
            {
                Console.WriteLine($"  Cloud:        {parts[0]}");
                Console.WriteLine($"  Organization: {parts[1]}");
                Console.WriteLine($"  Suffix:       {parts[2]}.{parts[3]}");
                Console.WriteLine($"  Type:         CLOUD certificate (4 parts)");
            }
            else
            {
                Console.WriteLine($"  Parts:        {parts.Length} (non-standard for Arrowhead)");
            }

            // Check for DN Qualifier
            if (info.Subject?.Contains("2.5.4.46") == true || info.Subject?.Contains("OID.2.5.4.46") == true)
            {
                Console.WriteLine($"  DN Qualifier: Present (SYSTEM type)");
            }
            else
            {
                Console.WriteLine($"  DN Qualifier: Not present (OPERATOR/CLOUD type)");
            }
        }

        await Task.CompletedTask;
    }

    static void ShowDeploymentGuide()
    {
        Console.WriteLine("┌─ Certificate Deployment Guide ────────────────────────────────┐");
        Console.WriteLine("│                                                                │");
        Console.WriteLine("│  This guide shows where to place certificates in Arrowhead    │");
        Console.WriteLine("│  core services for proper mTLS configuration.                 │");
        Console.WriteLine("│                                                                │");
        Console.WriteLine("└────────────────────────────────────────────────────────────────┘");
        Console.WriteLine();

        Console.WriteLine("Each core service needs these files in its config/certificate/ folder:");
        Console.WriteLine();
        Console.WriteLine("  ServiceRegistry/");
        Console.WriteLine("    └── config/");
        Console.WriteLine("        ├── application.properties");
        Console.WriteLine("        └── certificate/");
        Console.WriteLine("            ├── ServiceRegistry.p12    # Service's own cert + key");
        Console.WriteLine("            └── truststore.p12         # Cloud CA for trusting clients");
        Console.WriteLine();

        Console.WriteLine("Required application.properties settings:");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        Console.WriteLine(@"
# Enable SSL
server.ssl.enabled=true
server.ssl.client-auth=need

# Server's own certificate
server.ssl.key-store-type=PKCS12
server.ssl.key-store=classpath:certificate/ServiceRegistry.p12
server.ssl.key-store-password=changeit
server.ssl.key-alias=ServiceRegistry.TestCloud.Company.arrowhead.eu
server.ssl.key-password=changeit

# Truststore (Cloud CA)
server.ssl.trust-store-type=PKCS12
server.ssl.trust-store=classpath:certificate/truststore.p12
server.ssl.trust-store-password=changeit

# Use certificate authentication
authentication.policy=certificate
");

        Console.WriteLine("Certificate files needed per service:");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        Console.WriteLine();
        Console.WriteLine("| Service                 | Keystore File              | Truststore |");
        Console.WriteLine("|-------------------------|----------------------------|------------|");
        Console.WriteLine("| ServiceRegistry         | ServiceRegistry.p12        | truststore.p12 |");
        Console.WriteLine("| Authorization           | Authorization.p12          | truststore.p12 |");
        Console.WriteLine("| Orchestration           | Orchestration.p12          | truststore.p12 |");
        Console.WriteLine("| Authentication          | Authentication.p12         | truststore.p12 |");
        Console.WriteLine();

        Console.WriteLine("Truststore contents:");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        Console.WriteLine("  The truststore.p12 should contain the Cloud CA certificate.");
        Console.WriteLine("  All services use the SAME truststore.");
        Console.WriteLine("  Any certificate signed by this CA will be trusted.");
        Console.WriteLine();

        Console.WriteLine("Client certificates:");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        Console.WriteLine("  • Client .p12 files go on the client machine");
        Console.WriteLine("  • Client also needs the truststore.p12 to verify server");
        Console.WriteLine("  • No changes needed on server to add new clients!");
    }

    static void ShowDeploymentInstructions(ChainConfig config)
    {
        Console.WriteLine();
        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║                  DEPLOYMENT INSTRUCTIONS                      ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        Console.WriteLine("Generated files in " + config.OutputDirectory + ":");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        Console.WriteLine($"  master.p12              - Master certificate (keep secure!)");
        Console.WriteLine($"  {config.OrganizationName}.p12            - Organization CA");
        Console.WriteLine($"  {config.CloudName}.p12          - Cloud CA (used in truststores)");
        Console.WriteLine($"  truststore.p12          - Truststore for all services");
        Console.WriteLine();
        foreach (var service in config.CoreServices)
        {
            Console.WriteLine($"  {service}.p12");
        }
        Console.WriteLine($"  {config.OperatorName}.p12              - Sysop/Operator certificate");
        Console.WriteLine();

        Console.WriteLine("Step 1: Copy certificates to services");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        foreach (var service in config.CoreServices)
        {
            Console.WriteLine($"  copy {config.OutputDirectory}\\{service}.p12 → {service}/config/certificate/");
            Console.WriteLine($"  copy {config.OutputDirectory}\\truststore.p12 → {service}/config/certificate/");
        }
        Console.WriteLine();

        Console.WriteLine("Step 2: Update application.properties for each service");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        Console.WriteLine($@"
  server.ssl.enabled=true
  server.ssl.client-auth=need
  server.ssl.key-store=classpath:certificate/<ServiceName>.p12
  server.ssl.key-store-password={config.Password}
  server.ssl.key-alias=<ServiceName>.{config.CloudName}.{config.OrganizationName}.{config.DomainSuffix}
  server.ssl.trust-store=classpath:certificate/truststore.p12
  server.ssl.trust-store-password={config.Password}
  authentication.policy=certificate
");

        Console.WriteLine("Step 3: Test with the Sysop certificate");
        Console.WriteLine("────────────────────────────────────────────────────────────────");
        Console.WriteLine($@"
  curl --cert {config.OutputDirectory}/{config.OperatorName}.p12:{config.Password} \
       --cert-type P12 \
       -k https://localhost:8443/serviceregistry/monitor/echo
");
    }

    static string ReadPassword()
    {
        var password = new System.Text.StringBuilder();
        ConsoleKeyInfo key;

        do
        {
            key = Console.ReadKey(intercept: true);

            if (key.Key == ConsoleKey.Backspace && password.Length > 0)
            {
                password.Remove(password.Length - 1, 1);
                Console.Write("\b \b");
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                Console.Write("*");
            }
        } while (key.Key != ConsoleKey.Enter);

        return password.ToString();
    }
}
