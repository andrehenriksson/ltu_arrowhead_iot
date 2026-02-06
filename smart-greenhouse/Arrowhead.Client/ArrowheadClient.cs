using System.Net.Http.Json;
using System.Text.Json;
using Arrowhead.Client.Constants;
using Arrowhead.Client.Dto.Authorization;
using Arrowhead.Client.Dto.Device;
using Arrowhead.Client.Dto.Orchestration;
using Arrowhead.Client.Dto.Service;
using Arrowhead.Client.Dto.System;
using Arrowhead.Client.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Arrowhead.Client;

/// <summary>
/// Client service for interacting with Arrowhead v5.2 core systems.
/// Provides methods for device/system/service registration, orchestration, and authorization.
/// </summary>
public class ArrowheadClient
{
    private readonly HttpClient _httpClient;
    private readonly ArrowheadSettings _arrowheadSettings;
    private readonly SystemSettings _systemSettings;
    private readonly DeviceSettings? _deviceSettings;
    private readonly CertificateSettings? _certificateSettings;
    private readonly ILogger<ArrowheadClient> _logger;
    private readonly string _protocol;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public ArrowheadClient(
        HttpClient httpClient,
        IOptions<ArrowheadSettings> arrowheadSettings,
        IOptions<SystemSettings> systemSettings,
        ILogger<ArrowheadClient> logger,
        IOptions<DeviceSettings>? deviceSettings = null,
        IOptions<CertificateSettings>? certificateSettings = null)
    {
        _httpClient = httpClient;
        _arrowheadSettings = arrowheadSettings.Value;
        _systemSettings = systemSettings.Value;
        _deviceSettings = deviceSettings?.Value;
        _certificateSettings = certificateSettings?.Value;
        _logger = logger;
        _protocol = _arrowheadSettings.SslEnabled ? "https" : "http";
        
        if (_arrowheadSettings.SslEnabled)
        {
            _logger.LogInformation("SSL enabled with certificate authentication");
        }
        
        if (_arrowheadSettings.AuthenticationPolicy == AuthenticationPolicy.Declared)
        {
            _logger.LogInformation("Using declared authentication with system name: {SystemName}", 
                _systemSettings.SystemName);
        }
    }

    /// <summary>
    /// Gets whether SSL is enabled for core system communication.
    /// </summary>
    public bool IsSslEnabled => _arrowheadSettings.SslEnabled;
    
    /// <summary>
    /// Gets the current authentication policy.
    /// </summary>
    public AuthenticationPolicy AuthenticationPolicy => _arrowheadSettings.AuthenticationPolicy;

    /// <summary>
    /// Gets the orchestration type (SimpleStore or Dynamic).
    /// </summary>
    public string OrchestrationType => _arrowheadSettings.OrchestrationType;

    /// <summary>
    /// Gets the configured authorized consumers list.
    /// </summary>
    public IReadOnlyList<string> AuthorizedConsumers => _arrowheadSettings.AuthorizedConsumers;

    /// <summary>
    /// Gets the system settings.
    /// </summary>
    public SystemSettings SystemSettings => _systemSettings;

    /// <summary>
    /// Gets the device settings (if configured).
    /// </summary>
    public DeviceSettings? DeviceSettings => _deviceSettings;

    /// <summary>
    /// Gets the interface template name based on SSL mode.
    /// </summary>
    public string GetInterfaceTemplate() =>
        _arrowheadSettings.SslEnabled ? InterfaceConstants.InterfaceTemplateHttps : InterfaceConstants.InterfaceTemplateHttp;

    /// <summary>
    /// Gets the security policy based on SSL mode.
    /// </summary>
    public string GetSecurityPolicy() =>
        _arrowheadSettings.SslEnabled ? InterfaceConstants.PolicyCertAuth : InterfaceConstants.PolicyNone;

