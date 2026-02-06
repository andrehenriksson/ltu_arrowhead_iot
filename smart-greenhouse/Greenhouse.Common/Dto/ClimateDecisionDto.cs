namespace Greenhouse.Common.Dto;

/// <summary>
/// Climate decision made by the controller.
/// </summary>
public record ClimateDecisionDto(
    string DecisionType,          // IRRIGATE, VENTILATE, HEAT, COOL, HUMIDIFY
    string Trigger,               // What triggered this decision
    double Confidence,            // 0.0 - 1.0
    List<ClimateActionDto> Actions,
    DateTime Timestamp);

/// <summary>
/// A specific action to take.
/// </summary>
public record ClimateActionDto(
    string TargetSystem,          // greenhouse-actuators, irrigation-controller
    string ServiceToCall,         // controlActuator, controlIrrigation
    object Command);              // The command DTO to send

/// <summary>
/// Combined sensor data for climate analysis.
/// </summary>
public record ClimateAnalysisInputDto(
    PlantConditionsDto? PlantConditions,
    WeatherDataDto? WeatherData,
    List<ActuatorStatusDto>? ActuatorStatuses,
    IrrigationStatusDto? IrrigationStatus);
