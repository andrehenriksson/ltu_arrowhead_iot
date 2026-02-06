using System.Net.Http.Json;
using System.Text.Json;
using Arrowhead.Client;
using Arrowhead.Client.Dto.Device;
using Arrowhead.Client.Dto.System;
using Arrowhead.Client.Dto.Service;
using Arrowhead.Client.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArrowheadPortal.Core.Services;

/// <summary>
/// Extended Arrowhead client for management portal operations.
/// Provides access to management-level APIs that are not available in the standard ArrowheadClient.
/// </summary>
public class ArrowheadManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ArrowheadSettings _settings;
    private readonly SystemSettings _systemSettings;
    private readonly ILogger<ArrowheadManagementService> _logger;
    private readonly string _protocol;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public ArrowheadManagementService(
        HttpClient httpClient,
        IOptions<ArrowheadSettings> settings,
        IOptions<SystemSettings> systemSettings,
        ILogger<ArrowheadManagementService> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _systemSettings = systemSettings.Value;
        _logger = logger;
        _protocol = _settings.SslEnabled ? "https" : "http";
    }

    private string ServiceRegistryBaseUrl => $"{_protocol}://{_settings.ServiceRegistryAddress}:{_settings.ServiceRegistryPort}/serviceregistry";
    private string AuthorizationBaseUrl => $"{_protocol}://{_settings.AuthorizationAddress}:{_settings.AuthorizationPort}/consumerauthorization";
    private string OrchestrationBaseUrl => $"{_protocol}://{_settings.OrchestratorAddress}:{_settings.OrchestratorPort}/serviceorchestration";

    private HttpRequestMessage CreateAuthenticatedRequest(HttpMethod method, string url)
    {
        var request = new HttpRequestMessage(method, url);
        
        if (_settings.AuthenticationPolicy == AuthenticationPolicy.Declared)
        {
            var authValue = $"SYSTEM//{_systemSettings.SystemName}";
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authValue);
            _logger.LogDebug("Added declared auth header: Bearer {AuthValue}", authValue);
        }
        
        return request;
    }

    private async Task<HttpResponseMessage> PostWithAuthAsync<TRequest>(string url, TRequest? content)
    {
        var request = CreateAuthenticatedRequest(HttpMethod.Post, url);
        if (content != null)
        {
            request.Content = JsonContent.Create(content, options: JsonOptions);
        }
        return await _httpClient.SendAsync(request);
    }

    private async Task<HttpResponseMessage> DeleteWithAuthAsync(string url)
    {
        var request = CreateAuthenticatedRequest(HttpMethod.Delete, url);
        return await _httpClient.SendAsync(request);
    }

    // ============================================================================
    // Service Registry Management API - Systems
    // ============================================================================

    /// <summary>
    /// Query all systems using management API.
    /// POST /serviceregistry/mgmt/systems/query
    /// </summary>
    public async Task<SystemQueryResponseDto> QuerySystemsAsync(SystemQueryRequestDto? request = null)
    {
        var url = $"{ServiceRegistryBaseUrl}/mgmt/systems/query";
        _logger.LogInformation("Querying systems at {Url}", url);

        try
        {
            var response = await PostWithAuthAsync(url, request ?? new SystemQueryRequestDto());
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<SystemQueryResponseDto>(JsonOptions);
                _logger.LogInformation("Query returned {Count} systems", result?.Systems.Count ?? 0);
                return result ?? new SystemQueryResponseDto();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Query systems failed. Status: {Status}, Error: {Error}", response.StatusCode, error);
                return new SystemQueryResponseDto();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying systems");
            return new SystemQueryResponseDto();
        }
    }

    /// <summary>
    /// Delete systems using management API.
    /// DELETE /serviceregistry/mgmt/systems?names=...
    /// </summary>
    public async Task<bool> DeleteSystemsAsync(IEnumerable<string> names)
    {
        var queryString = string.Join("&", names.Select(n => $"names={Uri.EscapeDataString(n)}"));
        var url = $"{ServiceRegistryBaseUrl}/mgmt/systems?{queryString}";
        _logger.LogInformation("Deleting systems at {Url}", url);

        try
        {
            var response = await DeleteWithAuthAsync(url);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting systems");
            return false;
        }
    }

    // ============================================================================
    // Service Registry Management API - Devices
    // ============================================================================

    /// <summary>
    /// Query all devices using management API.
    /// POST /serviceregistry/mgmt/devices/query
    /// </summary>
    public async Task<DeviceQueryResponseDto> QueryDevicesAsync(DeviceQueryRequestDto? request = null)
    {
        var url = $"{ServiceRegistryBaseUrl}/mgmt/devices/query";
        _logger.LogInformation("Querying devices at {Url}", url);

        try
        {
            var response = await PostWithAuthAsync(url, request ?? new DeviceQueryRequestDto());
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<DeviceQueryResponseDto>(JsonOptions);
                _logger.LogInformation("Query returned {Count} devices", result?.Devices.Count ?? 0);
                return result ?? new DeviceQueryResponseDto();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Query devices failed. Status: {Status}, Error: {Error}", response.StatusCode, error);
                return new DeviceQueryResponseDto();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying devices");
            return new DeviceQueryResponseDto();
        }
    }

    /// <summary>
    /// Delete devices using management API.
    /// DELETE /serviceregistry/mgmt/devices?names=...
    /// </summary>
    public async Task<bool> DeleteDevicesAsync(IEnumerable<string> names)
    {
        var queryString = string.Join("&", names.Select(n => $"names={Uri.EscapeDataString(n)}"));
        var url = $"{ServiceRegistryBaseUrl}/mgmt/devices?{queryString}";
        _logger.LogInformation("Deleting devices at {Url}", url);

        try
        {
            var response = await DeleteWithAuthAsync(url);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting devices");
            return false;
        }
    }

    // ============================================================================
    // Service Registry Management API - Services
    // ============================================================================

    /// <summary>
    /// Query all service instances using management API.
    /// POST /serviceregistry/mgmt/service-instances/query
    /// Note: This API requires a filter. We use providerNames from all known systems.
    /// </summary>
    public async Task<ServiceInstanceQueryResponseDto> QueryServicesAsync(ServiceInstanceQueryRequestDto? request = null)
    {
        var url = $"{ServiceRegistryBaseUrl}/mgmt/service-instances/query";
        _logger.LogInformation("Querying services at {Url}", url);

        try
        {
            // If no request is provided, we need to get provider names from systems first
            if (request == null || (request.ProviderNames == null && request.ServiceDefinitionNames == null && request.InstanceIds == null))
            {
                // Get all systems to use as provider names
                var systemsResult = await QuerySystemsAsync();
                var providerNames = systemsResult.Systems.Select(s => s.Name).ToList();
                
                if (providerNames.Count == 0)
                {
                    _logger.LogInformation("No systems found, returning empty service instances");
                    return new ServiceInstanceQueryResponseDto();
                }
                
                request = new ServiceInstanceQueryRequestDto { ProviderNames = providerNames };
            }
            
            var response = await PostWithAuthAsync(url, request);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ServiceInstanceQueryResponseDto>(JsonOptions);
                _logger.LogInformation("Query returned {Count} services", result?.ServiceInstances.Count ?? 0);
                return result ?? new ServiceInstanceQueryResponseDto();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Query services failed. Status: {Status}, Error: {Error}", response.StatusCode, error);
                return new ServiceInstanceQueryResponseDto();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying services");
            return new ServiceInstanceQueryResponseDto();
        }
    }

    /// <summary>
    /// Delete service instances using management API.
    /// DELETE /serviceregistry/mgmt/service-instances?serviceInstances=...
    /// </summary>
    public async Task<bool> DeleteServicesAsync(IEnumerable<string> instanceIds)
    {
        var queryString = string.Join("&", instanceIds.Select(id => $"serviceInstances={Uri.EscapeDataString(id)}"));
        var url = $"{ServiceRegistryBaseUrl}/mgmt/service-instances?{queryString}";
        _logger.LogInformation("Deleting services at {Url}", url);

        try
        {
            var response = await DeleteWithAuthAsync(url);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting services");
            return false;
        }
    }

    // ============================================================================
    // Health Checks
    // ============================================================================

    /// <summary>
    /// Check if Service Registry is reachable.
    /// </summary>
    public async Task<bool> CheckServiceRegistryHealthAsync()
    {
        try
        {
            var url = $"{ServiceRegistryBaseUrl}/monitor/echo";
            var request = CreateAuthenticatedRequest(HttpMethod.Get, url);
            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Check if Consumer Authorization is reachable.
    /// </summary>
    public async Task<bool> CheckAuthorizationHealthAsync()
    {
        try
        {
            var url = $"{AuthorizationBaseUrl}/monitor/echo";
            var request = CreateAuthenticatedRequest(HttpMethod.Get, url);
            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Check if Dynamic Orchestration is reachable.
    /// </summary>
    public async Task<bool> CheckOrchestrationHealthAsync()
    {
        try
        {
            var url = $"{OrchestrationBaseUrl}/monitor/echo";
            var request = CreateAuthenticatedRequest(HttpMethod.Get, url);
            var response = await _httpClient.SendAsync(request);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Get settings for display.
    /// </summary>
    public ArrowheadSettings GetSettings() => _settings;

    // ============================================================================
    // Consumer Authorization Management API - Policies
    // ============================================================================

    /// <summary>
    /// Query authorization policies using management API.
    /// POST /consumerauthorization/authorization/mgmt/query
    /// </summary>
    public async Task<AuthorizationPolicyQueryResponseDto> QueryAuthorizationPoliciesAsync(AuthorizationPolicyQueryRequestDto? request = null)
    {
        var url = $"{AuthorizationBaseUrl}/authorization/mgmt/query";
        _logger.LogInformation("Querying authorization policies at {Url}", url);

        try
        {
            var response = await PostWithAuthAsync(url, request ?? new AuthorizationPolicyQueryRequestDto { Level = "MGMT" });
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<AuthorizationPolicyQueryResponseDto>(JsonOptions);
                _logger.LogInformation("Query returned {Count} policies", result?.Count ?? 0);
                return result ?? new AuthorizationPolicyQueryResponseDto();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Query authorization policies failed. Status: {Status}, Error: {Error}", response.StatusCode, error);
                return new AuthorizationPolicyQueryResponseDto();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying authorization policies");
            return new AuthorizationPolicyQueryResponseDto();
        }
    }

    // ============================================================================
    // Consumer Authorization Management API - Tokens
    // ============================================================================

    /// <summary>
    /// Query authorization tokens using management API.
    /// POST /consumerauthorization/authorization/mgmt/token/query
    /// </summary>
    public async Task<AuthorizationTokenQueryResponseDto> QueryAuthorizationTokensAsync(AuthorizationTokenQueryRequestDto? request = null)
    {
        var url = $"{AuthorizationBaseUrl}/authorization/mgmt/token/query";
        _logger.LogInformation("Querying authorization tokens at {Url}", url);

        try
        {
            var response = await PostWithAuthAsync(url, request ?? new AuthorizationTokenQueryRequestDto());
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<AuthorizationTokenQueryResponseDto>(JsonOptions);
                _logger.LogInformation("Query returned {Count} tokens", result?.Count ?? 0);
                return result ?? new AuthorizationTokenQueryResponseDto();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Query authorization tokens failed. Status: {Status}, Error: {Error}", response.StatusCode, error);
                return new AuthorizationTokenQueryResponseDto();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying authorization tokens");
            return new AuthorizationTokenQueryResponseDto();
        }
    }
}

// ============================================================================
// Management API DTOs (extended for query responses)
// ============================================================================

/// <summary>
/// Query request for systems (can be empty for all).
/// </summary>
public class SystemQueryRequestDto
{
    public List<string>? SystemNames { get; set; }
    public List<string>? DeviceNames { get; set; }
    public List<string>? Versions { get; set; }
}

/// <summary>
/// Query response for systems.
/// The API returns "entries" not "systems".
/// </summary>
public class SystemQueryResponseDto
{
    public List<SystemResponseDto> Entries { get; set; } = new();
    public int Count { get; set; }
    
    // Helper property for compatibility
    public List<SystemResponseDto> Systems => Entries;
}

/// <summary>
/// Query request for devices (can be empty for all).
/// </summary>
public class DeviceQueryRequestDto
{
    public List<string>? DeviceNames { get; set; }
}

/// <summary>
/// Query response for devices.
/// The API returns "entries" not "devices".
/// </summary>
public class DeviceQueryResponseDto
{
    public List<DeviceResponseDto> Entries { get; set; } = new();
    public int Count { get; set; }
    
    // Helper property for compatibility
    public List<DeviceResponseDto> Devices => Entries;
}

/// <summary>
/// Query request for service instances.
/// Requires at least one filter: instanceIds, providerNames, or serviceDefinitionNames.
/// </summary>
public class ServiceInstanceQueryRequestDto
{
    public List<string>? InstanceIds { get; set; }
    public List<string>? ServiceDefinitionNames { get; set; }
    public List<string>? ProviderNames { get; set; }
}

/// <summary>
/// Query response for service instances.
/// The API returns "entries" not "serviceInstances".
/// </summary>
public class ServiceInstanceQueryResponseDto
{
    public List<ServiceInstanceResponseDto> Entries { get; set; } = new();
    public int Count { get; set; }
    
    // Helper property for compatibility
    public List<ServiceInstanceResponseDto> ServiceInstances => Entries;
}

// ============================================================================
// Authorization Policy DTOs
// ============================================================================

/// <summary>
/// Query request for authorization policies.
/// </summary>
public class AuthorizationPolicyQueryRequestDto
{
    public string Level { get; set; } = "MGMT";
    public string? TargetType { get; set; }
    public string? Target { get; set; }
    public string? TargetOperation { get; set; }
    public string? Provider { get; set; }
    public AuthorizationPageDto? Pagination { get; set; }
}

/// <summary>
/// Pagination request for authorization APIs.
/// </summary>
public class AuthorizationPageDto
{
    public int Page { get; set; } = 0;
    public int Size { get; set; } = 100;
    public string Direction { get; set; } = "ASC";
    public string SortField { get; set; } = "createdAt";
}

/// <summary>
/// Query response for authorization policies.
/// </summary>
public class AuthorizationPolicyQueryResponseDto
{
    public List<MgmtAuthorizationPolicyDto> Entries { get; set; } = new();
    public int Count { get; set; }
}

/// <summary>
/// Individual authorization policy entry from management API.
/// </summary>
public class MgmtAuthorizationPolicyDto
{
    public string? InstanceId { get; set; }
    public string? Provider { get; set; }
    public string? TargetType { get; set; }
    public string? Target { get; set; }
    public string? TargetOperation { get; set; }
    public List<MgmtAuthorizationRuleDto>? Rules { get; set; }
    public string? CreatedAt { get; set; }
    public string? UpdatedAt { get; set; }
}

/// <summary>
/// Authorization rule within a policy.
/// </summary>
public class MgmtAuthorizationRuleDto
{
    public string? Effect { get; set; }  // ALLOW or DENY
    public MgmtAuthorizationConditionDto? Condition { get; set; }
}

/// <summary>
/// Condition for authorization rule.
/// </summary>
public class MgmtAuthorizationConditionDto
{
    public string? Claim { get; set; }
    public string? Operation { get; set; }
    public string? Value { get; set; }
}

// ============================================================================
// Authorization Token DTOs
// ============================================================================

/// <summary>
/// Query request for authorization tokens.
/// </summary>
public class AuthorizationTokenQueryRequestDto
{
    public string? Requester { get; set; }
    public string? TokenType { get; set; }
    public string? ConsumerCloud { get; set; }
    public string? Consumer { get; set; }
    public string? Provider { get; set; }
    public string? TargetType { get; set; }
    public string? Target { get; set; }
    public AuthorizationPageDto? Pagination { get; set; }
}

/// <summary>
/// Query response for authorization tokens.
/// </summary>
public class AuthorizationTokenQueryResponseDto
{
    public List<MgmtAuthorizationTokenDto> Entries { get; set; } = new();
    public int Count { get; set; }
}

/// <summary>
/// Individual authorization token entry from management API.
/// </summary>
public class MgmtAuthorizationTokenDto
{
    public string? TokenReference { get; set; }
    public string? TokenType { get; set; }
    public string? Requester { get; set; }
    public string? Consumer { get; set; }
    public string? ConsumerCloud { get; set; }
    public string? Provider { get; set; }
    public string? TargetType { get; set; }
    public string? Target { get; set; }
    public string? TargetOperation { get; set; }
    public string? ExpiresAt { get; set; }
    public int? UsageLimit { get; set; }
    public int? UsageCount { get; set; }
    public string? CreatedAt { get; set; }
}
