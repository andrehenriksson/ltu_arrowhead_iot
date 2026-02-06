using System.Text.Json.Serialization;
using Arrowhead.Client.Dto.Common;
using Arrowhead.Client.Dto.System;

namespace Arrowhead.Client.Dto.Service;

/// <summary>
/// Request DTO for a service instance interface (ah5).
/// Template-based interface model with protocol, policy, and properties.
/// </summary>
public class ServiceInstanceInterfaceRequestDto
{
    /// <summary>
    /// The interface template name (e.g., "generic_http", "generic_https").
    /// </summary>
    [JsonPropertyName("templateName")]
    public string TemplateName { get; set; } = string.Empty;

    /// <summary>
    /// The protocol used (e.g., "http", "https").
    /// </summary>
    [JsonPropertyName("protocol")]
    public string Protocol { get; set; } = string.Empty;

    /// <summary>
    /// Security policy (e.g., "NONE", "CERT_AUTH").
    /// </summary>
    [JsonPropertyName("policy")]
    public string Policy { get; set; } = string.Empty;

    /// <summary>
    /// Additional interface properties (e.g., accessPort, basePath, operations).
    /// </summary>
    [JsonPropertyName("properties")]
    public Dictionary<string, object> Properties { get; set; } = new();
}

/// <summary>
/// Response DTO for a service instance interface (ah5).
/// </summary>
public class ServiceInstanceInterfaceResponseDto
{
    [JsonPropertyName("templateName")]
    public string TemplateName { get; set; } = string.Empty;

    [JsonPropertyName("protocol")]
    public string Protocol { get; set; } = string.Empty;

    [JsonPropertyName("policy")]
    public string Policy { get; set; } = string.Empty;

    [JsonPropertyName("properties")]
    public Dictionary<string, object> Properties { get; set; } = new();

    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}

/// <summary>
/// Request DTO for creating a service instance (ah5).
/// Used with POST /serviceregistry/service-discovery/register
/// </summary>
public class ServiceInstanceCreateRequestDto
{
    [JsonPropertyName("serviceDefinitionName")]
    public string ServiceDefinitionName { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("expiresAt")]
    public string? ExpiresAt { get; set; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("interfaces")]
    public List<ServiceInstanceInterfaceRequestDto> Interfaces { get; set; } = new();
}

/// <summary>
/// Full service instance request DTO (ah5) - includes system name.
/// </summary>
public class ServiceInstanceRequestDto
{
    [JsonPropertyName("systemName")]
    public string SystemName { get; set; } = string.Empty;

    [JsonPropertyName("serviceDefinitionName")]
    public string ServiceDefinitionName { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("expiresAt")]
    public string? ExpiresAt { get; set; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("interfaces")]
    public List<ServiceInstanceInterfaceRequestDto> Interfaces { get; set; } = new();
}

/// <summary>
/// Service definition response DTO (ah5).
/// </summary>
public class ServiceDefinitionResponseDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}

/// <summary>
/// Response DTO for a service instance (ah5).
/// </summary>
public class ServiceInstanceResponseDto
{
    [JsonPropertyName("instanceId")]
    public string InstanceId { get; set; } = string.Empty;

    [JsonPropertyName("provider")]
    public SystemResponseDto Provider { get; set; } = new();

    [JsonPropertyName("serviceDefinition")]
    public ServiceDefinitionResponseDto ServiceDefinition { get; set; } = new();

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("expiresAt")]
    public string? ExpiresAt { get; set; }

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("interfaces")]
    public List<ServiceInstanceInterfaceResponseDto> Interfaces { get; set; } = new();

    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}

/// <summary>
/// Lookup request for service instances (ah5).
/// Used with POST /serviceregistry/service-discovery/lookup
/// </summary>
public class ServiceInstanceLookupRequestDto
{
    [JsonPropertyName("instanceIds")]
    public List<string>? InstanceIds { get; set; }

    [JsonPropertyName("providerNames")]
    public List<string>? ProviderNames { get; set; }

    [JsonPropertyName("serviceDefinitionNames")]
    public List<string>? ServiceDefinitionNames { get; set; }

    [JsonPropertyName("versions")]
    public List<string>? Versions { get; set; }

    [JsonPropertyName("alivesAt")]
    public string? AlivesAt { get; set; }

    [JsonPropertyName("metadataRequirements")]
    public List<MetadataRequirementDto>? MetadataRequirements { get; set; }

    [JsonPropertyName("addressTypes")]
    public List<string>? AddressTypes { get; set; }

    [JsonPropertyName("interfaceTemplateNames")]
    public List<string>? InterfaceTemplateNames { get; set; }

    [JsonPropertyName("interfacePropertyRequirements")]
    public List<MetadataRequirementDto>? InterfacePropertyRequirements { get; set; }

    [JsonPropertyName("policies")]
    public List<string>? Policies { get; set; }
}

/// <summary>
/// Lookup response for service instances (ah5).
/// </summary>
public class ServiceInstanceLookupResponseDto
{
    [JsonPropertyName("serviceInstances")]
    public List<ServiceInstanceResponseDto> ServiceInstances { get; set; } = new();
}
