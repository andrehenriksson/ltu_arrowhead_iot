namespace ArrowheadConnectionTester;

class Program
{
    static async Task<int> Main(string[] args)
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║       Arrowhead Local Cloud - Connection Tester              ║");
        Console.WriteLine("║                      Version 1.0                             ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var tester = new ConnectionTester();
        
        try
        {
            // Step 1: Get service URL
            string baseUrl = GetServiceUrl();
            
            // Step 2: Choose authentication method
            var authMethod = ChooseAuthenticationMethod();
            
            // Step 3: Show configuration guidance
            ShowConfigurationGuidance(authMethod);
            
            // Step 4: Get authentication credentials based on method
            var authConfig = GetAuthenticationConfig(authMethod);
            
            // Step 5: Test connection
            Console.WriteLine("\n" + new string('─', 60));
            Console.WriteLine("Testing Connection...");
            Console.WriteLine(new string('─', 60));
            
            var result = await tester.TestConnectionAsync(baseUrl, authConfig);
            
            PrintTestResult(result);
            
            // Step 6: Offer additional tests
            if (result.EchoSuccess)
            {
                await RunAdditionalTests(tester, baseUrl, authConfig);
            }
            
            return result.EchoSuccess ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\nError: {ex.Message}");
            Console.ResetColor();
            return 1;
        }
    }

