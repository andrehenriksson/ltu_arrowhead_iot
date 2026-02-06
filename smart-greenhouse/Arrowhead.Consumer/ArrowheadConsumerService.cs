using Arrowhead.Client;
using Arrowhead.Client.Constants;
using Arrowhead.Client.Dto.Orchestration;
using Microsoft.Extensions.Logging;

namespace Arrowhead.Consumer;

/// <summary>
/// Simplified consumer service for orchestrating and consuming Arrowhead services.
/// Wraps the ArrowheadClient with consumer-focused convenience methods.
/// </summary>
public class ArrowheadConsumerService
{
    private readonly ArrowheadClient _client;
    private readonly ILogger<ArrowheadConsumerService> _logger;

    /// <summary>
    /// Gets the underlying ArrowheadClient for advanced scenarios.
    /// </summary>
    public ArrowheadClient Client => _client;

    public ArrowheadConsumerService(
        ArrowheadClient client,
        ILogger<ArrowheadConsumerService> logger)
    {
        _client = client;
        _logger = logger;
    }

    /// <summary>
    /// Orchestrates for a service and consumes it in one call.
    /// </summary>
    /// <typeparam name="TResponse">The expected response type.</typeparam>
    /// <param name="serviceDefinition">The service definition name to orchestrate for.</param>
    /// <param name="method">The HTTP method to use.</param>
    /// <param name="body">Optional request body for POST/PUT requests.</param>
    /// <param name="queryParams">Optional query parameters.</param>
    /// <returns>The deserialized response, or null if orchestration or consumption failed.</returns>
    public async Task<TResponse?> OrchestrateAndConsumeAsync<TResponse>(
        string serviceDefinition,
        HttpMethod method,
        object? body = null,
        Dictionary<string, string>? queryParams = null)
    {
        _logger.LogInformation("Orchestrating for service '{ServiceDefinition}'", serviceDefinition);

        // Orchestrate
        var orchestrationResult = await OrchestrateAsync(serviceDefinition);
        
        if (orchestrationResult == null)
        {
            _logger.LogWarning("No provider found for service '{ServiceDefinition}'", serviceDefinition);
            return default;
        }

        _logger.LogInformation("Found provider '{Provider}' for service '{ServiceDefinition}'", 
            orchestrationResult.ProviderName, serviceDefinition);

        // Consume
        return await _client.ConsumeServiceAsync<TResponse>(
            orchestrationResult,
            method,
            body,
            queryParams);
    }

    /// <summary>
    /// Orchestrates for a service and returns the orchestration result.
    /// Use this when you need to make multiple calls to the same provider.
    /// </summary>
    /// <param name="serviceDefinition">The service definition name.</param>
    /// <returns>The orchestration result, or null if no provider was found.</returns>
    public async Task<OrchestrationResultDto?> OrchestrateAsync(string serviceDefinition)
    {
        var orchestrationRequest = new OrchestrationRequestDto
        {
            ServiceRequirement = new OrchestrationServiceRequirementDto
            {
                ServiceDefinition = serviceDefinition,
                InterfaceTemplateNames = new List<string> { _client.GetInterfaceTemplate() },
                SecurityPolicies = new List<string> { _client.GetSecurityPolicy() }
            },
            OrchestrationFlags = new Dictionary<string, bool>
            {
                [OrchestrationFlags.Matchmaking] = true
            }
        };

        var orchestrationResponse = await _client.OrchestratePullAsync(orchestrationRequest);

        if (orchestrationResponse == null || orchestrationResponse.Results.Count == 0)
        {
            return null;
        }

        var result = orchestrationResponse.Results[0];
        
        // Validate the result
        var actualServiceDef = result.ServiceDefinition;
        if (string.IsNullOrEmpty(actualServiceDef) && !string.IsNullOrEmpty(result.ServiceInstanceId))
        {
            // ServiceInstanceId format in ah5: "systemName/serviceDefinition/version"
            var parts = result.ServiceInstanceId.Split('/');
            if (parts.Length >= 2)
            {
                actualServiceDef = parts[1];
            }
        }

        if (!string.IsNullOrEmpty(actualServiceDef) && 
            !actualServiceDef.Equals(serviceDefinition, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Requested and orchestrated service definition do not match. " +
                $"Requested='{serviceDefinition}', Got='{actualServiceDef}'");
        }

        var expectedTemplate = _client.GetInterfaceTemplate();
        if (!result.Interfaces.Any(i => i.TemplateName.Equals(expectedTemplate, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"No matching interface found. Expected template: '{expectedTemplate}'");
        }

        return result;
    }

    /// <summary>
    /// Consumes a service using a previously obtained orchestration result.
    /// </summary>
    /// <typeparam name="TResponse">The expected response type.</typeparam>
    /// <param name="orchestrationResult">The orchestration result from a previous orchestration call.</param>
    /// <param name="method">The HTTP method to use.</param>
    /// <param name="body">Optional request body for POST/PUT requests.</param>
    /// <param name="queryParams">Optional query parameters.</param>
    /// <returns>The deserialized response.</returns>
    public Task<TResponse?> ConsumeAsync<TResponse>(
        OrchestrationResultDto orchestrationResult,
        HttpMethod method,
        object? body = null,
        Dictionary<string, string>? queryParams = null)
    {
        return _client.ConsumeServiceAsync<TResponse>(orchestrationResult, method, body, queryParams);
    }
}
