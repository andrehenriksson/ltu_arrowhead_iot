using System.Text.Json.Serialization;

namespace ArrowheadPortal.Client.Models;

/// <summary>
/// Authorization policy response DTO
/// </summary>
public record AuthorizationPolicyDto(
    [property: JsonPropertyName("instanceId")] string InstanceId,
    [property: JsonPropertyName("providerSystemName")] string? ProviderSystemName,
    [property: JsonPropertyName("consumerSystemName")] string? ConsumerSystemName,
    [property: JsonPropertyName("serviceDefinitionName")] string? ServiceDefinitionName,
    [property: JsonPropertyName("interfaceTemplateName")] string? InterfaceTemplateName,
    [property: JsonPropertyName("serviceOperation")] string? ServiceOperation,
    [property: JsonPropertyName("createdAt")] string? CreatedAt,
    [property: JsonPropertyName("updatedAt")] string? UpdatedAt
);

/// <summary>
/// Authorization policy list response
/// </summary>
public record AuthorizationPolicyListResponse(
    [property: JsonPropertyName("entries")] List<AuthorizationPolicyDto> Entries,
    [property: JsonPropertyName("count")] int Count
);

/// <summary>
/// Authorization query request
/// </summary>
public record AuthorizationQueryRequest(
    [property: JsonPropertyName("providerNames")] List<string>? ProviderNames = null,
    [property: JsonPropertyName("consumerNames")] List<string>? ConsumerNames = null,
    [property: JsonPropertyName("serviceDefinitionNames")] List<string>? ServiceDefinitionNames = null,
    [property: JsonPropertyName("page")] PageDto? Page = null
);

/// <summary>
/// Authorization grant request (for sysop)
/// </summary>
public record AuthorizationGrantRequest(
    [property: JsonPropertyName("providerSystemName")] string ProviderSystemName,
    [property: JsonPropertyName("consumerSystemName")] string ConsumerSystemName,
    [property: JsonPropertyName("serviceDefinitionName")] string ServiceDefinitionName,
    [property: JsonPropertyName("interfaceTemplateName")] string? InterfaceTemplateName = null,
    [property: JsonPropertyName("serviceOperation")] string? ServiceOperation = null
);

/// <summary>
/// Authorization grant list request for bulk operations
/// </summary>
public record AuthorizationGrantListRequest(
    [property: JsonPropertyName("entries")] List<AuthorizationGrantRequest> Entries
);

/// <summary>
/// Authorization verify request
/// </summary>
public record AuthorizationVerifyRequest(
    [property: JsonPropertyName("consumerSystemName")] string ConsumerSystemName,
    [property: JsonPropertyName("providerSystemName")] string ProviderSystemName,
    [property: JsonPropertyName("serviceDefinitionName")] string ServiceDefinitionName,
    [property: JsonPropertyName("interfaceTemplateName")] string? InterfaceTemplateName = null
);

/// <summary>
/// Authorization verify response
/// </summary>
public record AuthorizationVerifyResponse(
    [property: JsonPropertyName("authorized")] bool Authorized,
    [property: JsonPropertyName("reason")] string? Reason
);
