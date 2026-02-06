using Greenhouse.Common.Dto;
using GreenhouseDashboard.Configuration;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;

namespace GreenhouseDashboard.Services;

/// <summary>
/// Service that aggregates and caches greenhouse data with history tracking.
/// </summary>
public class DataAggregationService : IDisposable
{
    private readonly GreenhouseApiClient _apiClient;
    private readonly DashboardConfig _config;
    private readonly ILogger<DataAggregationService> _logger;
    private readonly Timer _refreshTimer;
    
    // Current state
    public PlantConditionsDto? CurrentPlantConditions { get; private set; }
    public WeatherDataDto? CurrentWeatherData { get; private set; }
    public IrrigationStatusDto? CurrentIrrigationStatus { get; private set; }
    public List<ActuatorStatusDto>? CurrentActuatorStatuses { get; private set; }
    public ClimateStatusDto? CurrentClimateStatus { get; private set; }
    public EnergySavingRecommendationDto? CurrentRecommendation { get; private set; }
    public List<ServiceHealthStatus> ServiceHealthStatuses { get; private set; } = new();
    
    // Historical data (thread-safe collections)
    public ConcurrentQueue<PlantConditionsDto> PlantConditionsHistory { get; } = new();
    public ConcurrentQueue<WeatherDataDto> WeatherDataHistory { get; } = new();
    public ConcurrentQueue<ClimateDecisionDto> DecisionHistory { get; } = new();
    
    // Events for UI updates
    public event Action? OnDataUpdated;
    
    public DateTime LastUpdateTime { get; private set; }
    public bool IsConnected => ServiceHealthStatuses.Any(s => s.IsHealthy);

    public DataAggregationService(
        GreenhouseApiClient apiClient,
        IOptions<DashboardConfig> config,
        ILogger<DataAggregationService> logger)
    {
        _apiClient = apiClient;
        _config = config.Value;
        _logger = logger;
        
        // Start periodic refresh
        _refreshTimer = new Timer(
            async _ => await RefreshAllDataAsync(),
            null,
            TimeSpan.Zero,
            TimeSpan.FromSeconds(_config.RefreshIntervalSeconds));
    }

    public async Task RefreshAllDataAsync()
    {
        try
        {
            // Fetch all data in parallel
            var healthTask = _apiClient.CheckAllServicesHealthAsync();
            var plantTask = _apiClient.GetPlantConditionsAsync();
            var weatherTask = _apiClient.GetWeatherDataAsync();
            var irrigationTask = _apiClient.GetIrrigationStatusAsync();
            var actuatorsTask = _apiClient.GetAllActuatorStatusesAsync();
            var climateTask = _apiClient.GetClimateStatusAsync();
            var recommendationTask = _apiClient.GetEnergySavingRecommendationAsync();
            
            await Task.WhenAll(healthTask, plantTask, weatherTask, irrigationTask, actuatorsTask, climateTask, recommendationTask);
            
            ServiceHealthStatuses = await healthTask;
            
            // Update current values
            var plantConditions = await plantTask;
            if (plantConditions != null)
            {
                CurrentPlantConditions = plantConditions;
                AddToHistory(PlantConditionsHistory, plantConditions);
            }
            
            var weatherData = await weatherTask;
            if (weatherData != null)
            {
                CurrentWeatherData = weatherData;
                AddToHistory(WeatherDataHistory, weatherData);
            }
            
            CurrentIrrigationStatus = await irrigationTask;
            CurrentActuatorStatuses = await actuatorsTask;
            CurrentClimateStatus = await climateTask;
            CurrentRecommendation = await recommendationTask;
            
            // Track decisions
            if (CurrentClimateStatus?.LatestDecision != null)
            {
                AddToHistory(DecisionHistory, CurrentClimateStatus.LatestDecision);
            }
            
            LastUpdateTime = DateTime.UtcNow;
            
            // Notify UI
            OnDataUpdated?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh dashboard data");
        }
    }

    private void AddToHistory<T>(ConcurrentQueue<T> queue, T item)
    {
        queue.Enqueue(item);
        
        // Trim old entries based on retention policy
        var maxEntries = (_config.HistoryRetentionMinutes * 60) / _config.RefreshIntervalSeconds;
        while (queue.Count > maxEntries)
        {
            queue.TryDequeue(out _);
        }
    }

    public void Dispose()
    {
        _refreshTimer.Dispose();
    }
}
