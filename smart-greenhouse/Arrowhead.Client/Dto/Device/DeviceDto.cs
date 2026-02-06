using System.Text.Json.Serialization;
using Arrowhead.Client.Dto.Common;

namespace Arrowhead.Client.Dto.Device;

/// <summary>
/// Request DTO for registering a device with Service Registry (ah5).
/// </summary>
public class DeviceRequestDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("addresses")]
    public List<string> Addresses { get; set; } = new();
}

/// <summary>
/// Response DTO for a registered device (ah5).
/// </summary>
public class DeviceResponseDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("addresses")]
    public List<AddressDto> Addresses { get; set; } = new();

    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}

/// <summary>
/// Lookup request for devices (ah5).
/// </summary>
public class DeviceLookupRequestDto
{
    [JsonPropertyName("deviceNames")]
    public List<string>? DeviceNames { get; set; }

    [JsonPropertyName("addressTypes")]
    public List<string>? AddressTypes { get; set; }

    [JsonPropertyName("metadataRequirements")]
    public List<MetadataRequirementDto>? MetadataRequirements { get; set; }
}

/// <summary>
/// Lookup response for devices (ah5).
/// </summary>
public class DeviceLookupResponseDto
{
    [JsonPropertyName("devices")]
    public List<DeviceResponseDto> Devices { get; set; } = new();
}
