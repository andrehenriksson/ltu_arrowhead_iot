using Arrowhead.Consumer;
using Greenhouse.Common.Constants;
using Greenhouse.Common.Dto;

namespace ClimateController.Services;

/// <summary>
/// Orchestrates climate control by consuming sensor data and issuing commands.
/// Runs as a background service.
/// </summary>
public class ClimateOrchestrationService : BackgroundService
{
    private readonly ArrowheadConsumerService _consumer;
    private readonly PredictiveEngine _predictiveEngine;
    private readonly ILogger<ClimateOrchestrationService> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(10);

    // Latest data (for API exposure)
    private PlantConditionsDto? _latestPlantConditions;
    private WeatherDataDto? _latestWeatherData;
    private ClimateDecisionDto? _latestDecision;
    private EnergySavingRecommendationDto? _latestRecommendation;

    public ClimateOrchestrationService(
        ArrowheadConsumerService consumer,
        PredictiveEngine predictiveEngine,
        ILogger<ClimateOrchestrationService> logger)
    {
        _consumer = consumer;
        _predictiveEngine = predictiveEngine;
        _logger = logger;
    }

    public PlantConditionsDto? LatestPlantConditions => _latestPlantConditions;
    public WeatherDataDto? LatestWeatherData => _latestWeatherData;
    public ClimateDecisionDto? LatestDecision => _latestDecision;
    public EnergySavingRecommendationDto? LatestRecommendation => _latestRecommendation;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Climate Orchestration Service starting...");

        // Wait for initial startup
        await Task.Delay(5000, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOrchestrationCycle(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in orchestration cycle");
            }

            await Task.Delay(_pollInterval, stoppingToken);
        }
    }

    private async Task RunOrchestrationCycle(CancellationToken stoppingToken)
    {
        _logger.LogDebug("=== Starting orchestration cycle ===");

        // Step 1: Fetch plant conditions from greenhouse-sensors
        try
        {
            _latestPlantConditions = await _consumer.OrchestrateAndConsumeAsync<PlantConditionsDto>(
                GreenhouseConstants.GetPlantConditionsService,
                HttpMethod.Get);

            if (_latestPlantConditions != null)
            {
                _logger.LogInformation("Plant conditions: Temp={Temp}°C, Humidity={Humidity}%, CO2={Co2}ppm",
                    _latestPlantConditions.Temperature,
                    _latestPlantConditions.Humidity,
                    _latestPlantConditions.Co2Level);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch plant conditions");
        }

        // Step 2: Fetch weather data from weather-station
        try
        {
            _latestWeatherData = await _consumer.OrchestrateAndConsumeAsync<WeatherDataDto>(
                GreenhouseConstants.GetWeatherDataService,
                HttpMethod.Get);

            if (_latestWeatherData != null)
            {
                _logger.LogInformation("Weather: Temp={Temp}°C, Humidity={Humidity}%, Condition={Condition}",
                    _latestWeatherData.Temperature,
                    _latestWeatherData.Humidity,
                    _latestWeatherData.Condition);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch weather data");
        }

        // Step 3: Analyze and make decisions
        var input = new ClimateAnalysisInputDto(
            PlantConditions: _latestPlantConditions,
            WeatherData: _latestWeatherData,
            ActuatorStatuses: null,  // Could fetch if needed
            IrrigationStatus: null);

        _latestDecision = _predictiveEngine.AnalyzeAndDecide(input);
        _latestRecommendation = _predictiveEngine.GetEnergySavingRecommendation(input);

        // Step 4: Execute actions if decision was made
        if (_latestDecision != null)
        {
            await ExecuteActions(_latestDecision.Actions, stoppingToken);
        }

        _logger.LogDebug("=== Orchestration cycle complete ===");
    }

    private async Task ExecuteActions(List<ClimateActionDto> actions, CancellationToken stoppingToken)
    {
        foreach (var action in actions)
        {
            _logger.LogInformation("Executing action: {Service} on {Target}",
                action.ServiceToCall, action.TargetSystem);

            try
            {
                if (action.ServiceToCall == GreenhouseConstants.ControlIrrigationService)
                {
                    var command = action.Command as IrrigationCommandDto 
                        ?? System.Text.Json.JsonSerializer.Deserialize<IrrigationCommandDto>(
                            System.Text.Json.JsonSerializer.Serialize(action.Command));

                    if (command != null)
                    {
                        var result = await _consumer.OrchestrateAndConsumeAsync<IrrigationCommandResponseDto>(
                            GreenhouseConstants.ControlIrrigationService,
                            HttpMethod.Post,
                            body: command);

                        _logger.LogInformation("Irrigation command result: {Success} - {Message}",
                            result?.Success, result?.Message);
                    }
                }
                else if (action.ServiceToCall == GreenhouseConstants.ControlActuatorService)
                {
                    var command = action.Command as ActuatorCommandDto
                        ?? System.Text.Json.JsonSerializer.Deserialize<ActuatorCommandDto>(
                            System.Text.Json.JsonSerializer.Serialize(action.Command));

                    if (command != null)
                    {
                        var result = await _consumer.OrchestrateAndConsumeAsync<ActuatorCommandResponseDto>(
                            GreenhouseConstants.ControlActuatorService,
                            HttpMethod.Post,
                            body: command);

                        _logger.LogInformation("Actuator command result: {Success} - {Message}",
                            result?.Success, result?.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to execute action: {Service}", action.ServiceToCall);
            }
        }
    }

    /// <summary>
    /// Manually trigger an orchestration cycle (for testing).
    /// </summary>
    public async Task TriggerOrchestrationAsync()
    {
        await RunOrchestrationCycle(CancellationToken.None);
    }
}
