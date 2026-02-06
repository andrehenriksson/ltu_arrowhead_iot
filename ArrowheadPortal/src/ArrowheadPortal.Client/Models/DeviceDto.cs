using System.Text.Json.Serialization;

namespace ArrowheadPortal.Client.Models;

/// <summary>
/// Device response DTO matching Arrowhead 5.2 DeviceResponseDTO
/// </summary>
public record DeviceDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("metadata")] Dictionary<string, object>? Metadata,
    [property: JsonPropertyName("addresses")] List<AddressDto>? Addresses,
    [property: JsonPropertyName("createdAt")] string? CreatedAt,
    [property: JsonPropertyName("updatedAt")] string? UpdatedAt
);

/// <summary>
/// Device list response
/// </summary>
public record DeviceListResponse(
    [property: JsonPropertyName("entries")] List<DeviceDto> Entries,
    [property: JsonPropertyName("count")] int Count
);

/// <summary>
/// Device query request
/// </summary>
public record DeviceQueryRequest(
    [property: JsonPropertyName("deviceNames")] List<string>? DeviceNames = null,
    [property: JsonPropertyName("metadataRequirements")] List<MetadataRequirementDto>? MetadataRequirements = null,
    [property: JsonPropertyName("page")] PageDto? Page = null
);

/// <summary>
/// Device lookup request
/// </summary>
public record DeviceLookupRequest(
    [property: JsonPropertyName("deviceNames")] List<string>? DeviceNames = null
);

/// <summary>
/// Device create/update request
/// </summary>
public record DeviceRequest(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("metadata")] Dictionary<string, object>? Metadata = null,
    [property: JsonPropertyName("addresses")] List<string>? Addresses = null
);

/// <summary>
/// Device list request for bulk operations
/// </summary>
public record DeviceListRequest(
    [property: JsonPropertyName("entries")] List<DeviceRequest> Entries
);
