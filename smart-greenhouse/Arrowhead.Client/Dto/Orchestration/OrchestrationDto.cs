using System.Text.Json.Serialization;
using Arrowhead.Client.Dto.Common;
using Arrowhead.Client.Dto.Service;

namespace Arrowhead.Client.Dto.Orchestration;

/// <summary>
/// Request DTO for orchestration (ah5).
/// Used with POST /serviceorchestration/orchestration/pull
/// </summary>
public class OrchestrationRequestDto
{
    [JsonPropertyName("serviceRequirement")]
    public OrchestrationServiceRequirementDto ServiceRequirement { get; set; } = new();

    [JsonPropertyName("orchestrationFlags")]
    public Dictionary<string, bool>? OrchestrationFlags { get; set; }

    [JsonPropertyName("qualityRequirements")]
    public List<QoSRequirementDto>? QualityRequirements { get; set; }

    [JsonPropertyName("exclusivityDuration")]
    public int? ExclusivityDuration { get; set; }
}

/// <summary>
/// Service requirement details for orchestration (ah5).
/// </summary>
public class OrchestrationServiceRequirementDto
{
    [JsonPropertyName("serviceDefinition")]
    public string ServiceDefinition { get; set; } = string.Empty;

    [JsonPropertyName("operations")]
    public List<string>? Operations { get; set; }

    [JsonPropertyName("versions")]
    public List<string>? Versions { get; set; }

    [JsonPropertyName("alivesAt")]
    public string? AlivesAt { get; set; }

    [JsonPropertyName("metadataRequirements")]
    public List<MetadataRequirementDto>? MetadataRequirements { get; set; }

    [JsonPropertyName("interfaceTemplateNames")]
    public List<string>? InterfaceTemplateNames { get; set; }

    [JsonPropertyName("interfaceAddressTypes")]
    public List<string>? InterfaceAddressTypes { get; set; }

    [JsonPropertyName("interfacePropertyRequirements")]
    public List<MetadataRequirementDto>? InterfacePropertyRequirements { get; set; }

    [JsonPropertyName("securityPolicies")]
    public List<string>? SecurityPolicies { get; set; }

    [JsonPropertyName("preferredProviders")]
    public List<string>? PreferredProviders { get; set; }
}

/// <summary>
/// Quality of Service requirement DTO (ah5).
/// </summary>
public class QoSRequirementDto
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public object? Value { get; set; }

    [JsonPropertyName("mandatory")]
    public bool Mandatory { get; set; } = true;
}

/// <summary>
/// Response DTO from orchestration (ah5).
/// </summary>
public class OrchestrationResponseDto
{
    [JsonPropertyName("results")]
    public List<OrchestrationResultDto> Results { get; set; } = new();

    [JsonPropertyName("warnings")]
    public List<string>? Warnings { get; set; }
}

/// <summary>
/// Single orchestration result (ah5).
/// </summary>
public class OrchestrationResultDto
{
    [JsonPropertyName("serviceInstanceId")]
    public string ServiceInstanceId { get; set; } = string.Empty;

    // Note: ah5 has a typo in the JSON field name ("cloudIdentitifer" instead of "cloudIdentifier")
    [JsonPropertyName("cloudIdentitifer")]
    public string? CloudIdentifier { get; set; }

    [JsonPropertyName("providerName")]
    public string ProviderName { get; set; } = string.Empty;

    // Note: ah5 has a typo in the JSON field name ("serviceDefinitition" instead of "serviceDefinition")
    [JsonPropertyName("serviceDefinitition")]
    public string ServiceDefinition { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("aliveUntil")]
    public string? AliveUntil { get; set; }

    [JsonPropertyName("exclusiveUntil")]
    public string? ExclusiveUntil { get; set; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("interfaces")]
    public List<ServiceInstanceInterfaceResponseDto> Interfaces { get; set; } = new();

    [JsonPropertyName("authorizationTokens")]
    public Dictionary<string, Dictionary<string, AuthorizationTokenDto>>? AuthorizationTokens { get; set; }
}

/// <summary>
/// Authorization token DTO (ah5).
/// </summary>
public class AuthorizationTokenDto
{
    [JsonPropertyName("token")]
    public string Token { get; set; } = string.Empty;

    [JsonPropertyName("expiresAt")]
    public string? ExpiresAt { get; set; }
}

/// <summary>
/// Subscription request for push-based orchestration (ah5).
/// Used with POST /serviceorchestration/orchestration/subscribe
/// </summary>
public class OrchestrationSubscriptionRequestDto
{
    [JsonPropertyName("targetSystemName")]
    public string TargetSystemName { get; set; } = string.Empty;

    [JsonPropertyName("orchestrationRequest")]
    public OrchestrationRequestDto OrchestrationRequest { get; set; } = new();

    [JsonPropertyName("notifyInterface")]
    public OrchestrationNotifyInterfaceDto? NotifyInterface { get; set; }

    [JsonPropertyName("duration")]
    public long? Duration { get; set; }
}

/// <summary>
/// Notification interface for push orchestration (ah5).
/// </summary>
public class OrchestrationNotifyInterfaceDto
{
    [JsonPropertyName("templateName")]
    public string TemplateName { get; set; } = string.Empty;

    [JsonPropertyName("protocol")]
    public string Protocol { get; set; } = string.Empty;

    [JsonPropertyName("properties")]
    public Dictionary<string, object>? Properties { get; set; }
}

// ============================================================================
// Simple Store Management DTOs (ah5)
// ============================================================================

/// <summary>
/// Request DTO for creating simple store entries.
/// Used with POST /serviceorchestration/orchestration/mgmt/simple-store/create
/// </summary>
public class OrchestrationSimpleStoreListRequestDto
{
    [JsonPropertyName("candidates")]
    public List<OrchestrationSimpleStoreRequestDto> Candidates { get; set; } = new();
}

/// <summary>
/// Single store entry request.
/// </summary>
public class OrchestrationSimpleStoreRequestDto
{
    /// <summary>
    /// The consumer system name that will be allowed to consume this service.
    /// </summary>
    [JsonPropertyName("consumer")]
    public string Consumer { get; set; } = string.Empty;

    /// <summary>
    /// The service instance ID from the service registry.
    /// </summary>
    [JsonPropertyName("serviceInstanceId")]
    public string ServiceInstanceId { get; set; } = string.Empty;

    /// <summary>
    /// Priority (lower number = higher priority).
    /// </summary>
    [JsonPropertyName("priority")]
    public int Priority { get; set; } = 1;
}

/// <summary>
/// Response DTO for simple store entries.
/// </summary>
public class OrchestrationSimpleStoreListResponseDto
{
    [JsonPropertyName("entries")]
    public List<OrchestrationSimpleStoreResponseDto> Entries { get; set; } = new();

    [JsonPropertyName("count")]
    public long Count { get; set; }
}

/// <summary>
/// Single store entry response.
/// </summary>
public class OrchestrationSimpleStoreResponseDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("consumer")]
    public string Consumer { get; set; } = string.Empty;

    [JsonPropertyName("serviceDefinition")]
    public string ServiceDefinition { get; set; } = string.Empty;

    [JsonPropertyName("serviceInstanceId")]
    public string ServiceInstanceId { get; set; } = string.Empty;

    [JsonPropertyName("priority")]
    public int Priority { get; set; }

    [JsonPropertyName("createdBy")]
    public string? CreatedBy { get; set; }

    [JsonPropertyName("updatedBy")]
    public string? UpdatedBy { get; set; }

    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}
