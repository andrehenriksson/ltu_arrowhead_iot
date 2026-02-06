using System.Text.Json.Serialization;

namespace ArrowheadPortal.Client.Models;

/// <summary>
/// Page request for pagination
/// </summary>
public record PageDto(
    [property: JsonPropertyName("page")] int Page = 0,
    [property: JsonPropertyName("size")] int Size = 100,
    [property: JsonPropertyName("direction")] string Direction = "ASC",
    [property: JsonPropertyName("sortField")] string? SortField = null
);

/// <summary>
/// Metadata requirement for filtering
/// </summary>
public record MetadataRequirementDto(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("value")] string? Value = null
);

/// <summary>
/// Error response from Arrowhead
/// </summary>
public record ErrorResponse(
    [property: JsonPropertyName("errorMessage")] string ErrorMessage,
    [property: JsonPropertyName("errorCode")] int ErrorCode,
    [property: JsonPropertyName("exceptionType")] string? ExceptionType,
    [property: JsonPropertyName("origin")] string? Origin
);