    /// <summary>
    /// Gets the protocol string for interfaces.
    /// </summary>
    public string GetProtocol() => 
        _arrowheadSettings.SslEnabled ? InterfaceConstants.ProtocolHttps : InterfaceConstants.ProtocolHttp;

    // ============================================================================
    // HTTP Request Helpers
    // ============================================================================

    /// <summary>
    /// Creates an HttpRequestMessage with appropriate authentication headers.
    /// </summary>
    private HttpRequestMessage CreateAuthenticatedRequest(HttpMethod method, string url)
    {
        var request = new HttpRequestMessage(method, url);
        AddAuthenticationHeader(request);
        return request;
    }

    /// <summary>
    /// Adds authentication header based on the configured authentication policy.
    /// </summary>
    private void AddAuthenticationHeader(HttpRequestMessage request)
    {
        switch (_arrowheadSettings.AuthenticationPolicy)
        {
            case AuthenticationPolicy.Declared:
                var authValue = $"SYSTEM//{_systemSettings.SystemName}";
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authValue);
                _logger.LogDebug("Added declared auth header: Bearer {AuthValue}", authValue);
                break;
                
            case AuthenticationPolicy.Outsourced:
                _logger.LogWarning("Outsourced authentication not yet implemented");
                break;
                
            case AuthenticationPolicy.Certificate:
                // Certificate auth is handled at the HttpClient level via mTLS
                break;
                
            case AuthenticationPolicy.None:
                // No authentication
                break;
        }
    }

    /// <summary>
    /// Sends a POST request with authentication and JSON body.
    /// </summary>
    private async Task<HttpResponseMessage> PostWithAuthAsync<TRequest>(string url, TRequest content)
    {
        var request = CreateAuthenticatedRequest(HttpMethod.Post, url);
        request.Content = JsonContent.Create(content, options: JsonOptions);
        return await _httpClient.SendAsync(request);
    }

    /// <summary>
    /// Sends a DELETE request with authentication.
    /// </summary>
    private async Task<HttpResponseMessage> DeleteWithAuthAsync(string url)
    {
        var request = CreateAuthenticatedRequest(HttpMethod.Delete, url);
        return await _httpClient.SendAsync(request);
    }

    // ============================================================================
    // Device Discovery API (ah5)
    // ============================================================================

    /// <summary>
    /// Look up a device by name.
    /// </summary>
    public async Task<DeviceResponseDto?> LookupDeviceAsync(string deviceName)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/device-discovery/lookup";
        
        _logger.LogInformation("Looking up device '{DeviceName}' at {Url}", deviceName, url);

        var request = new DeviceLookupRequestDto
        {
            DeviceNames = new List<string> { deviceName }
        };

        try
        {
            var response = await PostWithAuthAsync(url, request);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DeviceLookupResponseDto>(JsonOptions);
                var device = result?.Devices?.FirstOrDefault();
                if (device != null)
                {
                    _logger.LogInformation("Device '{DeviceName}' found in registry", deviceName);
                    return device;
                }
                else
                {
                    _logger.LogInformation("Device '{DeviceName}' not found in registry", deviceName);
                    return null;
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("Device lookup returned {Status}: {Error}", response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error looking up device '{DeviceName}'", deviceName);
            return null;
        }
    }

    /// <summary>
    /// Ensures a device is registered. Looks up first; only registers if not found.
    /// </summary>
    public async Task<DeviceResponseDto?> EnsureDeviceRegisteredAsync(DeviceRequestDto request)
    {
        var existing = await LookupDeviceAsync(request.Name);
        if (existing != null)
        {
            _logger.LogInformation("Device '{DeviceName}' already exists, skipping registration", request.Name);
            return existing;
        }

        _logger.LogInformation("Device '{DeviceName}' not found, proceeding with registration", request.Name);
        return await RegisterDeviceAsync(request);
    }

    /// <summary>
    /// Register a device with the Service Registry.
    /// </summary>
    public async Task<DeviceResponseDto?> RegisterDeviceAsync(DeviceRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/device-discovery/register";
        
        _logger.LogInformation("Registering device '{DeviceName}' at {Url}", request.Name, url);
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DeviceResponseDto>(JsonOptions);
                _logger.LogInformation("Device '{DeviceName}' registered successfully", request.Name);
                return result;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to register device. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering device '{DeviceName}'", request.Name);
            throw;
        }
    }

    /// <summary>
    /// Revoke (unregister) a device from the Service Registry.
    /// </summary>
    public async Task RevokeDeviceAsync(string deviceName)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/device-discovery/revoke?deviceName={Uri.EscapeDataString(deviceName)}";

        _logger.LogInformation("Revoking device '{DeviceName}'", deviceName);

        try
        {
            var response = await DeleteWithAuthAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Device '{DeviceName}' revoked successfully", deviceName);
            }
            else
            {
                _logger.LogWarning("Failed to revoke device. Status: {Status}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking device '{DeviceName}'", deviceName);
        }
    }

    // ============================================================================
    // System Discovery API (ah5)
    // ============================================================================

    /// <summary>
    /// Look up a system by name.
    /// </summary>
    public async Task<SystemResponseDto?> LookupSystemAsync(string systemName)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/system-discovery/lookup";
        
        _logger.LogInformation("Looking up system '{SystemName}' at {Url}", systemName, url);

        var request = new SystemLookupRequestDto
        {
            SystemNames = new List<string> { systemName }
        };

        try
        {
            var response = await PostWithAuthAsync(url, request);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<SystemLookupResponseDto>(JsonOptions);
                var system = result?.Systems?.FirstOrDefault();
                if (system != null)
                {
                    _logger.LogInformation("System '{SystemName}' found in registry", systemName);
                    return system;
                }
                else
                {
                    _logger.LogInformation("System '{SystemName}' not found in registry", systemName);
                    return null;
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogDebug("System lookup returned {Status}: {Error}", response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error looking up system '{SystemName}'", systemName);
            return null;
        }
    }

    /// <summary>
    /// Ensures a system is registered. Looks up first; only registers if not found.
    /// </summary>
    public async Task<SystemResponseDto?> EnsureSystemRegisteredAsync(SystemRegisterRequestDto request, string systemName)
    {
        var existing = await LookupSystemAsync(systemName);
        if (existing != null)
        {
            _logger.LogInformation("System '{SystemName}' already exists, skipping registration", systemName);
            return existing;
        }

        _logger.LogInformation("System '{SystemName}' not found, proceeding with registration", systemName);
        return await RegisterSystemAsync(request);
    }

    /// <summary>
    /// Register a system with the Service Registry.
    /// </summary>
    public async Task<SystemResponseDto?> RegisterSystemAsync(SystemRegisterRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/system-discovery/register";
        
        _logger.LogInformation("Registering system at {Url}", url);
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<SystemResponseDto>(JsonOptions);
                _logger.LogInformation("System registered successfully as '{SystemName}'", result?.Name);
                return result;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to register system. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering system");
            throw;
        }
    }

    /// <summary>
    /// Revoke (unregister) a system from the Service Registry.
    /// </summary>
    public async Task RevokeSystemAsync(string systemName)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/system-discovery/revoke?systemName={Uri.EscapeDataString(systemName)}";

        _logger.LogInformation("Revoking system '{SystemName}'", systemName);

        try
        {
            var response = await DeleteWithAuthAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("System '{SystemName}' revoked successfully", systemName);
            }
            else
            {
                _logger.LogWarning("Failed to revoke system. Status: {Status}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking system '{SystemName}'", systemName);
        }
    }

    // ============================================================================
    // Service Discovery API (ah5)
    // ============================================================================

    /// <summary>
    /// Register a service instance with the Service Registry.
    /// </summary>
    public async Task<ServiceInstanceResponseDto?> RegisterServiceInstanceAsync(ServiceInstanceCreateRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/service-discovery/register";
        
        _logger.LogInformation("Registering service instance '{ServiceDefinition}' at {Url}", 
            request.ServiceDefinitionName, url);
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ServiceInstanceResponseDto>(JsonOptions);
                _logger.LogInformation("Service instance '{ServiceDefinition}' created with ID {InstanceId}", 
                    request.ServiceDefinitionName, result?.InstanceId);
                return result;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to create service instance. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating service instance '{ServiceDefinition}'", request.ServiceDefinitionName);
            throw;
        }
    }

    /// <summary>
    /// Revoke (unregister) a service instance from the Service Registry.
    /// </summary>
    public async Task RevokeServiceInstanceAsync(string instanceId)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/service-discovery/revoke?instanceId={Uri.EscapeDataString(instanceId)}";

        _logger.LogInformation("Revoking service instance '{InstanceId}'", instanceId);

        try
        {
            var response = await DeleteWithAuthAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Service instance '{InstanceId}' revoked successfully", instanceId);
            }
            else
            {
                _logger.LogWarning("Failed to revoke service instance. Status: {Status}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking service instance '{InstanceId}'", instanceId);
        }
    }

    /// <summary>
    /// Lookup service instances.
    /// </summary>
    public async Task<ServiceInstanceLookupResponseDto?> LookupServiceInstancesAsync(ServiceInstanceLookupRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.ServiceRegistryAddress}:{_arrowheadSettings.ServiceRegistryPort}/serviceregistry/service-discovery/lookup";
        
        _logger.LogInformation("Looking up service instances");
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ServiceInstanceLookupResponseDto>(JsonOptions);
                _logger.LogInformation("Lookup returned {Count} service instance(s)", 
                    result?.ServiceInstances.Count ?? 0);
                return result;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Lookup failed. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during service instance lookup");
            throw;
        }
    }

    // ============================================================================
    // Orchestration API (ah5)
    // ============================================================================

    /// <summary>
    /// Request orchestration (pull-based).
    /// </summary>
    public async Task<OrchestrationResponseDto?> OrchestratePullAsync(OrchestrationRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.OrchestratorAddress}:{_arrowheadSettings.OrchestratorPort}/serviceorchestration/orchestration/pull";

        _logger.LogInformation("Requesting orchestration for '{ServiceDefinition}' at {Url}", 
            request.ServiceRequirement.ServiceDefinition, url);
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<OrchestrationResponseDto>(JsonOptions);
                _logger.LogInformation("Orchestration returned {Count} result(s)", 
                    result?.Results.Count ?? 0);
                return result;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Orchestration failed. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during orchestration");
            throw;
        }
    }

    /// <summary>
    /// Subscribe to orchestration (push-based).
    /// </summary>
    public async Task<string?> OrchestrateSubscribeAsync(OrchestrationSubscriptionRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.OrchestratorAddress}:{_arrowheadSettings.OrchestratorPort}/serviceorchestration/orchestration/subscribe";

        _logger.LogInformation("Subscribing to orchestration for '{ServiceDefinition}'", 
            request.OrchestrationRequest.ServiceRequirement.ServiceDefinition);
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);

            if (response.IsSuccessStatusCode)
            {
                var subscriptionId = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Subscribed successfully with ID: {SubscriptionId}", subscriptionId);
                return subscriptionId;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Subscription failed. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during orchestration subscription");
            throw;
        }
    }

    /// <summary>
    /// Unsubscribe from orchestration.
    /// </summary>
    public async Task OrchestrateUnsubscribeAsync(string subscriptionId)
    {
        var url = $"{_protocol}://{_arrowheadSettings.OrchestratorAddress}:{_arrowheadSettings.OrchestratorPort}/serviceorchestration/orchestration/unsubscribe/{Uri.EscapeDataString(subscriptionId)}";

        _logger.LogInformation("Unsubscribing from orchestration: {SubscriptionId}", subscriptionId);

        try
        {
            var response = await DeleteWithAuthAsync(url);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Unsubscribed successfully");
            }
            else
            {
                _logger.LogWarning("Failed to unsubscribe. Status: {Status}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during orchestration unsubscribe");
        }
    }

    // ============================================================================
    // Simple Store Management API (ah5)
    // ============================================================================

    /// <summary>
    /// Create orchestration store entries.
    /// </summary>
    public async Task<OrchestrationSimpleStoreListResponseDto?> CreateOrchestrationStoreEntriesAsync(
        OrchestrationSimpleStoreListRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.OrchestratorAddress}:{_arrowheadSettings.OrchestratorPort}/serviceorchestration/orchestration/mgmt/simple-store/create";

        _logger.LogInformation("Creating {Count} orchestration store entries at {Url}", 
            request.Candidates.Count, url);
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<OrchestrationSimpleStoreListResponseDto>(JsonOptions);
                _logger.LogInformation("Created {Count} orchestration store entries", 
                    result?.Entries.Count ?? 0);
                return result;
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Simple Store management API not found. You may be running Dynamic Orchestration.");
                return null;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to create orchestration store entries. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating orchestration store entries");
            throw;
        }
    }

    /// <summary>
    /// Helper to create a single orchestration store entry.
    /// </summary>
    public async Task<OrchestrationSimpleStoreResponseDto?> CreateOrchestrationStoreEntryAsync(
        string consumerSystemName,
        string serviceInstanceId,
        int priority = 1)
    {
        var request = new OrchestrationSimpleStoreListRequestDto
        {
            Candidates = new List<OrchestrationSimpleStoreRequestDto>
            {
                new OrchestrationSimpleStoreRequestDto
                {
                    Consumer = consumerSystemName,
                    ServiceInstanceId = serviceInstanceId,
                    Priority = priority
                }
            }
        };

        var result = await CreateOrchestrationStoreEntriesAsync(request);
        return result?.Entries.FirstOrDefault();
    }

    // ============================================================================
    // Consumer Authorization API (ah5)
    // ============================================================================

    /// <summary>
    /// Grant authorization at management level.
    /// </summary>
    public async Task<AuthorizationPolicyListResponseDto?> GrantAuthorizationMgmtAsync(
        AuthorizationMgmtGrantListRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.AuthorizationAddress}:{_arrowheadSettings.AuthorizationPort}/consumerauthorization/authorization/mgmt/grant";

        _logger.LogInformation("Creating {Count} authorization grants at {Url}", 
            request.List.Count, url);
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<AuthorizationPolicyListResponseDto>(JsonOptions);
                _logger.LogInformation("Created {Count} authorization policies", 
                    result?.Entries.Count ?? 0);
                return result;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to create authorization grants. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating authorization grants");
            throw;
        }
    }

    /// <summary>
    /// Grant authorization at provider level (called by providers).
    /// </summary>
    public async Task<AuthorizationPolicyResponseDto?> GrantAuthorizationProviderAsync(
        AuthorizationGrantRequestDto request)
    {
        var url = $"{_protocol}://{_arrowheadSettings.AuthorizationAddress}:{_arrowheadSettings.AuthorizationPort}/consumerauthorization/authorization/grant";

        _logger.LogInformation("Creating provider-level authorization grant for '{Target}' at {Url}", 
            request.Target, url);
        _logger.LogDebug("Request: {Request}", JsonSerializer.Serialize(request, JsonOptions));

        try
        {
            var response = await PostWithAuthAsync(url, request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<AuthorizationPolicyResponseDto>(JsonOptions);
                _logger.LogInformation("Created provider-level authorization policy for '{Target}'", 
                    request.Target);
                return result;
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                
                // Check if grant already exists - this is not a failure, just continue
                if (response.StatusCode == System.Net.HttpStatusCode.BadRequest && 
                    error.Contains("already existing"))
                {
                    _logger.LogInformation("Authorization grant for '{Target}' already exists, continuing", 
                        request.Target);
                    // Return a placeholder response indicating success
                    return new AuthorizationPolicyResponseDto();
                }
                
                _logger.LogWarning("Failed to create provider authorization grant. Status: {Status}, Error: {Error}", 
                    response.StatusCode, error);
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating provider authorization grant");
            throw;
        }
    }

    /// <summary>
    /// Helper to create a simple authorization grant that allows ALL consumers.
    /// </summary>
    public async Task<AuthorizationPolicyResponseDto?> GrantAuthorizationForAllAsync(
        string serviceDefinitionName,
        string? providerName = null,
        string? description = null)
    {
        if (string.IsNullOrEmpty(providerName))
        {
            var providerRequest = new AuthorizationGrantRequestDto
            {
                Cloud = "LOCAL",
                TargetType = AuthorizationTargetType.ServiceDef,
                Target = serviceDefinitionName,
                Description = description ?? $"Allow all consumers to access {serviceDefinitionName}",
                DefaultPolicy = new AuthorizationPolicyRequestDto
                {
                    PolicyType = AuthorizationPolicyType.All
                }
            };

            return await GrantAuthorizationProviderAsync(providerRequest);
        }
        else
        {
            var mgmtRequest = new AuthorizationMgmtGrantListRequestDto
            {
                List = new List<AuthorizationMgmtGrantRequestDto>
                {
                    new AuthorizationMgmtGrantRequestDto
                    {
                        Cloud = "LOCAL",
                        Provider = providerName,
                        TargetType = AuthorizationTargetType.ServiceDef,
                        Target = serviceDefinitionName,
                        Description = description ?? $"Allow all consumers to access {serviceDefinitionName} from {providerName}",
                        DefaultPolicy = new AuthorizationPolicyRequestDto
                        {
                            PolicyType = AuthorizationPolicyType.All
                        }
                    }
                }
            };

            var result = await GrantAuthorizationMgmtAsync(mgmtRequest);
            return result?.Entries.FirstOrDefault();
        }
    }

    /// <summary>
    /// Helper to create an authorization grant that allows specific consumers (whitelist).
    /// </summary>
    public async Task<AuthorizationPolicyResponseDto?> GrantAuthorizationForConsumersAsync(
        string serviceDefinitionName,
        List<string> consumerSystemNames,
        string? description = null)
    {
        var request = new AuthorizationGrantRequestDto
        {
            Cloud = "LOCAL",
            TargetType = AuthorizationTargetType.ServiceDef,
            Target = serviceDefinitionName,
            Description = description ?? $"Allow specific consumers to access {serviceDefinitionName}",
            DefaultPolicy = new AuthorizationPolicyRequestDto
            {
                PolicyType = AuthorizationPolicyType.Whitelist,
                PolicyList = consumerSystemNames
            }
        };

        return await GrantAuthorizationProviderAsync(request);
    }

    // ============================================================================
    // Service Consumption
    // ============================================================================

    /// <summary>
    /// Consume a service via HTTP using orchestration result.
    /// </summary>
    public async Task<TResponse?> ConsumeServiceAsync<TResponse>(
        OrchestrationResultDto orchestrationResult,
        HttpMethod method,
        object? requestBody = null,
        Dictionary<string, string>? queryParams = null)
    {
        var baseUrl = BuildServiceUrl(orchestrationResult);
        
        if (queryParams?.Count > 0)
        {
            var queryString = string.Join("&", queryParams.Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value)}"));
            baseUrl = $"{baseUrl}?{queryString}";
        }

        _logger.LogInformation("Consuming service at {Url}", baseUrl);

        var request = new HttpRequestMessage(method, baseUrl);
        
        var interfaceTemplate = GetInterfaceTemplate();
        if (orchestrationResult.AuthorizationTokens?.TryGetValue(interfaceTemplate, out var tokenDict) == true)
        {
            var tokenEntry = tokenDict.Values.FirstOrDefault();
            if (tokenEntry != null)
            {
                request.Headers.Add("Authorization", $"Bearer {tokenEntry.Token}");
            }
        }

        if (requestBody != null && (method == HttpMethod.Post || method == HttpMethod.Put))
        {
            request.Content = JsonContent.Create(requestBody, options: JsonOptions);
        }

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions);
    }

    /// <summary>
    /// Build service URL from orchestration result interfaces.
    /// </summary>
    private string BuildServiceUrl(OrchestrationResultDto result)
    {
        var preferredTemplate = GetInterfaceTemplate();
        var iface = result.Interfaces.FirstOrDefault(i => 
            i.TemplateName.Equals(preferredTemplate, StringComparison.OrdinalIgnoreCase))
            ?? result.Interfaces.FirstOrDefault();

        if (iface == null)
        {
            throw new InvalidOperationException($"No interface found for service {result.ServiceDefinition}");
        }

        var port = iface.Properties.TryGetValue(InterfaceProperties.AccessPort, out var portVal) 
            ? portVal?.ToString() ?? "8080" 
            : "8080";
        
        var basePath = iface.Properties.TryGetValue(InterfaceProperties.BasePath, out var basePathVal) 
            ? basePathVal?.ToString() ?? "" 
            : "";

        string host = result.ProviderName;
        if (iface.Properties.TryGetValue(InterfaceProperties.AccessAddresses, out var addressesVal))
        {
            if (addressesVal is System.Text.Json.JsonElement jsonElement && jsonElement.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                var firstAddress = jsonElement.EnumerateArray().FirstOrDefault();
                if (firstAddress.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    host = firstAddress.GetString() ?? host;
                }
            }
            else if (addressesVal is List<string> addressList && addressList.Count > 0)
            {
                host = addressList[0];
            }
        }

        var protocol = iface.TemplateName.Contains("https", StringComparison.OrdinalIgnoreCase) ? "https" : "http";
        
        return $"{protocol}://{host}:{port}{basePath}";
    }

    // ============================================================================
    // Helper Methods
    // ============================================================================

    /// <summary>
    /// Creates a standard service interface request for HTTP-based services.
    /// </summary>
    public ServiceInstanceInterfaceRequestDto CreateHttpInterface(
        List<string> accessAddresses,
        int accessPort,
        string basePath,
        Dictionary<string, object>? operations = null)
    {
        var properties = new Dictionary<string, object>
        {
            [InterfaceProperties.AccessAddresses] = accessAddresses,
            [InterfaceProperties.AccessPort] = accessPort,
            [InterfaceProperties.BasePath] = basePath
        };

        if (operations != null)
        {
            properties[InterfaceProperties.Operations] = operations;
        }

        return new ServiceInstanceInterfaceRequestDto
        {
            TemplateName = GetInterfaceTemplate(),
            Protocol = GetProtocol(),
            Policy = GetSecurityPolicy(),
            Properties = properties
        };
    }

    /// <summary>
    /// Creates device request from settings.
    /// </summary>
    public DeviceRequestDto GetDeviceRequest()
    {
        if (_deviceSettings == null)
        {
            throw new InvalidOperationException("Device settings not configured");
        }

        return new DeviceRequestDto
        {
            Name = _deviceSettings.DeviceName,
            Addresses = _deviceSettings.Addresses,
            Metadata = _deviceSettings.Metadata
        };
    }

    /// <summary>
    /// Creates system registration request from settings.
    /// </summary>
    public SystemRegisterRequestDto GetSystemRegisterRequest()
    {
        return new SystemRegisterRequestDto
        {
            Addresses = _systemSettings.Addresses,
            Version = _systemSettings.Version,
            Metadata = _systemSettings.Metadata,
            DeviceName = _deviceSettings?.DeviceName
        };
    }
}
