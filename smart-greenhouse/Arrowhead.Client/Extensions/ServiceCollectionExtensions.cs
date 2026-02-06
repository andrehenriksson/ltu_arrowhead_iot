using Arrowhead.Client.Security;
using Arrowhead.Client.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Arrowhead.Client.Extensions;

/// <summary>
/// Extension methods for registering Arrowhead.Client services with dependency injection.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the ArrowheadClient and related services to the service collection.
    /// Reads configuration from the default sections: "Arrowhead", "System", "Device", "Certificate".
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration root.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddArrowheadClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind configuration sections
        services.Configure<ArrowheadSettings>(configuration.GetSection("Arrowhead"));
        services.Configure<SystemSettings>(configuration.GetSection("System"));
        services.Configure<DeviceSettings>(configuration.GetSection("Device"));
        services.Configure<CertificateSettings>(configuration.GetSection("Certificate"));

        // Configure HttpClient - handler will be configured based on SSL settings at resolution time
        services.AddHttpClient<ArrowheadClient>()
            .ConfigurePrimaryHttpMessageHandler(sp =>
            {
                var arrowheadSettings = sp.GetRequiredService<IOptions<ArrowheadSettings>>().Value;
                var certSettings = sp.GetRequiredService<IOptions<CertificateSettings>>().Value;
                var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
                var logger = loggerFactory.CreateLogger("Arrowhead.Client.CertificateHelper");
                
                // Only configure mTLS if SSL is enabled AND certificate file exists
                if (arrowheadSettings.SslEnabled && 
                    !string.IsNullOrEmpty(certSettings.KeyStorePath) &&
                    File.Exists(certSettings.KeyStorePath))
                {
                    logger.LogInformation("Configuring mTLS handler with keystore: {KeyStorePath}", certSettings.KeyStorePath);
                    return CertificateHelper.CreateMtlsHandler(certSettings, logger);
                }
                
                logger.LogInformation("Using plain HttpClientHandler (SSL disabled or no certificate)");
                return new HttpClientHandler();
            });

        return services;
    }

    /// <summary>
    /// Adds the ArrowheadClient with custom configuration action.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configureArrowhead">Action to configure ArrowheadSettings.</param>
    /// <param name="configureSystem">Action to configure SystemSettings.</param>
    /// <param name="configureDevice">Optional action to configure DeviceSettings.</param>
    /// <param name="configureCertificate">Optional action to configure CertificateSettings.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddArrowheadClient(
        this IServiceCollection services,
        Action<ArrowheadSettings> configureArrowhead,
        Action<SystemSettings> configureSystem,
        Action<DeviceSettings>? configureDevice = null,
        Action<CertificateSettings>? configureCertificate = null)
    {
        services.Configure<ArrowheadSettings>(opt => configureArrowhead(opt));
        services.Configure<SystemSettings>(opt => configureSystem(opt));

        if (configureDevice != null)
        {
            services.Configure<DeviceSettings>(opt => configureDevice(opt));
        }

        if (configureCertificate != null)
        {
            services.Configure<CertificateSettings>(opt => configureCertificate(opt));
        }

        // Configure HttpClient - handler will be configured based on SSL settings at resolution time
        services.AddHttpClient<ArrowheadClient>()
            .ConfigurePrimaryHttpMessageHandler(sp =>
            {
                var settings = sp.GetRequiredService<IOptions<ArrowheadSettings>>().Value;
                var certSettings = sp.GetRequiredService<IOptions<CertificateSettings>>().Value;
                var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
                var logger = loggerFactory.CreateLogger("Arrowhead.Client.CertificateHelper");
                
                // Only configure mTLS if SSL is enabled AND certificate file exists
                if (settings.SslEnabled && 
                    !string.IsNullOrEmpty(certSettings.KeyStorePath) &&
                    File.Exists(certSettings.KeyStorePath))
                {
                    logger.LogInformation("Configuring mTLS handler with keystore: {KeyStorePath}", certSettings.KeyStorePath);
                    return CertificateHelper.CreateMtlsHandler(certSettings, logger);
                }
                
                logger.LogInformation("Using plain HttpClientHandler (SSL disabled or no certificate)");
                return new HttpClientHandler();
            });

        return services;
    }
}
