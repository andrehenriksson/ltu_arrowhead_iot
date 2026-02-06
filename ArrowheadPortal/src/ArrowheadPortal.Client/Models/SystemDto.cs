using System.Text.Json.Serialization;

namespace ArrowheadPortal.Client.Models;

/// <summary>
/// System response DTO matching Arrowhead 5.2 SystemResponseDTO
/// </summary>
public record SystemDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("metadata")] Dictionary<string, object>? Metadata,
    [property: JsonPropertyName("version")] string? Version,
    [property: JsonPropertyName("addresses")] List<AddressDto>? Addresses,
    [property: JsonPropertyName("device")] DeviceDto? Device,
    [property: JsonPropertyName("createdAt")] string? CreatedAt,
    [property: JsonPropertyName("updatedAt")] string? UpdatedAt
);

/// <summary>
/// System list response
/// </summary>
public record SystemListResponse(
    [property: JsonPropertyName("entries")] List<SystemDto> Entries,
    [property: JsonPropertyName("count")] int Count
);

/// <summary>
/// System query request
/// </summary>
public record SystemQueryRequest(
    [property: JsonPropertyName("systemNames")] List<string>? SystemNames = null,
    [property: JsonPropertyName("deviceNames")] List<string>? DeviceNames = null,
    [property: JsonPropertyName("versions")] List<string>? Versions = null,
    [property: JsonPropertyName("metadataRequirements")] List<MetadataRequirementDto>? MetadataRequirements = null,
    [property: JsonPropertyName("page")] PageDto? Page = null
);

/// <summary>
/// System lookup request
/// </summary>
public record SystemLookupRequest(
    [property: JsonPropertyName("systemNames")] List<string>? SystemNames = null,
    [property: JsonPropertyName("deviceNames")] List<string>? DeviceNames = null
);

/// <summary>
/// System create/update request
/// </summary>
public record SystemRequest(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("metadata")] Dictionary<string, object>? Metadata = null,
    [property: JsonPropertyName("version")] string? Version = null,
    [property: JsonPropertyName("addresses")] List<string>? Addresses = null,
    [property: JsonPropertyName("deviceName")] string? DeviceName = null
);

/// <summary>
/// System list request for bulk operations
/// </summary>
public record SystemListRequest(
    [property: JsonPropertyName("entries")] List<SystemRequest> Entries
);
