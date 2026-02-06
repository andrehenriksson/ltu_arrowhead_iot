namespace Greenhouse.Common.Dto;

/// <summary>
/// Status of an actuator (fan, humidifier, heater).
/// </summary>
public record ActuatorStatusDto(
    string ActuatorType,       // FAN, HUMIDIFIER, HEATER
    string ActuatorId,         // Unique identifier
    bool IsActive,             // Currently running
    int Level,                 // 0-100 (%)
    DateTime LastUpdated);

/// <summary>
/// Command to control an actuator.
/// </summary>
public record ActuatorCommandDto(
    string ActuatorType,       // FAN, HUMIDIFIER, HEATER
    string Command,            // START, STOP, SET_LEVEL
    int? Level = null,         // For SET_LEVEL command (0-100)
    int? DurationSeconds = null);  // Optional duration

/// <summary>
/// Response after executing an actuator command.
/// </summary>
public record ActuatorCommandResponseDto(
    string ActuatorType,
    string Command,
    bool Success,
    string Message);
