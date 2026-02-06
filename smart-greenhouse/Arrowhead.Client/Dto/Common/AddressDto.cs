using System.Text.Json.Serialization;

namespace Arrowhead.Client.Dto.Common;

/// <summary>
/// Represents an address in Arrowhead v5.2 format.
/// Supports multiple address types (IPv4, IPv6, hostname, etc.)
/// </summary>
public class AddressDto
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "IPV4";

    [JsonPropertyName("address")]
    public string Address { get; set; } = string.Empty;

    public AddressDto() { }

    public AddressDto(string type, string address)
    {
        Type = type;
        Address = address;
    }

    /// <summary>
    /// Creates an IPv4 address DTO.
    /// </summary>
    public static AddressDto IPv4(string address) => new("IPV4", address);

    /// <summary>
    /// Creates an IPv6 address DTO.
    /// </summary>
    public static AddressDto IPv6(string address) => new("IPV6", address);

    /// <summary>
    /// Creates a hostname address DTO.
    /// </summary>
    public static AddressDto Hostname(string hostname) => new("HOSTNAME", hostname);
}
