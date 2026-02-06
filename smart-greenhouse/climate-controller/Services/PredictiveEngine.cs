using Greenhouse.Common.Constants;
using Greenhouse.Common.Dto;

namespace ClimateController.Services;

/// <summary>
/// Predictive engine that analyzes conditions and makes control decisions.
/// Uses simple rule-based logic (can be extended with ML).
/// </summary>
public class PredictiveEngine
{
    private readonly ILogger<PredictiveEngine> _logger;

    // Configurable thresholds
    public double MinTemperature { get; set; } = GreenhouseConstants.DefaultMinTemperature;
    public double MaxTemperature { get; set; } = GreenhouseConstants.DefaultMaxTemperature;
    public double MinHumidity { get; set; } = GreenhouseConstants.DefaultMinHumidity;
    public double MaxHumidity { get; set; } = GreenhouseConstants.DefaultMaxHumidity;
    public double MinCo2 { get; set; } = GreenhouseConstants.DefaultMinCo2;
    public double MaxCo2 { get; set; } = GreenhouseConstants.DefaultMaxCo2;

    public PredictiveEngine(ILogger<PredictiveEngine> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Analyze plant and weather conditions to produce a climate decision.
    /// </summary>
    public ClimateDecisionDto? AnalyzeAndDecide(ClimateAnalysisInputDto input)
    {
        if (input.PlantConditions is null)
        {
            _logger.LogWarning("Cannot analyze: no plant conditions data");
            return null;
        }

        var plant = input.PlantConditions;
        var weather = input.WeatherData;
        var actions = new List<ClimateActionDto>();
        string? decisionType = null;
        string? trigger = null;
        double confidence = 0.0;

        _logger.LogInformation("Analyzing conditions: Plant[Temp={Temp}°C, Humidity={Humidity}%, CO2={Co2}ppm]",
            plant.Temperature, plant.Humidity, plant.Co2Level);

        // Rule 1: Low humidity → Start irrigation or humidifier
        if (plant.Humidity < MinHumidity)
        {
            decisionType = "HUMIDIFY";
            trigger = $"Humidity ({plant.Humidity}%) below threshold ({MinHumidity}%)";
            confidence = CalculateConfidence(plant.Humidity, MinHumidity, 10);

            // Prefer irrigation if weather is not rainy
            if (weather?.Condition is not ("rain" or "heavy_rain" or "light_rain"))
            {
                actions.Add(new ClimateActionDto(
                    TargetSystem: "irrigation-controller",
                    ServiceToCall: GreenhouseConstants.ControlIrrigationService,
                    Command: new IrrigationCommandDto(
                        Command: GreenhouseConstants.CommandStart,
                        DurationSeconds: 120)));
            }

            // Also activate humidifier
            actions.Add(new ClimateActionDto(
                TargetSystem: "greenhouse-actuators",
                ServiceToCall: GreenhouseConstants.ControlActuatorService,
                Command: new ActuatorCommandDto(
                    ActuatorType: GreenhouseConstants.ActuatorTypeHumidifier,
                    Command: GreenhouseConstants.CommandStart,
                    DurationSeconds: 300)));
        }
        // Rule 2: High humidity → Ventilate
        else if (plant.Humidity > MaxHumidity)
        {
            decisionType = "VENTILATE";
            trigger = $"Humidity ({plant.Humidity}%) above threshold ({MaxHumidity}%)";
            confidence = CalculateConfidence(plant.Humidity - MaxHumidity, 0, 15);

            actions.Add(new ClimateActionDto(
                TargetSystem: "greenhouse-actuators",
                ServiceToCall: GreenhouseConstants.ControlActuatorService,
                Command: new ActuatorCommandDto(
                    ActuatorType: GreenhouseConstants.ActuatorTypeFan,
                    Command: GreenhouseConstants.CommandStart,
                    Level: 80,
                    DurationSeconds: 600)));
        }

        // Rule 3: High temperature → Cool down
        if (plant.Temperature > MaxTemperature)
        {
            if (decisionType == null)
            {
                decisionType = "COOL";
                trigger = $"Temperature ({plant.Temperature}°C) above threshold ({MaxTemperature}°C)";
                confidence = CalculateConfidence(plant.Temperature - MaxTemperature, 0, 5);
            }

            // Use natural ventilation if outside is cooler
            if (weather != null && weather.Temperature < plant.Temperature - 2)
            {
                actions.Add(new ClimateActionDto(
                    TargetSystem: "greenhouse-actuators",
                    ServiceToCall: GreenhouseConstants.ControlActuatorService,
                    Command: new ActuatorCommandDto(
                        ActuatorType: GreenhouseConstants.ActuatorTypeFan,
                        Command: GreenhouseConstants.CommandSetLevel,
                        Level: 100)));

                _logger.LogInformation("Using natural ventilation: outside ({Outside}°C) cooler than inside ({Inside}°C)",
                    weather.Temperature, plant.Temperature);
            }
        }
        // Rule 4: Low temperature → Heat up
        else if (plant.Temperature < MinTemperature)
        {
            if (decisionType == null)
            {
                decisionType = "HEAT";
                trigger = $"Temperature ({plant.Temperature}°C) below threshold ({MinTemperature}°C)";
                confidence = CalculateConfidence(MinTemperature - plant.Temperature, 0, 5);
            }

            actions.Add(new ClimateActionDto(
                TargetSystem: "greenhouse-actuators",
                ServiceToCall: GreenhouseConstants.ControlActuatorService,
                Command: new ActuatorCommandDto(
                    ActuatorType: GreenhouseConstants.ActuatorTypeHeater,
                    Command: GreenhouseConstants.CommandStart)));
        }

        // Rule 5: High CO2 → Ventilate
        if (plant.Co2Level > MaxCo2)
        {
            if (decisionType == null)
            {
                decisionType = "VENTILATE";
                trigger = $"CO2 ({plant.Co2Level}ppm) above threshold ({MaxCo2}ppm)";
                confidence = CalculateConfidence(plant.Co2Level - MaxCo2, 0, 200);
            }

            actions.Add(new ClimateActionDto(
                TargetSystem: "greenhouse-actuators",
                ServiceToCall: GreenhouseConstants.ControlActuatorService,
                Command: new ActuatorCommandDto(
                    ActuatorType: GreenhouseConstants.ActuatorTypeFan,
                    Command: GreenhouseConstants.CommandSetLevel,
                    Level: 60)));
        }

        // No action needed
        if (decisionType == null || actions.Count == 0)
        {
            _logger.LogInformation("All conditions within acceptable range. No action needed.");
            return null;
        }

        var decision = new ClimateDecisionDto(
            DecisionType: decisionType,
            Trigger: trigger!,
            Confidence: Math.Round(confidence, 2),
            Actions: actions,
            Timestamp: DateTime.UtcNow);

        _logger.LogInformation("Decision: {Type} (confidence: {Conf}%) - {ActionCount} actions",
            decision.DecisionType, decision.Confidence * 100, decision.Actions.Count);

        return decision;
    }

    /// <summary>
    /// Generate energy-saving recommendations based on current conditions.
    /// </summary>
    public EnergySavingRecommendationDto? GetEnergySavingRecommendation(
        ClimateAnalysisInputDto input)
    {
        var actions = new List<RecommendedActionDto>();
        string? recommendationType = null;
        string? reason = null;
        double estimatedSavings = 0;

        if (input.PlantConditions == null || input.WeatherData == null)
            return null;

        var plant = input.PlantConditions;
        var weather = input.WeatherData;

        // If outside is cooler and inside needs cooling → use natural ventilation
        if (plant.Temperature > 24 && weather.Temperature < plant.Temperature - 3)
        {
            recommendationType = "USE_NATURAL_VENTILATION";
            reason = $"Outside temp ({weather.Temperature}°C) is cooler than inside ({plant.Temperature}°C). " +
                    "Use fans instead of AC for cooling.";
            estimatedSavings = 30;

            actions.Add(new RecommendedActionDto(
                ActuatorType: GreenhouseConstants.ActuatorTypeFan,
                SuggestedCommand: GreenhouseConstants.CommandSetLevel,
                SuggestedLevel: 70,
                Rationale: "Natural ventilation can reduce inside temperature"));
        }
        // If it's raining → skip irrigation
        else if (weather.Condition is "rain" or "heavy_rain" && plant.Humidity < 70)
        {
            recommendationType = "SKIP_IRRIGATION";
            reason = "Rain detected outside. Natural moisture may increase humidity without irrigation.";
            estimatedSavings = 40;
        }
        // If sunny and warm → reduce heating
        else if (weather.Condition == "sunny" && weather.Temperature > 15 && plant.Temperature > 20)
        {
            recommendationType = "REDUCE_HEATING";
            reason = "Sunny conditions provide natural heating. Reduce artificial heating.";
            estimatedSavings = 25;

            actions.Add(new RecommendedActionDto(
                ActuatorType: GreenhouseConstants.ActuatorTypeHeater,
                SuggestedCommand: GreenhouseConstants.CommandStop,
                SuggestedLevel: null,
                Rationale: "Solar radiation provides sufficient heating"));
        }

        if (recommendationType == null)
            return null;

        return new EnergySavingRecommendationDto(
            RecommendationType: recommendationType,
            Reason: reason!,
            EstimatedSavings: estimatedSavings,
            Actions: actions,
            ValidUntil: DateTime.UtcNow.AddMinutes(30));
    }

    private static double CalculateConfidence(double value, double threshold, double range)
    {
        var deviation = Math.Abs(value - threshold);
        return Math.Min(1.0, deviation / range);
    }
}
