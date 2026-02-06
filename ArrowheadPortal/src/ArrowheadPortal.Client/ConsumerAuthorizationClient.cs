using System.Net.Http.Json;
using System.Text.Json;
using ArrowheadPortal.Client.Configuration;
using ArrowheadPortal.Client.Models;
using Microsoft.Extensions.Options;

namespace ArrowheadPortal.Client;

/// <summary>
/// HTTP client for Arrowhead 5.2 Consumer Authorization
/// </summary>
public class ConsumerAuthorizationClient
{
    private readonly HttpClient _httpClient;
    private readonly ArrowheadClientOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;

    public ConsumerAuthorizationClient(HttpClient httpClient, IOptions<ArrowheadClientOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        _httpClient.BaseAddress = new Uri(_options.ConsumerAuthorization.BaseUrl);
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
            var response = await _httpClient.GetAsync($"{_options.ConsumerAuthorization.BasePath}/monitor/echo", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    #endregion

    #region Authorization Management

    public async Task<AuthorizationPolicyListResponse> QueryPoliciesAsync(AuthorizationQueryRequest? request = null, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ConsumerAuthorization.BasePath}/authorization/mgmt/query",
            request ?? new AuthorizationQueryRequest(),
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AuthorizationPolicyListResponse>(_jsonOptions, cancellationToken)
            ?? new AuthorizationPolicyListResponse([], 0);
    }

    public async Task<AuthorizationPolicyListResponse> GrantPoliciesAsync(AuthorizationGrantListRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ConsumerAuthorization.BasePath}/authorization/mgmt/grant",
            request,
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AuthorizationPolicyListResponse>(_jsonOptions, cancellationToken)
            ?? new AuthorizationPolicyListResponse([], 0);
    }

    public async Task RevokePoliciesAsync(List<string> instanceIds, CancellationToken cancellationToken = default)
    {
        var queryString = string.Join("&", instanceIds.Select(id => $"instanceIds={Uri.EscapeDataString(id)}"));
        var response = await _httpClient.DeleteAsync(
            $"{_options.ConsumerAuthorization.BasePath}/authorization/mgmt/revoke?{queryString}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task<AuthorizationVerifyResponse> CheckAuthorizationAsync(AuthorizationVerifyRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            $"{_options.ConsumerAuthorization.BasePath}/authorization/mgmt/check",
            request,
            _jsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AuthorizationVerifyResponse>(_jsonOptions, cancellationToken)
            ?? new AuthorizationVerifyResponse(false, "Failed to parse response");
    }

    #endregion
}
