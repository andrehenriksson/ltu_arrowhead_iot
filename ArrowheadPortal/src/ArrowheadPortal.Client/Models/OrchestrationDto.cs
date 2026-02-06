using System.Text.Json.Serialization;

namespace ArrowheadPortal.Client.Models;

/// <summary>
/// Orchestration request DTO
/// </summary>
public record OrchestrationRequestDto(
    [property: JsonPropertyName("serviceRequirements")] List<ServiceRequirementDto>? ServiceRequirements = null,
    [property: JsonPropertyName("flags")] Dictionary<string, bool>? Flags = null
);

/// <summary>
/// Service requirement for orchestration
/// </summary>
public record ServiceRequirementDto(
    [property: JsonPropertyName("serviceDefinitionName")] string ServiceDefinitionName,
    [property: JsonPropertyName("interfaceTemplateNames")] List<string>? InterfaceTemplateNames = null,
    [property: JsonPropertyName("providerNames")] List<string>? ProviderNames = null,
    [property: JsonPropertyName("versionRequirement")] string? VersionRequirement = null,
    [property: JsonPropertyName("metadataRequirements")] List<MetadataRequirementDto>? MetadataRequirements = null
);

/// <summary>
/// Orchestration response DTO
/// </summary>
public record OrchestrationResponseDto(
    [property: JsonPropertyName("results")] List<OrchestrationResultDto>? Results,
    [property: JsonPropertyName("warnings")] Dictionary<string, string>? Warnings
);

/// <summary>
/// Orchestration result DTO
/// </summary>
public record OrchestrationResultDto(
    [property: JsonPropertyName("serviceInstance")] ServiceInstanceDto? ServiceInstance,
    [property: JsonPropertyName("authorizationToken")] string? AuthorizationToken,
    [property: JsonPropertyName("warnings")] Dictionary<string, string>? Warnings
);

/// <summary>
/// Orchestration subscription response DTO
/// </summary>
public record OrchestrationSubscriptionDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("requesterSystem")] string? RequesterSystem,
    [property: JsonPropertyName("serviceDefinitionName")] string? ServiceDefinitionName,
    [property: JsonPropertyName("notifyUri")] string? NotifyUri,
    [property: JsonPropertyName("createdAt")] string? CreatedAt
);

/// <summary>
/// Orchestration subscription list response
/// </summary>
public record OrchestrationSubscriptionListResponse(
    [property: JsonPropertyName("entries")] List<OrchestrationSubscriptionDto> Entries,
    [property: JsonPropertyName("count")] int Count
);

/// <summary>
/// Orchestration subscription query request
/// </summary>
public record OrchestrationSubscriptionQueryRequest(
    [property: JsonPropertyName("requesterSystemNames")] List<string>? RequesterSystemNames = null,
    [property: JsonPropertyName("serviceDefinitionNames")] List<string>? ServiceDefinitionNames = null,
    [property: JsonPropertyName("page")] PageDto? Page = null
);

/// <summary>
/// Orchestration history response DTO
/// </summary>
public record OrchestrationHistoryDto(
    [property: JsonPropertyName("requesterSystem")] string? RequesterSystem,
    [property: JsonPropertyName("serviceDefinitionName")] string? ServiceDefinitionName,
    [property: JsonPropertyName("resultCount")] int ResultCount,
    [property: JsonPropertyName("timestamp")] string? Timestamp
);

/// <summary>
/// Orchestration history list response
/// </summary>
public record OrchestrationHistoryListResponse(
    [property: JsonPropertyName("entries")] List<OrchestrationHistoryDto> Entries,
    [property: JsonPropertyName("count")] int Count
);

/// <summary>
/// Orchestration lock response DTO
/// </summary>
public record OrchestrationLockDto(
    [property: JsonPropertyName("owner")] string Owner,
    [property: JsonPropertyName("serviceInstanceId")] string? ServiceInstanceId,
    [property: JsonPropertyName("expiresAt")] string? ExpiresAt,
    [property: JsonPropertyName("createdAt")] string? CreatedAt
);

/// <summary>
/// Orchestration lock list response
/// </summary>
public record OrchestrationLockListResponse(
    [property: JsonPropertyName("entries")] List<OrchestrationLockDto> Entries,
    [property: JsonPropertyName("count")] int Count
);
