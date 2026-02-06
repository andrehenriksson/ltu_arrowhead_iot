using Greenhouse.Common.Dto;
using Greenhouse.Common.Constants;

namespace GreenhouseActuators.Services;

/// <summary>
/// Simulates control of fans, humidifier, and heater in the plant chamber.
/// In a real system, this would interface with actual hardware.
/// </summary>
public class ActuatorController
{
    private readonly ILogger<ActuatorController> _logger;
    private readonly Dictionary<string, ActuatorState> _actuators;

    public ActuatorController(ILogger<ActuatorController> logger)
    {
        _logger = logger;
        
        // Initialize simulated actuators
        _actuators = new Dictionary<string, ActuatorState>
        {
            [GreenhouseConstants.ActuatorTypeFan] = new ActuatorState 
            { 
                ActuatorType = GreenhouseConstants.ActuatorTypeFan,
                ActuatorId = "FAN-001"
            },
            [GreenhouseConstants.ActuatorTypeHumidifier] = new ActuatorState 
            { 
                ActuatorType = GreenhouseConstants.ActuatorTypeHumidifier,
                ActuatorId = "HUM-001"
            },
            [GreenhouseConstants.ActuatorTypeHeater] = new ActuatorState 
            { 
                ActuatorType = GreenhouseConstants.ActuatorTypeHeater,
                ActuatorId = "HEAT-001"
            }
        };
    }

    /// <summary>
    /// Get status of all actuators.
    /// </summary>
    public List<ActuatorStatusDto> GetAllStatus()
    {
        return _actuators.Values.Select(a => a.ToDto()).ToList();
    }

    /// <summary>
    /// Get status of a specific actuator type.
    /// </summary>
    public ActuatorStatusDto? GetStatus(string actuatorType)
    {
        return _actuators.TryGetValue(actuatorType.ToUpperInvariant(), out var state) 
            ? state.ToDto() 
            : null;
    }

    /// <summary>
    /// Execute a command on an actuator.
    /// </summary>
    public ActuatorCommandResponseDto ExecuteCommand(ActuatorCommandDto request)
    {
        var type = request.ActuatorType.ToUpperInvariant();
        
        if (!_actuators.TryGetValue(type, out var actuator))
        {
            return new ActuatorCommandResponseDto(
                ActuatorType: request.ActuatorType,
                Command: request.Command,
                Success: false,
                Message: $"Unknown actuator type: {request.ActuatorType}");
        }

        var cmd = request.Command.ToUpperInvariant();
        
        switch (cmd)
        {
            case GreenhouseConstants.CommandStart:
                actuator.IsActive = true;
                actuator.Level = request.Level ?? 100;
                actuator.LastUpdated = DateTime.UtcNow;
                
                if (request.DurationSeconds.HasValue)
                {
                    // Schedule auto-stop (simplified - in real system would use proper scheduling)
                    _ = AutoStopAfter(actuator, request.DurationSeconds.Value);
                }
                
                _logger.LogInformation("Actuator {Type} STARTED at level {Level}%", type, actuator.Level);
                break;
                
            case GreenhouseConstants.CommandStop:
                actuator.IsActive = false;
                actuator.Level = 0;
                actuator.LastUpdated = DateTime.UtcNow;
                
                _logger.LogInformation("Actuator {Type} STOPPED", type);
                break;
                
            case GreenhouseConstants.CommandSetLevel:
                actuator.Level = Math.Clamp(request.Level ?? 50, 0, 100);
                actuator.IsActive = actuator.Level > 0;
                actuator.LastUpdated = DateTime.UtcNow;
                
                _logger.LogInformation("Actuator {Type} set to level {Level}%", type, actuator.Level);
                break;
                
            default:
                return new ActuatorCommandResponseDto(
                    ActuatorType: request.ActuatorType,
                    Command: request.Command,
                    Success: false,
                    Message: $"Unknown command: {request.Command}");
        }

        return new ActuatorCommandResponseDto(
            ActuatorType: request.ActuatorType,
            Command: request.Command,
            Success: true,
            Message: $"Actuator {type} command executed successfully");
    }

    private async Task AutoStopAfter(ActuatorState actuator, int seconds)
    {
        await Task.Delay(TimeSpan.FromSeconds(seconds));
        
        if (actuator.IsActive)
        {
            actuator.IsActive = false;
            actuator.Level = 0;
            actuator.LastUpdated = DateTime.UtcNow;
            
            _logger.LogInformation("Actuator {Type} auto-stopped after {Seconds}s", 
                actuator.ActuatorType, seconds);
        }
    }

    private class ActuatorState
    {
        public string ActuatorType { get; set; } = "";
        public string ActuatorId { get; set; } = "";
        public bool IsActive { get; set; } = false;
        public int Level { get; set; } = 0;
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

        public ActuatorStatusDto ToDto() => new(
            ActuatorType: ActuatorType,
            ActuatorId: ActuatorId,
            IsActive: IsActive,
            Level: Level,
            LastUpdated: LastUpdated);
    }
}
