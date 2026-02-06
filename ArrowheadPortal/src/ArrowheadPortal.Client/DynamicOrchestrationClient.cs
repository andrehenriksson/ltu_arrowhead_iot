using System.Net.Http.Json;
using System.Text.Json;
using ArrowheadPortal.Client.Configuration;
using ArrowheadPortal.Client.Models;
using Microsoft.Extensions.Options;

namespace ArrowheadPortal.Client;

/// <summary>
/// HTTP client for Arrowhead 5.2 Dynamic Service Orchestration
/// </summary>
public class DynamicOrchestrationClient
{
    private readonly HttpClient _httpClient;
    private readonly ArrowheadClientOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;

    public DynamicOrchestrationClient(HttpClient httpClient, IOptions<ArrowheadClientOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        _httpClient.BaseAddress = new Uri(_options.DynamicOrchestration.BaseUrl);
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
            var response = await _httpClient.GetAsync($"{_options.DynamicOrchestration.BasePath}/monitor/echo", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    #endregion

    #region Push Management

    public async Task<OrchestrationSubscriptionListResponse> QuerySubscriptionsAsync(OrchestrationSubscriptionQueryRequest? request = null, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.DynamicOrchestration.BasePath}/orchestration/mgmt/push/query",
            request ?? new OrchestrationSubscriptionQueryRequest(),
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrchestrationSubscriptionListResponse>(_jsonOptions, cancellationToken)
            ?? new OrchestrationSubscriptionListResponse([], 0);
    }

    public async Task UnsubscribeAsync(List<string> ids, CancellationToken cancellationToken = default)
    {
        var queryString = string.Join("&", ids.Select(id => $"ids={Uri.EscapeDataString(id)}"));
        var response = await _httpClient.DeleteAsync(
            $"{_options.DynamicOrchestration.BasePath}/orchestration/mgmt/push/unsubscribe?{queryString}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    #endregion

    #region History Management

    public async Task<OrchestrationHistoryListResponse> QueryHistoryAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.DynamicOrchestration.BasePath}/orchestration/mgmt/history/query",
            new { },
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrchestrationHistoryListResponse>(_jsonOptions, cancellationToken)
            ?? new OrchestrationHistoryListResponse([], 0);
    }

    #endregion

    #region Lock Management

    public async Task<OrchestrationLockListResponse> QueryLocksAsync(CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.DynamicOrchestration.BasePath}/orchestration/mgmt/lock/query",
            new { },
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrchestrationLockListResponse>(_jsonOptions, cancellationToken)
            ?? new OrchestrationLockListResponse([], 0);
    }

    public async Task RemoveLockAsync(string owner, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.DeleteAsync(
            $"{_options.DynamicOrchestration.BasePath}/orchestration/mgmt/lock/remove/{Uri.EscapeDataString(owner)}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    #endregion
}
