using ArrowheadPortal.Client.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArrowheadPortal.Client;

/// <summary>
/// Extension methods for registering Arrowhead clients
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Arrowhead 5.2 client services to the service collection
    /// </summary>
    public static IServiceCollection AddArrowheadClients(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ArrowheadClientOptions>(configuration.GetSection(ArrowheadClientOptions.SectionName));

        // Register HTTP clients with HttpClientFactory
        services.AddHttpClient<ServiceRegistryClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true // For development
            });

        services.AddHttpClient<ConsumerAuthorizationClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
            });

        services.AddHttpClient<DynamicOrchestrationClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
            });

        return services;
    }
}