    static string GetServiceUrl()
    {
        Console.WriteLine("┌─ Step 1: Service URL ─────────────────────────────────────────┐");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Enter the base URL of the Arrowhead core service to test.   │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Examples:                                                    │");
        Console.WriteLine("│    • http://localhost:8443   (SSL disabled)                  │");
        Console.WriteLine("│    • https://localhost:8443  (SSL enabled)                   │");
        Console.WriteLine("│    • http://192.168.1.100:8443                               │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("└───────────────────────────────────────────────────────────────┘");
        Console.WriteLine();
        
        Console.Write("Base URL [http://localhost:8443]: ");
        string? input = Console.ReadLine()?.Trim();
        
        if (string.IsNullOrEmpty(input))
        {
            input = "http://localhost:8443";
        }
        
        // Remove trailing slash
        return input.TrimEnd('/');
    }

    static AuthenticationMethod ChooseAuthenticationMethod()
    {
        Console.WriteLine();
        Console.WriteLine("┌─ Step 2: Authentication Method ──────────────────────────────┐");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  How is your Arrowhead local cloud configured?               │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  [1] Certificate (mTLS) - Production recommended             │");
        Console.WriteLine("│      Uses X.509 client certificates for authentication       │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  [2] Declared (Header-based) - Development only              │");
        Console.WriteLine("│      Uses Authorization header, no verification              │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  [3] Outsourced (Token-based)                                │");
        Console.WriteLine("│      Uses tokens from Authentication core service            │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  [4] No Authentication (SSL disabled, open access)           │");
        Console.WriteLine("│      For initial testing without any security                │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("└───────────────────────────────────────────────────────────────┘");
        Console.WriteLine();

        while (true)
        {
            Console.Write("Choose option [1-4]: ");
            string? choice = Console.ReadLine()?.Trim();
            
            switch (choice)
            {
                case "1": return AuthenticationMethod.Certificate;
                case "2": return AuthenticationMethod.Declared;
                case "3": return AuthenticationMethod.Outsourced;
                case "4": return AuthenticationMethod.None;
                default:
                    Console.WriteLine("Invalid choice. Please enter 1, 2, 3, or 4.");
                    break;
            }
        }
    }

    static void ShowConfigurationGuidance(AuthenticationMethod method)
    {
        Console.WriteLine();
        Console.WriteLine("┌─ Configuration Guidance ────────────────────────────────────┐");
        
        switch (method)
        {
            case AuthenticationMethod.Certificate:
                ShowCertificateGuidance();
                break;
            case AuthenticationMethod.Declared:
                ShowDeclaredGuidance();
                break;
            case AuthenticationMethod.Outsourced:
                ShowOutsourcedGuidance();
                break;
            case AuthenticationMethod.None:
                ShowNoAuthGuidance();
                break;
        }
        
        Console.WriteLine("└───────────────────────────────────────────────────────────────┘");
        Console.WriteLine();
        Console.Write("Press Enter when ready to continue...");
        Console.ReadLine();
    }

    static void ShowCertificateGuidance()
    {
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  CERTIFICATE AUTHENTICATION (mTLS)                           │");
        Console.WriteLine("│  ═══════════════════════════════════                         │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Server Configuration (application.properties):              │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    server.ssl.enabled=true                                   │");
        Console.WriteLine("│    server.ssl.client-auth=need                               │");
        Console.WriteLine("│    authentication.policy=certificate                         │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Client Requirements:                                        │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    • PKCS12 (.p12) keystore with client certificate          │");
        Console.WriteLine("│    • Certificate CN must have 5 parts:                       │");
        Console.WriteLine("│      <system>.<cloud>.<org>.<suffix1>.<suffix2>              │");
        Console.WriteLine("│      Example: MyClient.TestCloud.Company.arrowhead.eu        │");
        Console.WriteLine("│    • Certificate must include DN Qualifier for SYSTEM type  │");
        Console.WriteLine("│    • Client must trust the server's CA (truststore)         │");
        Console.WriteLine("│    • Cloud name in cert must match server's cloud           │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Generate Certificate (keytool):                             │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    keytool -genkeypair -alias \"MyClient\" \\                  │");
        Console.WriteLine("│      -keyalg RSA -keysize 2048 -validity 365 \\              │");
        Console.WriteLine("│      -keystore MyClient.p12 -storetype PKCS12 \\             │");
        Console.WriteLine("│      -dname \"CN=MyClient.TestCloud.Company.arrowhead.eu\"    │");
        Console.WriteLine("│                                                               │");
    }

    static void ShowDeclaredGuidance()
    {
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  DECLARED AUTHENTICATION (Header-based)                      │");
        Console.WriteLine("│  ═══════════════════════════════════════                     │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  ⚠️  WARNING: Development/Testing ONLY - No verification!    │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Server Configuration (application.properties):              │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    server.ssl.enabled=false      # Usually disabled          │");
        Console.WriteLine("│    authentication.policy=declared                            │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Client Requirements:                                        │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    • Send Authorization header with each request             │");
        Console.WriteLine("│    • Format: Authorization: Bearer SYSTEM//<system-name>     │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Header Format Details:                                      │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    ✓ Bearer SYSTEM//my-system      (correct)                 │");
        Console.WriteLine("│    ✗ Arrowhead system//my-system   (WRONG - old format)      │");
        Console.WriteLine("│    ✗ Bearer system//my-system      (WRONG - lowercase)       │");
        Console.WriteLine("│    ✗ Bearer SYSTEM/my-system       (WRONG - single slash)    │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Management Access (for /mgmt/ endpoints):                   │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    • Use: Bearer SYSTEM//Sysop                               │");
        Console.WriteLine("│    • Or add system to: management.whitelist=my-system        │");
        Console.WriteLine("│                                                               │");
    }

    static void ShowOutsourcedGuidance()
    {
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  OUTSOURCED AUTHENTICATION (Token-based)                     │");
        Console.WriteLine("│  ═══════════════════════════════════════                     │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Server Configuration (application.properties):              │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    server.ssl.enabled=true                                   │");
        Console.WriteLine("│    authentication.policy=outsourced                          │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Client Requirements:                                        │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    1. First, authenticate with Authentication core service  │");
        Console.WriteLine("│       POST /authentication/token                             │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│    2. Receive an identity token in response                  │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│    3. Use token in subsequent requests:                      │");
        Console.WriteLine("│       Authorization: Bearer IDENTITY-TOKEN//<token>          │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Authentication Service Setup:                               │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    • Authentication core service must be running             │");
        Console.WriteLine("│    • System must be registered in Authentication DB          │");
        Console.WriteLine("│    • Shared secret key configured between services           │");
        Console.WriteLine("│                                                               │");
    }

    static void ShowNoAuthGuidance()
    {
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  NO AUTHENTICATION (Open Access)                             │");
        Console.WriteLine("│  ═══════════════════════════════════════                     │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  ⚠️  WARNING: Completely insecure - Testing ONLY!            │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Server Configuration (application.properties):              │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    server.ssl.enabled=false                                  │");
        Console.WriteLine("│    # No authentication.policy needed                         │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  This mode is useful for:                                    │");
        Console.WriteLine("│  ──────────────────────────────────────────────              │");
        Console.WriteLine("│    • Initial connectivity testing                            │");
        Console.WriteLine("│    • Verifying the service is running                        │");
        Console.WriteLine("│    • Testing API without security overhead                   │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Note: Even without auth, some endpoints may still require  │");
        Console.WriteLine("│  an Authorization header. We'll test both ways.              │");
        Console.WriteLine("│                                                               │");
    }

    static AuthConfig GetAuthenticationConfig(AuthenticationMethod method)
    {
        Console.WriteLine();
        Console.WriteLine("┌─ Step 3: Authentication Details ────────────────────────────┐");
        
        var config = new AuthConfig { Method = method };

        switch (method)
        {
            case AuthenticationMethod.Certificate:
                Console.WriteLine("│                                                               │");
                Console.WriteLine("│  Enter your client certificate details:                      │");
                Console.WriteLine("│                                                               │");
                Console.WriteLine("└───────────────────────────────────────────────────────────────┘");
                Console.WriteLine();
                
                Console.Write("Certificate path (.p12 file): ");
                config.CertificatePath = Console.ReadLine()?.Trim() ?? "";
                
                Console.Write("Certificate password: ");
                config.CertificatePassword = ReadPassword();
                Console.WriteLine();
                
                Console.Write("Truststore path (.p12 file) [optional]: ");
                config.TruststorePath = Console.ReadLine()?.Trim();
                
                if (!string.IsNullOrEmpty(config.TruststorePath))
                {
                    Console.Write("Truststore password: ");
                    config.TruststorePassword = ReadPassword();
                    Console.WriteLine();
                }
                break;

            case AuthenticationMethod.Declared:
                Console.WriteLine("│                                                               │");
                Console.WriteLine("│  Enter your system name for the Authorization header:        │");
                Console.WriteLine("│                                                               │");
                Console.WriteLine("└───────────────────────────────────────────────────────────────┘");
                Console.WriteLine();
                
                Console.Write("System name [test-system]: ");
                config.SystemName = Console.ReadLine()?.Trim();
                if (string.IsNullOrEmpty(config.SystemName))
                {
                    config.SystemName = "test-system";
                }
                break;

            case AuthenticationMethod.Outsourced:
                Console.WriteLine("│                                                               │");
                Console.WriteLine("│  Enter your identity token:                                  │");
                Console.WriteLine("│  (Obtain this from POST /authentication/token)              │");
                Console.WriteLine("│                                                               │");
                Console.WriteLine("└───────────────────────────────────────────────────────────────┘");
                Console.WriteLine();
                
                Console.Write("Identity token: ");
                config.Token = Console.ReadLine()?.Trim() ?? "";
                break;

            case AuthenticationMethod.None:
                Console.WriteLine("│                                                               │");
                Console.WriteLine("│  No credentials needed. We'll test without authentication.  │");
                Console.WriteLine("│                                                               │");
                Console.WriteLine("└───────────────────────────────────────────────────────────────┘");
                break;
        }

        return config;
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

    static void PrintTestResult(TestResult result)
    {
        Console.WriteLine();
        
        // Echo test
        Console.Write("  Echo Endpoint (/monitor/echo): ");
        if (result.EchoSuccess)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"✓ SUCCESS - \"{result.EchoResponse}\"");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"✗ FAILED");
            Console.ResetColor();
            Console.WriteLine($"    Error: {result.EchoError}");
            
            // Show troubleshooting tips
            ShowTroubleshootingTips(result.EchoError, result.EchoStatusCode);
        }
        Console.ResetColor();
        
        // OpenAPI test (no auth required)
        Console.Write("  OpenAPI Docs (/v3/api-docs):   ");
        if (result.OpenApiSuccess)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✓ SUCCESS");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"⚠ {result.OpenApiError}");
        }
        Console.ResetColor();
    }

    static void ShowTroubleshootingTips(string? error, int? statusCode)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  Troubleshooting Tips:");
        Console.ResetColor();
        
        if (error?.Contains("Connection refused") == true || error?.Contains("No connection") == true)
        {
            Console.WriteLine("    • Is the Arrowhead service running?");
            Console.WriteLine("    • Check the port number is correct");
            Console.WriteLine("    • Verify firewall settings");
        }
        else if (error?.Contains("SSL") == true || error?.Contains("TLS") == true || error?.Contains("certificate") == true)
        {
            Console.WriteLine("    • Server has SSL enabled - use https:// instead of http://");
            Console.WriteLine("    • Your client certificate may not be trusted");
            Console.WriteLine("    • Check that the certificate CN matches the cloud");
            Console.WriteLine("    • Verify the truststore contains the server's CA");
        }
        else if (statusCode == 401)
        {
            Console.WriteLine("    • Authentication failed");
            Console.WriteLine("    • For 'declared' policy: Use 'Bearer SYSTEM//<name>' format");
            Console.WriteLine("    • For 'certificate' policy: Check certificate is valid");
            Console.WriteLine("    • Verify authentication.policy in server config");
        }
        else if (statusCode == 403)
        {
            Console.WriteLine("    • Authorization denied - you don't have permission");
            Console.WriteLine("    • For management endpoints: Use 'Sysop' as system name");
            Console.WriteLine("    • Or add your system to management.whitelist");
        }
        else if (statusCode == 404)
        {
            Console.WriteLine("    • Endpoint not found - check the service path");
            Console.WriteLine("    • Common paths: /serviceregistry, /authorization, /orchestration");
        }
    }

    static async Task RunAdditionalTests(ConnectionTester tester, string baseUrl, AuthConfig authConfig)
    {
        Console.WriteLine();
        Console.WriteLine("┌─ Additional Tests ──────────────────────────────────────────┐");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  Connection successful! Would you like to run more tests?    │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("│  [1] Test Service Discovery (lookup all services)            │");
        Console.WriteLine("│  [2] Test System Discovery (lookup all systems)              │");
        Console.WriteLine("│  [3] Test Management Endpoint (requires Sysop access)        │");
        Console.WriteLine("│  [4] Show all available endpoints                            │");
        Console.WriteLine("│  [5] Exit                                                     │");
        Console.WriteLine("│                                                               │");
        Console.WriteLine("└───────────────────────────────────────────────────────────────┘");
        
        while (true)
        {
            Console.WriteLine();
            Console.Write("Choose option [1-5]: ");
            string? choice = Console.ReadLine()?.Trim();
            
            switch (choice)
            {
                case "1":
                    await tester.TestServiceLookup(baseUrl, authConfig);
                    break;
                case "2":
                    await tester.TestSystemLookup(baseUrl, authConfig);
                    break;
                case "3":
                    await tester.TestManagementEndpoint(baseUrl, authConfig);
                    break;
                case "4":
                    ShowAvailableEndpoints();
                    break;
                case "5":
                    return;
                default:
                    Console.WriteLine("Invalid choice.");
                    break;
            }
        }
    }

    static void ShowAvailableEndpoints()
    {
        Console.WriteLine();
        Console.WriteLine("Available Endpoints:");
        Console.WriteLine("───────────────────────────────────────────────────────────────");
        Console.WriteLine();
        Console.WriteLine("Service Registry (/serviceregistry):");
        Console.WriteLine("  GET  /monitor/echo                     Health check");
        Console.WriteLine("  POST /service-discovery/register       Register a service");
        Console.WriteLine("  POST /service-discovery/lookup         Find services");
        Console.WriteLine("  DEL  /service-discovery/revoke/{id}    Unregister service");
        Console.WriteLine("  POST /system-discovery/register        Register a system");
        Console.WriteLine("  POST /system-discovery/lookup          Find systems");
        Console.WriteLine("  POST /mgmt/systems/query               List all systems (Sysop)");
        Console.WriteLine("  POST /mgmt/service-instances/query     List all services (Sysop)");
        Console.WriteLine();
        Console.WriteLine("Authentication (/authentication):");
        Console.WriteLine("  GET  /monitor/echo                     Health check");
        Console.WriteLine("  POST /token                            Get identity token");
        Console.WriteLine();
        Console.WriteLine("Authorization (/authorization):");
        Console.WriteLine("  GET  /monitor/echo                     Health check");
        Console.WriteLine("  POST /permission/check                 Check access permission");
        Console.WriteLine();
        Console.WriteLine("Orchestration (/orchestration):");
        Console.WriteLine("  GET  /monitor/echo                     Health check");
        Console.WriteLine("  POST /orchestration                    Request orchestration");
    }
}
