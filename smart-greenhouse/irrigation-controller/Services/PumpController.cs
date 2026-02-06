using Greenhouse.Common.Dto;
using Greenhouse.Common.Constants;

namespace IrrigationController.Services;

/// <summary>
/// Simulates the water pump and irrigation system.
/// In a real system, this would interface with actual pump hardware.
/// </summary>
public class PumpController
{
    private readonly ILogger<PumpController> _logger;
    private readonly object _lock = new();
    
    // State
    private bool _isActive = false;
    private double _waterLevel = 85.0;  // Reservoir level %
    private double _flowRate = 2.5;     // L/min
    private DateTime? _lastIrrigationTime = null;
    private DateTime? _stopTime = null;
    private CancellationTokenSource? _irrigationCts = null;

    public PumpController(ILogger<PumpController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Get current irrigation system status.
    /// </summary>
    public IrrigationStatusDto GetStatus()
    {
        lock (_lock)
        {
            int? remainingSeconds = null;
            if (_isActive && _stopTime.HasValue)
            {
                remainingSeconds = Math.Max(0, (int)(_stopTime.Value - DateTime.UtcNow).TotalSeconds);
                if (remainingSeconds == 0)
                {
                    StopPumpInternal();
                }
            }

            return new IrrigationStatusDto(
                IsActive: _isActive,
                WaterLevel: Math.Round(_waterLevel, 1),
                FlowRate: _flowRate,
                LastIrrigationTime: _lastIrrigationTime,
                RemainingSeconds: remainingSeconds,
                Timestamp: DateTime.UtcNow);
        }
    }

    /// <summary>
    /// Execute an irrigation command.
    /// </summary>
    public IrrigationCommandResponseDto ExecuteCommand(IrrigationCommandDto request)
    {
        lock (_lock)
        {
            switch (request.Command.ToUpperInvariant())
            {
                case GreenhouseConstants.CommandStart:
                    return StartPump(request.DurationSeconds ?? 60, request.FlowRate);
                    
                case GreenhouseConstants.CommandStop:
                    return StopPump();
                    
                default:
                    return new IrrigationCommandResponseDto(
                        Command: request.Command,
                        Success: false,
                        Message: $"Unknown command: {request.Command}");
            }
        }
    }

    private IrrigationCommandResponseDto StartPump(int durationSeconds, double? flowRate)
    {
        if (_waterLevel < 10)
        {
            _logger.LogWarning("Cannot start irrigation: water level too low ({Level}%)", _waterLevel);
            return new IrrigationCommandResponseDto(
                Command: GreenhouseConstants.CommandStart,
                Success: false,
                Message: $"Water level too low ({_waterLevel}%)",
                CurrentStatus: GetStatusInternal());
        }

        if (_isActive)
        {
            _logger.LogInformation("Irrigation already active, extending duration");
        }

        _isActive = true;
        _flowRate = flowRate ?? _flowRate;
        _stopTime = DateTime.UtcNow.AddSeconds(durationSeconds);
        _lastIrrigationTime = DateTime.UtcNow;

        // Simulate water consumption
        _ = SimulateWaterConsumption(durationSeconds);

        _logger.LogInformation("Irrigation started: duration={Duration}s, flowRate={FlowRate}L/min",
            durationSeconds, _flowRate);

        return new IrrigationCommandResponseDto(
            Command: GreenhouseConstants.CommandStart,
            Success: true,
            Message: $"Irrigation started for {durationSeconds} seconds",
            CurrentStatus: GetStatusInternal());
    }

    private IrrigationCommandResponseDto StopPump()
    {
        StopPumpInternal();
        
        return new IrrigationCommandResponseDto(
            Command: GreenhouseConstants.CommandStop,
            Success: true,
            Message: "Irrigation stopped",
            CurrentStatus: GetStatusInternal());
    }

    private void StopPumpInternal()
    {
        _isActive = false;
        _stopTime = null;
        _irrigationCts?.Cancel();
        _irrigationCts = null;
        
        _logger.LogInformation("Irrigation stopped");
    }

    private IrrigationStatusDto GetStatusInternal()
    {
        int? remainingSeconds = null;
        if (_isActive && _stopTime.HasValue)
        {
            remainingSeconds = Math.Max(0, (int)(_stopTime.Value - DateTime.UtcNow).TotalSeconds);
        }

        return new IrrigationStatusDto(
            IsActive: _isActive,
            WaterLevel: Math.Round(_waterLevel, 1),
            FlowRate: _flowRate,
            LastIrrigationTime: _lastIrrigationTime,
            RemainingSeconds: remainingSeconds,
            Timestamp: DateTime.UtcNow);
    }

    private async Task SimulateWaterConsumption(int durationSeconds)
    {
        _irrigationCts = new CancellationTokenSource();
        var token = _irrigationCts.Token;

        try
        {
            var endTime = DateTime.UtcNow.AddSeconds(durationSeconds);
            while (DateTime.UtcNow < endTime && !token.IsCancellationRequested)
            {
                await Task.Delay(1000, token);
                
                lock (_lock)
                {
                    if (_isActive)
                    {
                        // Consume water: flowRate L/min = flowRate/60 L/sec
                        // Assume reservoir is 1000L, so each L is 0.1%
                        _waterLevel -= (_flowRate / 60.0) * 0.1;
                        _waterLevel = Math.Max(0, _waterLevel);

                        if (_waterLevel < 5)
                        {
                            _logger.LogWarning("Water level critical! Auto-stopping irrigation.");
                            StopPumpInternal();
                            break;
                        }
                    }
                }
            }

            // Auto-stop when duration expires
            lock (_lock)
            {
                if (_isActive && DateTime.UtcNow >= endTime)
                {
                    StopPumpInternal();
                }
            }
        }
        catch (TaskCanceledException)
        {
            // Normal cancellation
        }
    }

    /// <summary>
    /// Refill the water reservoir (for testing).
    /// </summary>
    public void RefillReservoir(double level = 100)
    {
        lock (_lock)
        {
            _waterLevel = Math.Clamp(level, 0, 100);
            _logger.LogInformation("Reservoir refilled to {Level}%", _waterLevel);
        }
    }
}
