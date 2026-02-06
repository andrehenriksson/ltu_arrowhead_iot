using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace ArrowheadConnectionTester;

public class ConnectionTester
{
    private static readonly string[] CoreServices = 
    {
        "serviceregistry",
        "authentication", 
        "authorization",
        "orchestration"
    };

    public async Task<TestResult> TestConnectionAsync(string baseUrl, AuthConfig authConfig)
    {
        var result = new TestResult();
        
        using var handler = CreateHttpHandler(authConfig);
        using var client = new HttpClient(handler);
        client.Timeout = TimeSpan.FromSeconds(10);

        // Detect which core service we're talking to
        string servicePath = await DetectCoreService(client, baseUrl, authConfig);
        
        // Test 1: Echo endpoint (requires auth)
        await TestEchoEndpoint(client, baseUrl, servicePath, authConfig, result);
        
        // Test 2: OpenAPI docs (no auth required)
        await TestOpenApiEndpoint(client, baseUrl, result);
        
        return result;
    }

    private async Task<string> DetectCoreService(HttpClient client, string baseUrl, AuthConfig authConfig)
    {
        // Try to detect which core service by testing echo endpoints
        foreach (var service in CoreServices)
        {
            try
            {
                var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/{service}/monitor/echo");
                AddAuthHeader(request, authConfig);
                
                var response = await client.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"  Detected service: {service}");
                    return service;
                }
            }
            catch
            {
                // Continue trying other services
            }
        }
        
        // Default to serviceregistry
        return "serviceregistry";
    }

    private async Task TestEchoEndpoint(HttpClient client, string baseUrl, string servicePath, 
        AuthConfig authConfig, TestResult result)
    {
        string echoUrl = $"{baseUrl}/{servicePath}/monitor/echo";
        
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, echoUrl);
            AddAuthHeader(request, authConfig);
            
            var response = await client.SendAsync(request);
            result.EchoStatusCode = (int)response.StatusCode;
            
            if (response.IsSuccessStatusCode)
            {
                result.EchoSuccess = true;
                result.EchoResponse = await response.Content.ReadAsStringAsync();
            }
            else
            {
                result.EchoSuccess = false;
                var errorBody = await response.Content.ReadAsStringAsync();
                result.EchoError = $"HTTP {(int)response.StatusCode} {response.StatusCode}";
                
                // Try to parse error message
                if (!string.IsNullOrEmpty(errorBody))
                {
                    try
                    {
                        var errorJson = JsonDocument.Parse(errorBody);
                        if (errorJson.RootElement.TryGetProperty("errorMessage", out var msg))
                        {
                            result.EchoError += $" - {msg.GetString()}";
                        }
                    }
                    catch
                    {
                        if (errorBody.Length < 100)
                        {
                            result.EchoError += $" - {errorBody}";
                        }
                    }
                }
            }
        }
        catch (HttpRequestException ex)
        {
            result.EchoSuccess = false;
            result.EchoError = ex.Message;
        }
        catch (TaskCanceledException)
        {
            result.EchoSuccess = false;
            result.EchoError = "Connection timed out";
        }
        catch (Exception ex)
        {
            result.EchoSuccess = false;
            result.EchoError = ex.Message;
        }
    }

    private async Task TestOpenApiEndpoint(HttpClient client, string baseUrl, TestResult result)
    {
        try
        {
            var response = await client.GetAsync($"{baseUrl}/v3/api-docs");
            
            if (response.IsSuccessStatusCode)
            {
                result.OpenApiSuccess = true;
            }
            else
            {
                result.OpenApiSuccess = false;
                result.OpenApiError = $"HTTP {(int)response.StatusCode}";
            }
        }
        catch (Exception ex)
        {
            result.OpenApiSuccess = false;
            result.OpenApiError = ex.Message;
        }
    }

    public async Task TestServiceLookup(string baseUrl, AuthConfig authConfig)
    {
        Console.WriteLine("\nTesting Service Lookup...");
        
        using var handler = CreateHttpHandler(authConfig);
        using var client = new HttpClient(handler);
        
        string url = $"{baseUrl}/serviceregistry/service-discovery/lookup?verbose=true";
        
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            AddAuthHeader(request, authConfig);
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            
            var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            
            if (response.IsSuccessStatusCode)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("✓ Service lookup successful!");
                Console.ResetColor();
                
                // Parse and display results
                try
                {
                    var json = JsonDocument.Parse(body);
                    if (json.RootElement.TryGetProperty("count", out var count))
                    {
                        Console.WriteLine($"  Found {count.GetInt32()} service(s)");
                    }
                    
                    if (json.RootElement.TryGetProperty("data", out var data))
                    {
                        foreach (var item in data.EnumerateArray().Take(5))
                        {
                            string? name = item.TryGetProperty("serviceDefinitionName", out var n) 
                                ? n.GetString() : "unknown";
                            string? version = item.TryGetProperty("version", out var v) 
                                ? v.GetString() : "";
                            Console.WriteLine($"    • {name} v{version}");
                        }
                    }
                }
                catch
                {
                    Console.WriteLine($"  Response: {body.Substring(0, Math.Min(200, body.Length))}...");
                }
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Failed: HTTP {(int)response.StatusCode}");
                Console.ResetColor();
                PrintErrorBody(body);
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"✗ Error: {ex.Message}");
            Console.ResetColor();
        }
    }

    public async Task TestSystemLookup(string baseUrl, AuthConfig authConfig)
    {
        Console.WriteLine("\nTesting System Lookup...");
        
        using var handler = CreateHttpHandler(authConfig);
        using var client = new HttpClient(handler);
        
        string url = $"{baseUrl}/serviceregistry/system-discovery/lookup";
        
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            AddAuthHeader(request, authConfig);
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            
            var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            
            if (response.IsSuccessStatusCode)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("✓ System lookup successful!");
                Console.ResetColor();
                
                try
                {
                    var json = JsonDocument.Parse(body);
                    if (json.RootElement.TryGetProperty("count", out var count))
                    {
                        Console.WriteLine($"  Found {count.GetInt32()} system(s)");
                    }
                    
                    if (json.RootElement.TryGetProperty("data", out var data))
                    {
                        foreach (var item in data.EnumerateArray().Take(5))
                        {
                            string? name = item.TryGetProperty("name", out var n) 
                                ? n.GetString() : "unknown";
                            Console.WriteLine($"    • {name}");
                        }
                    }
                }
                catch
                {
                    Console.WriteLine($"  Response: {body.Substring(0, Math.Min(200, body.Length))}...");
                }
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Failed: HTTP {(int)response.StatusCode}");
                Console.ResetColor();
                PrintErrorBody(body);
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"✗ Error: {ex.Message}");
            Console.ResetColor();
        }
    }

    public async Task TestManagementEndpoint(string baseUrl, AuthConfig authConfig)
    {
        Console.WriteLine("\nTesting Management Endpoint (requires Sysop access)...");
        
        // For management, we may need to use Sysop
        var mgmtConfig = new AuthConfig
        {
            Method = authConfig.Method,
            CertificatePath = authConfig.CertificatePath,
            CertificatePassword = authConfig.CertificatePassword,
            TruststorePath = authConfig.TruststorePath,
            TruststorePassword = authConfig.TruststorePassword,
            Token = authConfig.Token
        };
        
        if (authConfig.Method == AuthenticationMethod.Declared)
        {
            Console.Write("  Use Sysop for management access? [Y/n]: ");
            var useSysop = Console.ReadLine()?.Trim().ToLower();
            if (useSysop != "n")
            {
                mgmtConfig.SystemName = "Sysop";
            }
            else
            {
                mgmtConfig.SystemName = authConfig.SystemName;
            }
        }
        
        using var handler = CreateHttpHandler(mgmtConfig);
        using var client = new HttpClient(handler);
        
        string url = $"{baseUrl}/serviceregistry/mgmt/systems/query";
        
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            AddAuthHeader(request, mgmtConfig);
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            
            var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            
            if (response.IsSuccessStatusCode)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("✓ Management endpoint accessible!");
                Console.ResetColor();
                
                try
                {
                    var json = JsonDocument.Parse(body);
                    if (json.RootElement.TryGetProperty("count", out var count))
                    {
                        Console.WriteLine($"  Found {count.GetInt32()} registered system(s)");
                    }
                }
                catch
                {
                    Console.WriteLine($"  Response received");
                }
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"✗ Failed: HTTP {(int)response.StatusCode}");
                Console.ResetColor();
                PrintErrorBody(body);
                
                if ((int)response.StatusCode == 403)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("\n  Tip: Management endpoints require Sysop access or whitelist entry.");
                    Console.WriteLine("  Add to application.properties: management.whitelist=your-system");
                    Console.ResetColor();
                }
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"✗ Error: {ex.Message}");
            Console.ResetColor();
        }
    }

    private HttpClientHandler CreateHttpHandler(AuthConfig authConfig)
    {
        var handler = new HttpClientHandler();
        
        if (authConfig.Method == AuthenticationMethod.Certificate)
        {
            // Load client certificate
            if (!string.IsNullOrEmpty(authConfig.CertificatePath))
            {
                try
                {
                    var cert = new X509Certificate2(
                        authConfig.CertificatePath, 
                        authConfig.CertificatePassword,
                        X509KeyStorageFlags.MachineKeySet);
                    
                    handler.ClientCertificates.Add(cert);
                    Console.WriteLine($"  Loaded client certificate: {cert.Subject}");
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"  Failed to load certificate: {ex.Message}");
                    Console.ResetColor();
                }
            }
            
            // Configure server certificate validation
            if (!string.IsNullOrEmpty(authConfig.TruststorePath))
            {
                var truststore = new X509Certificate2Collection();
                truststore.Import(authConfig.TruststorePath, 
                    authConfig.TruststorePassword, 
                    X509KeyStorageFlags.MachineKeySet);
                
                handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
                {
                    if (errors == SslPolicyErrors.None)
                        return true;
                    
                    // Check if server cert is in truststore
                    if (cert != null)
                    {
                        foreach (X509Certificate2 trusted in truststore)
                        {
                            if (cert.Thumbprint == trusted.Thumbprint)
                                return true;
                        }
                    }
                    
                    // For development, allow self-signed
                    return true;
                };
            }
            else
            {
                // Allow self-signed certificates for testing
                handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
            }
        }
        else
        {
            // For non-certificate auth, accept all server certificates (development)
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
        }
        
        return handler;
    }

    private void AddAuthHeader(HttpRequestMessage request, AuthConfig authConfig)
    {
        string authHeader = authConfig.GetAuthorizationHeader();
        if (!string.IsNullOrEmpty(authHeader))
        {
            request.Headers.TryAddWithoutValidation("Authorization", authHeader);
        }
    }

    private void PrintErrorBody(string body)
    {
        if (string.IsNullOrEmpty(body)) return;
        
        try
        {
            var json = JsonDocument.Parse(body);
            if (json.RootElement.TryGetProperty("errorMessage", out var msg))
            {
                Console.WriteLine($"  Message: {msg.GetString()}");
            }
        }
        catch
        {
            if (body.Length < 200)
            {
                Console.WriteLine($"  Response: {body}");
            }
        }
    }
}
