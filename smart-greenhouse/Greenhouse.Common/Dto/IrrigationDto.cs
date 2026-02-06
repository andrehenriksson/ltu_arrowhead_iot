namespace Greenhouse.Common.Dto;

/// <summary>
/// Irrigation system status.
/// </summary>
public record IrrigationStatusDto(
    bool IsActive,             // Pump currently running
    double WaterLevel,         // Reservoir level (%)
    double FlowRate,           // L/min
    DateTime? LastIrrigationTime,
    int? RemainingSeconds,     // Remaining irrigation time
    DateTime Timestamp);

/// <summary>
/// Command to control irrigation.
/// </summary>
public record IrrigationCommandDto(
    string Command,            // START, STOP
    int? DurationSeconds = null,  // For START command
    double? FlowRate = null);     // Optional flow rate override

/// <summary>
/// Response after executing an irrigation command.
/// </summary>
public record IrrigationCommandResponseDto(
    string Command,
    bool Success,
    string Message,
    IrrigationStatusDto? CurrentStatus = null);
