using System.Net.Http.Json;
using System.Text.Json;
using ArrowheadPortal.Client.Configuration;
using ArrowheadPortal.Client.Models;
using Microsoft.Extensions.Options;

namespace ArrowheadPortal.Client;

/// <summary>
/// HTTP client for Arrowhead 5.2 Service Registry
/// </summary>
public class ServiceRegistryClient
{
    private readonly HttpClient _httpClient;
    private readonly ArrowheadClientOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;

    public ServiceRegistryClient(HttpClient httpClient, IOptions<ArrowheadClientOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        _httpClient.BaseAddress = new Uri(_options.ServiceRegistry.BaseUrl);
        SetAuthorizationHeader();
    }

    private void SetAuthorizationHeader()
    {
        if (_options.Portal.AuthenticationMode == "declared")
        {
            _httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", $"SYSTEM//{_options.Portal.SystemName}");
        }
    }

    #region Monitor

    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"{_options.ServiceRegistry.BasePath}/monitor/echo", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    #endregion

    #region Device Management

    public async Task<DeviceListResponse> QueryDevicesAsync(DeviceQueryRequest? request = null, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/devices/query",
            request ?? new DeviceQueryRequest(),
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DeviceListResponse>(_jsonOptions, cancellationToken)
            ?? new DeviceListResponse([], 0);
    }

    public async Task<DeviceListResponse> CreateDevicesAsync(DeviceListRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/devices",
            request,
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DeviceListResponse>(_jsonOptions, cancellationToken)
            ?? new DeviceListResponse([], 0);
    }

    public async Task<DeviceListResponse> UpdateDevicesAsync(DeviceListRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PutAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/devices",
            request,
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DeviceListResponse>(_jsonOptions, cancellationToken)
            ?? new DeviceListResponse([], 0);
    }

    public async Task DeleteDevicesAsync(List<string> names, CancellationToken cancellationToken = default)
    {
        var queryString = string.Join("&", names.Select(n => $"names={Uri.EscapeDataString(n)}"));
        var response = await _httpClient.DeleteAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/devices?{queryString}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    #endregion

    #region System Management

    public async Task<SystemListResponse> QuerySystemsAsync(SystemQueryRequest? request = null, bool verbose = false, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/systems/query?verbose={verbose}",
            request ?? new SystemQueryRequest(),
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SystemListResponse>(_jsonOptions, cancellationToken)
            ?? new SystemListResponse([], 0);
    }

    public async Task<SystemListResponse> CreateSystemsAsync(SystemListRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/systems",
            request,
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SystemListResponse>(_jsonOptions, cancellationToken)
            ?? new SystemListResponse([], 0);
    }

    public async Task<SystemListResponse> UpdateSystemsAsync(SystemListRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PutAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/systems",
            request,
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SystemListResponse>(_jsonOptions, cancellationToken)
            ?? new SystemListResponse([], 0);
    }

    public async Task DeleteSystemsAsync(List<string> names, CancellationToken cancellationToken = default)
    {
        var queryString = string.Join("&", names.Select(n => $"names={Uri.EscapeDataString(n)}"));
        var response = await _httpClient.DeleteAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/systems?{queryString}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    #endregion

    #region Service Instance Management

    public async Task<ServiceInstanceListResponse> QueryServiceInstancesAsync(ServiceInstanceQueryRequest? request = null, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/service-instances/query",
            request ?? new ServiceInstanceQueryRequest(),
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ServiceInstanceListResponse>(_jsonOptions, cancellationToken)
            ?? new ServiceInstanceListResponse([], 0);
    }

    public async Task DeleteServiceInstancesAsync(List<string> instanceIds, CancellationToken cancellationToken = default)
    {
        var queryString = string.Join("&", instanceIds.Select(id => $"ids={Uri.EscapeDataString(id)}"));
        var response = await _httpClient.DeleteAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/service-instances?{queryString}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    #endregion

    #region Service Definitions

    public async Task<ServiceDefinitionListResponse> QueryServiceDefinitionsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/service-definitions/query",
            new { },
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ServiceDefinitionListResponse>(_jsonOptions, cancellationToken)
            ?? new ServiceDefinitionListResponse([], 0);
    }

    #endregion

    #region Interface Templates

    public async Task<InterfaceTemplateListResponse> QueryInterfaceTemplatesAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ServiceRegistry.BasePath}/mgmt/interface-templates/query",
            new { },
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<InterfaceTemplateListResponse>(_jsonOptions, cancellationToken)
            ?? new InterfaceTemplateListResponse([], 0);
    }

    #endregion
}
