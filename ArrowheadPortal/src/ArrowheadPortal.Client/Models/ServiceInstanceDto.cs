using System.Text.Json.Serialization;

namespace ArrowheadPortal.Client.Models;

/// <summary>
/// Service instance response DTO matching Arrowhead 5.2 ServiceInstanceResponseDTO
/// </summary>
public record ServiceInstanceDto(
    [property: JsonPropertyName("instanceId")] string InstanceId,
    [property: JsonPropertyName("provider")] SystemDto? Provider,
    [property: JsonPropertyName("serviceDefinition")] ServiceDefinitionDto? ServiceDefinition,
    [property: JsonPropertyName("version")] string? Version,
    [property: JsonPropertyName("expiresAt")] string? ExpiresAt,
    [property: JsonPropertyName("metadata")] Dictionary<string, object>? Metadata,
    [property: JsonPropertyName("interfaces")] List<ServiceInterfaceDto>? Interfaces,
    [property: JsonPropertyName("createdAt")] string? CreatedAt,
    [property: JsonPropertyName("updatedAt")] string? UpdatedAt
);

/// <summary>
/// Service definition DTO
/// </summary>
public record ServiceDefinitionDto(
    [property: JsonPropertyName("name")] string Name
);

/// <summary>
/// Service interface DTO
/// </summary>
public record ServiceInterfaceDto(
    [property: JsonPropertyName("templateName")] string TemplateName,
    [property: JsonPropertyName("protocol")] string? Protocol,
    [property: JsonPropertyName("policy")] string? Policy,
    [property: JsonPropertyName("properties")] Dictionary<string, object>? Properties
);

/// <summary>
/// Service instance list response
/// </summary>
public record ServiceInstanceListResponse(
    [property: JsonPropertyName("entries")] List<ServiceInstanceDto> Entries,
    [property: JsonPropertyName("count")] int Count
);

/// <summary>
/// Service instance query request
/// </summary>
public record ServiceInstanceQueryRequest(
    [property: JsonPropertyName("serviceDefinitionNames")] List<string>? ServiceDefinitionNames = null,
    [property: JsonPropertyName("providerNames")] List<string>? ProviderNames = null,
    [property: JsonPropertyName("versions")] List<string>? Versions = null,
    [property: JsonPropertyName("interfaceTemplateNames")] List<string>? InterfaceTemplateNames = null,
    [property: JsonPropertyName("page")] PageDto? Page = null
);

/// <summary>
/// Service lookup request
/// </summary>
public record ServiceLookupRequest(
    [property: JsonPropertyName("serviceDefinitionNames")] List<string>? ServiceDefinitionNames = null,
    [property: JsonPropertyName("interfaceTemplateNames")] List<string>? InterfaceTemplateNames = null,
    [property: JsonPropertyName("providerNames")] List<string>? ProviderNames = null
);

/// <summary>
/// Service definition list response
/// </summary>
public record ServiceDefinitionListResponse(
    [property: JsonPropertyName("entries")] List<ServiceDefinitionDto> Entries,
    [property: JsonPropertyName("count")] int Count
);

/// <summary>
/// Interface template DTO
/// </summary>
public record InterfaceTemplateDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("protocol")] string? Protocol,
    [property: JsonPropertyName("properties")] List<InterfacePropertyDto>? Properties
);

/// <summary>
/// Interface property DTO
/// </summary>
public record InterfacePropertyDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("mandatory")] bool Mandatory
);

/// <summary>
/// Interface template list response
/// </summary>
public record InterfaceTemplateListResponse(
    [property: JsonPropertyName("entries")] List<InterfaceTemplateDto> Entries,
    [property: JsonPropertyName("count")] int Count
);
