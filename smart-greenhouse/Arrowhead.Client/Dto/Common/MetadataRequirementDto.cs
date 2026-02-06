using System.Text.Json.Serialization;

namespace Arrowhead.Client.Dto.Common;

/// <summary>
/// DTO for specifying metadata requirements in lookups and orchestration (ah5).
/// </summary>
public class MetadataRequirementDto
{
    /// <summary>
    /// The metadata key to match.
    /// </summary>
    [JsonPropertyName("key")]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// The expected value for the metadata key.
    /// </summary>
    [JsonPropertyName("value")]
    public object? Value { get; set; }

    /// <summary>
    /// Whether the requirement is mandatory.
    /// </summary>
    [JsonPropertyName("mandatory")]
    public bool Mandatory { get; set; } = true;

    public MetadataRequirementDto() { }

    public MetadataRequirementDto(string key, object? value, bool mandatory = true)
    {
        Key = key;
        Value = value;
        Mandatory = mandatory;
    }
}
