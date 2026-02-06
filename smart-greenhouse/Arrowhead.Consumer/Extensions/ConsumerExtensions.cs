using Arrowhead.Client.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arrowhead.Consumer.Extensions;

/// <summary>
/// Extension methods for registering Arrowhead consumer services.
/// </summary>
public static class ConsumerExtensions
{
    /// <summary>
    /// Adds the ArrowheadConsumerService and its dependencies to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration root.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddArrowheadConsumer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add the underlying ArrowheadClient
        services.AddArrowheadClient(configuration);
        
        // Add the consumer service
        services.AddSingleton<ArrowheadConsumerService>();

        return services;
    }
}
