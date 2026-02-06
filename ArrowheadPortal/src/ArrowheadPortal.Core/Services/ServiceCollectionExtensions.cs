using Arrowhead.Client.Security;
using Arrowhead.Client.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArrowheadPortal.Core.Services;

/// <summary>
/// Extension methods for registering Core services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Core portal services to the service collection
    /// </summary>
    public static IServiceCollection AddPortalServices(this IServiceCollection services)
    {
        services.AddScoped<DashboardService>();
        
        // Add the management service with its own HttpClient
        services.AddHttpClient<ArrowheadManagementService>()
            .ConfigurePrimaryHttpMessageHandler(sp =>
            {
                var arrowheadSettings = sp.GetRequiredService<IOptions<ArrowheadSettings>>().Value;
                var certSettings = sp.GetRequiredService<IOptions<CertificateSettings>>().Value;
                var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
                var logger = loggerFactory.CreateLogger("ArrowheadPortal.ManagementService");
                
                // Only configure mTLS if SSL is enabled AND certificate file exists
                if (arrowheadSettings.SslEnabled && 
                    !string.IsNullOrEmpty(certSettings.KeyStorePath) &&
                    File.Exists(certSettings.KeyStorePath))
                {
                    logger.LogInformation("Configuring mTLS handler for management service");
                    return CertificateHelper.CreateMtlsHandler(certSettings, logger);
                }
                
                // For development without certificates, bypass SSL validation
                var handler = new HttpClientHandler();
                if (arrowheadSettings.SslEnabled)
                {
                    logger.LogWarning("SSL enabled but no certificate configured - bypassing server certificate validation (development only)");
                    handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
                }
                
                return handler;
            });
        
        return services;
    }
}
