using System.Text.Json.Serialization;
using Arrowhead.Client.Dto.Common;
using Arrowhead.Client.Dto.Device;

namespace Arrowhead.Client.Dto.System;

/// <summary>
/// Request DTO for registering a system with Service Registry (ah5).
/// Note: In ah5, the system name is typically extracted from the certificate/token,
/// so this is used for providing additional system metadata.
/// </summary>
public class SystemRegisterRequestDto
{
    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("addresses")]
    public List<string> Addresses { get; set; } = new();

    [JsonPropertyName("deviceName")]
    public string? DeviceName { get; set; }
}

/// <summary>
/// Full system request DTO (ah5) - used when system name must be specified explicitly.
/// </summary>
public class SystemRequestDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("addresses")]
    public List<string> Addresses { get; set; } = new();

    [JsonPropertyName("deviceName")]
    public string? DeviceName { get; set; }
}

/// <summary>
/// Response DTO for a registered system (ah5).
/// </summary>
public class SystemResponseDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("metadata")]
    public Dictionary<string, object>? Metadata { get; set; }

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("addresses")]
    public List<AddressDto> Addresses { get; set; } = new();

    [JsonPropertyName("device")]
    public DeviceResponseDto? Device { get; set; }

    [JsonPropertyName("createdAt")]
    public string? CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }
}

/// <summary>
/// Lookup request for systems (ah5).
/// </summary>
public class SystemLookupRequestDto
{
    [JsonPropertyName("systemNames")]
    public List<string>? SystemNames { get; set; }

    [JsonPropertyName("deviceNames")]
    public List<string>? DeviceNames { get; set; }

    [JsonPropertyName("versions")]
    public List<string>? Versions { get; set; }

    [JsonPropertyName("addressTypes")]
    public List<string>? AddressTypes { get; set; }

    [JsonPropertyName("metadataRequirements")]
    public List<MetadataRequirementDto>? MetadataRequirements { get; set; }
}

/// <summary>
/// Lookup response for systems (ah5).
/// </summary>
public class SystemLookupResponseDto
{
    [JsonPropertyName("systems")]
    public List<SystemResponseDto> Systems { get; set; } = new();
}
