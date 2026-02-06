using Arrowhead.Client;
using Arrowhead.Client.Dto.Device;
using Arrowhead.Client.Dto.Service;
using Arrowhead.Client.Dto.System;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Arrowhead.Client.Settings;

namespace Arrowhead.Provider;

/// <summary>
/// Background service that manages Arrowhead service registration lifecycle.
/// Handles device/system/service registration on startup and cleanup on shutdown.
/// </summary>
public class ArrowheadProviderService : IHostedService
{
    private readonly ArrowheadClient _client;
    private readonly ArrowheadSettings _arrowheadSettings;
    private readonly SystemSettings _systemSettings;
    private readonly DeviceSettings? _deviceSettings;
    private readonly ILogger<ArrowheadProviderService> _logger;
    private readonly List<ServiceDefinition> _serviceDefinitions;
    private readonly List<string> _registeredInstanceIds = new();

    public ArrowheadProviderService(
        ArrowheadClient client,
        IOptions<ArrowheadSettings> arrowheadSettings,
        IOptions<SystemSettings> systemSettings,
        ILogger<ArrowheadProviderService> logger,
        IEnumerable<ServiceDefinition> serviceDefinitions,
        IOptions<DeviceSettings>? deviceSettings = null)
    {
        _client = client;
        _arrowheadSettings = arrowheadSettings.Value;
        _systemSettings = systemSettings.Value;
        _deviceSettings = deviceSettings?.Value;
        _logger = logger;
        _serviceDefinitions = serviceDefinitions.ToList();
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("ArrowheadProviderService starting...");

        try
        {
            // Step 1: Register device (if configured)
            if (_deviceSettings != null)
            {
                var deviceRequest = _client.GetDeviceRequest();
                await _client.EnsureDeviceRegisteredAsync(deviceRequest);
            }

            // Step 2: Register system
            var systemRequest = _client.GetSystemRegisterRequest();
            await _client.EnsureSystemRegisteredAsync(systemRequest, _systemSettings.SystemName);

            // Step 3: Register all service instances
            foreach (var serviceDef in _serviceDefinitions)
            {
                var request = serviceDef.Build(_systemSettings, _client);
                var result = await _client.RegisterServiceInstanceAsync(request);
                
                if (result != null)
                {
                    _registeredInstanceIds.Add(result.InstanceId);
                    
                    // Create orchestration entries or authorization grants based on orchestration type
                    if (_arrowheadSettings.OrchestrationType == "SimpleStore")
                    {
                        await CreateStoreEntriesForConsumers(result.InstanceId);
                    }
                    else if (_arrowheadSettings.OrchestrationType == "Dynamic")
                    {
                        await CreateAuthorizationGrants(serviceDef.ServiceDefinitionName);
                    }
                }
            }

            _logger.LogInformation("ArrowheadProviderService started successfully. Registered {Count} service(s).", 
                _registeredInstanceIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register services with Arrowhead. Is the Service Registry running?");
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("ArrowheadProviderService stopping...");

        // Revoke all registered service instances
        foreach (var instanceId in _registeredInstanceIds)
        {
            await _client.RevokeServiceInstanceAsync(instanceId);
        }

        // Revoke system
        await _client.RevokeSystemAsync(_systemSettings.SystemName);

        // Revoke device (if configured)
        if (_deviceSettings != null)
        {
            await _client.RevokeDeviceAsync(_deviceSettings.DeviceName);
        }

        _logger.LogInformation("ArrowheadProviderService stopped.");
    }

    private async Task CreateStoreEntriesForConsumers(string serviceInstanceId)
    {
        if (_arrowheadSettings.AuthorizedConsumers.Count == 0)
        {
            _logger.LogWarning("No authorized consumers configured for Simple Store orchestration.");
            return;
        }

        foreach (var consumerName in _arrowheadSettings.AuthorizedConsumers)
        {
            _logger.LogInformation("Creating orchestration store entry for consumer '{Consumer}'", consumerName);
            
            try
            {
                await _client.CreateOrchestrationStoreEntryAsync(
                    consumerSystemName: consumerName,
                    serviceInstanceId: serviceInstanceId,
                    priority: 1);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create store entry for consumer '{Consumer}'", consumerName);
            }
        }
    }

    private async Task CreateAuthorizationGrants(string serviceDefinitionName)
    {
        _logger.LogInformation("Creating authorization grant for service '{ServiceDef}'", serviceDefinitionName);

        try
        {
            if (_arrowheadSettings.AuthorizedConsumers.Count > 0)
            {
                await _client.GrantAuthorizationForConsumersAsync(
                    serviceDefinitionName: serviceDefinitionName,
                    consumerSystemNames: _arrowheadSettings.AuthorizedConsumers);
            }
            else
            {
                await _client.GrantAuthorizationForAllAsync(serviceDefinitionName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to create authorization grant for '{ServiceDef}'", serviceDefinitionName);
        }
    }
}
