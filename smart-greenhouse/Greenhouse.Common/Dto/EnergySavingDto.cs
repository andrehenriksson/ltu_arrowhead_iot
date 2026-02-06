namespace Greenhouse.Common.Dto;

/// <summary>
/// Energy-saving recommendation from the climate controller.
/// </summary>
public record EnergySavingRecommendationDto(
    string RecommendationType,    // REDUCE_HEATING, REDUCE_COOLING, USE_NATURAL_VENTILATION
    string Reason,                // Human-readable explanation
    double EstimatedSavings,      // Estimated energy savings (%)
    List<RecommendedActionDto> Actions,
    DateTime ValidUntil);

/// <summary>
/// A specific recommended action.
/// </summary>
public record RecommendedActionDto(
    string ActuatorType,
    string SuggestedCommand,
    int? SuggestedLevel,
    string Rationale);
