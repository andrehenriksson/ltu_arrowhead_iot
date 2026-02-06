using System.Net.Http.Json;
using System.Security.Cryptography.X509Certificates;
using Greenhouse.Common.Dto;
using GreenhouseDashboard.Configuration;
using Microsoft.Extensions.Options;

namespace GreenhouseDashboard.Services;

/// <summary>
/// HTTP client for communicating with greenhouse services.
/// </summary>
public class GreenhouseApiClient : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly GreenhouseServicesConfig _config;
    private readonly ILogger<GreenhouseApiClient> _logger;

    public GreenhouseApiClient(
        IOptions<GreenhouseServicesConfig> config,
        IOptions<CertificateConfig> certConfig,
        ILogger<GreenhouseApiClient> logger)
    {
        _config = config.Value;
        _logger = logger;

        var handler = new HttpClientHandler();

        // Configure SSL if needed
        if (_config.UseSsl)
        {
            // Load truststore for server certificate validation
            X509Certificate2Collection? trustStore = null;
            if (!string.IsNullOrEmpty(certConfig.Value.TrustStorePath))
            {
                try
                {
                    trustStore = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                        certConfig.Value.TrustStorePath,
                        certConfig.Value.TrustStorePassword);
                    _logger.LogInformation("Loaded {Count} certificate(s) from truststore", trustStore.Count);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load truststore");
                }
            }

            // Load client certificate
            if (!string.IsNullOrEmpty(certConfig.Value.KeyStorePath))
            {
                try
                {
                    var cert = X509CertificateLoader.LoadPkcs12FromFile(
                        certConfig.Value.KeyStorePath,
                        certConfig.Value.KeyStorePassword);
                    handler.ClientCertificates.Add(cert);
                    _logger.LogInformation("Loaded client certificate: {Subject}", cert.Subject);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to load client certificate from {Path}", certConfig.Value.KeyStorePath);
                }
            }

            // Custom server certificate validation using truststore
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
            {
                // If no SSL errors, accept
                if (errors == System.Net.Security.SslPolicyErrors.None)
                    return true;

                if (cert == null)
                    return false;

                // If we have a truststore, validate against it
                if (trustStore != null && trustStore.Count > 0)
                {
                    using var customChain = new X509Chain();
                    customChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                    customChain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
                    
                    foreach (var trustedCert in trustStore)
                    {
                        customChain.ChainPolicy.ExtraStore.Add(trustedCert);
                    }

                    if (customChain.Build(new X509Certificate2(cert)))
                    {
                        // Check if any cert in the chain is in our truststore
                        foreach (var chainElement in customChain.ChainElements)
                        {
                            foreach (var trustedCert in trustStore)
                            {
                                if (chainElement.Certificate.Thumbprint == trustedCert.Thumbprint)
                                    return true;
                            }
                        }
                    }
                }

                // For development: accept all certs if truststore validation fails
                _logger.LogWarning("Server certificate validation failed for {Subject}, accepting anyway", cert.Subject);
                return true;
            };
        }

        _httpClient = new HttpClient(handler);
        _httpClient.Timeout = TimeSpan.FromSeconds(10);

        // Add declared authentication header if configured
        if (_config.AuthenticationMode == "Declared")
        {
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer SYSTEM//{_config.DeclaredSystemName}");
        }
    }

    // ========================================================================
    // Greenhouse Sensors API
    // ========================================================================

    public async Task<PlantConditionsDto?> GetPlantConditionsAsync()
    {
        try
        {
            var url = $"{_config.GetSensorsBaseUrl()}/api/conditions";
            return await _httpClient.GetFromJsonAsync<PlantConditionsDto>(url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get plant conditions");
            return null;
        }
    }

    public async Task<bool> SimulatePlantConditionsAsync(PlantConditionsDto conditions)
    {
        try
        {
            var url = $"{_config.GetSensorsBaseUrl()}/api/conditions/simulate";
            var response = await _httpClient.PostAsJsonAsync(url, conditions);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to simulate plant conditions");
            return false;
        }
    }

    // ========================================================================
    // Weather Station API
    // ========================================================================

    public async Task<WeatherDataDto?> GetWeatherDataAsync()
    {
        try
        {
            var url = $"{_config.GetWeatherStationBaseUrl()}/api/weather";
            return await _httpClient.GetFromJsonAsync<WeatherDataDto>(url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get weather data");
            return null;
        }
    }

    // ========================================================================
    // Climate Controller API
    // ========================================================================

    public async Task<ClimateStatusDto?> GetClimateStatusAsync()
    {
        try
        {
            var url = $"{_config.GetClimateControllerBaseUrl()}/api/status";
            return await _httpClient.GetFromJsonAsync<ClimateStatusDto>(url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get climate status");
            return null;
        }
    }

    public async Task<EnergySavingRecommendationDto?> GetEnergySavingRecommendationAsync()
    {
        try
        {
            var url = $"{_config.GetClimateControllerBaseUrl()}/api/energy";
            return await _httpClient.GetFromJsonAsync<EnergySavingRecommendationDto>(url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get energy recommendation");
            return null;
        }
    }

    public async Task<bool> TriggerOrchestrationAsync()
    {
        try
        {
            var url = $"{_config.GetClimateControllerBaseUrl()}/api/trigger";
            var response = await _httpClient.PostAsync(url, null);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to trigger orchestration");
            return false;
        }
    }

    // ========================================================================
    // Irrigation Controller API
    // ========================================================================

    public async Task<IrrigationStatusDto?> GetIrrigationStatusAsync()
    {
        try
        {
            var url = $"{_config.GetIrrigationControllerBaseUrl()}/api/irrigation";
            return await _httpClient.GetFromJsonAsync<IrrigationStatusDto>(url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get irrigation status");
            return null;
        }
    }

    public async Task<IrrigationCommandResponseDto?> ControlIrrigationAsync(IrrigationCommandDto command)
    {
        try
        {
            var url = $"{_config.GetIrrigationControllerBaseUrl()}/api/irrigation/control";
            var response = await _httpClient.PostAsJsonAsync(url, command);
            return await response.Content.ReadFromJsonAsync<IrrigationCommandResponseDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to control irrigation");
            return null;
        }
    }

    // ========================================================================
    // Actuators API
    // ========================================================================

    public async Task<List<ActuatorStatusDto>?> GetAllActuatorStatusesAsync()
    {
        try
        {
            var url = $"{_config.GetActuatorsBaseUrl()}/api/actuator";
            return await _httpClient.GetFromJsonAsync<List<ActuatorStatusDto>>(url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get actuator statuses");
            return null;
        }
    }

    public async Task<ActuatorStatusDto?> GetActuatorStatusAsync(string actuatorType)
    {
        try
        {
            var url = $"{_config.GetActuatorsBaseUrl()}/api/actuator/{actuatorType}";
            return await _httpClient.GetFromJsonAsync<ActuatorStatusDto>(url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get actuator status for {Type}", actuatorType);
            return null;
        }
    }

    public async Task<ActuatorCommandResponseDto?> ControlActuatorAsync(ActuatorCommandDto command)
    {
        try
        {
            var url = $"{_config.GetActuatorsBaseUrl()}/api/actuator/control";
            var response = await _httpClient.PostAsJsonAsync(url, command);
            return await response.Content.ReadFromJsonAsync<ActuatorCommandResponseDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to control actuator");
            return null;
        }
    }

    // ========================================================================
    // Health Checks
    // ========================================================================

    public async Task<ServiceHealthStatus> CheckServiceHealthAsync(string serviceName, string baseUrl)
    {
        try
        {
            var response = await _httpClient.GetAsync($"{baseUrl}/health");
            return new ServiceHealthStatus(serviceName, response.IsSuccessStatusCode, DateTime.UtcNow);
        }
        catch
        {
            return new ServiceHealthStatus(serviceName, false, DateTime.UtcNow);
        }
    }

    public async Task<List<ServiceHealthStatus>> CheckAllServicesHealthAsync()
    {
        var tasks = new List<Task<ServiceHealthStatus>>
        {
            CheckServiceHealthAsync("greenhouse-sensors", _config.GetSensorsBaseUrl()),
            CheckServiceHealthAsync("weather-station", _config.GetWeatherStationBaseUrl()),
            CheckServiceHealthAsync("climate-controller", _config.GetClimateControllerBaseUrl()),
            CheckServiceHealthAsync("irrigation-controller", _config.GetIrrigationControllerBaseUrl()),
            CheckServiceHealthAsync("greenhouse-actuators", _config.GetActuatorsBaseUrl())
        };

        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}

/// <summary>
/// Health status of a service.
/// </summary>
public record ServiceHealthStatus(string ServiceName, bool IsHealthy, DateTime CheckedAt);

/// <summary>
/// Combined status returned by climate controller.
/// </summary>
public record ClimateStatusDto(
    PlantConditionsDto? PlantConditions,
    WeatherDataDto? WeatherData,
    ClimateDecisionDto? LatestDecision,
    EnergySavingRecommendationDto? Recommendation,
    DateTime Timestamp);
