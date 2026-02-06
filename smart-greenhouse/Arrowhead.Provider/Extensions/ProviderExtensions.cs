using System.Security.Cryptography.X509Certificates;
using Arrowhead.Client;
using Arrowhead.Client.Extensions;
using Arrowhead.Client.Security;
using Arrowhead.Client.Settings;
using Microsoft.AspNetCore.Authentication.Certificate;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Arrowhead.Provider.Extensions;

/// <summary>
/// Extension methods for configuring Arrowhead providers in ASP.NET Core applications.
/// </summary>
public static class ProviderExtensions
{
    /// <summary>
    /// Configures the web host for Arrowhead provider functionality.
    /// Sets up mTLS if SSL is enabled, configures authentication, and registers the ArrowheadClient.
    /// </summary>
    public static WebApplicationBuilder ConfigureArrowheadProvider(this WebApplicationBuilder builder)
    {
        var configuration = builder.Configuration;
        
        // Add ArrowheadClient to services
        builder.Services.AddArrowheadClient(configuration);
        
        // Get settings
        var arrowheadSettings = configuration.GetSection("Arrowhead").Get<ArrowheadSettings>();
        var systemSettings = configuration.GetSection("System").Get<SystemSettings>();
        var certSettings = configuration.GetSection("Certificate").Get<CertificateSettings>();

        if (arrowheadSettings == null || systemSettings == null)
        {
            throw new InvalidOperationException("Arrowhead and System configuration sections are required.");
        }

        // Configure Kestrel with SSL if enabled
        if (arrowheadSettings.SslEnabled && certSettings != null && !string.IsNullOrEmpty(certSettings.KeyStorePath))
        {
            builder.WebHost.ConfigureKestrel(options =>
            {
                options.ListenAnyIP(systemSettings.PrimaryPort, listenOptions =>
                {
                    var serverCert = X509CertificateLoader.LoadPkcs12FromFile(
                        certSettings.KeyStorePath,
                        certSettings.KeyStorePassword);

                    listenOptions.UseHttps(httpsOptions =>
                    {
                        httpsOptions.ServerCertificate = serverCert;
                        httpsOptions.ClientCertificateMode = ClientCertificateMode.RequireCertificate;

                        // Load truststore for client certificate validation at Kestrel level
                        if (!string.IsNullOrEmpty(certSettings.TrustStorePath))
                        {
                            var trustStore = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                                certSettings.TrustStorePath, 
                                certSettings.TrustStorePassword);

                            httpsOptions.ClientCertificateValidation = (cert, chain, errors) =>
                            {
                                // Handle null or invalid certificate
                                if (cert == null)
                                    return false;

                                try
                                {
                                    // Get thumbprint safely - create a copy if needed
                                    var certThumbprint = cert.Thumbprint;

                                    // Check if client cert is directly in truststore
                                    foreach (var trustedCert in trustStore)
                                    {
                                        if (certThumbprint == trustedCert.Thumbprint)
                                            return true;
                                    }

                                    // Validate chain against truststore
                                    using var customChain = new X509Chain();
                                    customChain.ChainPolicy.ExtraStore.AddRange(trustStore);
                                    customChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                                    customChain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;

                                    if (customChain.Build(cert))
                                    {
                                        // Check if any cert in the chain is in our truststore
                                        foreach (var chainElement in customChain.ChainElements)
                                        {
                                            var elementThumbprint = chainElement.Certificate.Thumbprint;
                                            foreach (var trustedCert in trustStore)
                                            {
                                                if (elementThumbprint == trustedCert.Thumbprint)
                                                    return true;
                                            }
                                        }
                                    }
                                }
                                catch (System.Security.Cryptography.CryptographicException)
                                {
                                    // Certificate handle may be invalid - try to accept if no other errors
                                    return errors == System.Net.Security.SslPolicyErrors.None;
                                }

                                return false;
                            };
                        }
                    });
                });
            });

            // Add certificate authentication with custom chain validation
            // Load truststore again here to avoid disposed certificate issues
            builder.Services.AddAuthentication(CertificateAuthenticationDefaults.AuthenticationScheme)
                .AddCertificate(options =>
                {
                    options.AllowedCertificateTypes = CertificateTypes.All;
                    options.RevocationMode = X509RevocationMode.NoCheck;
                    options.ChainTrustValidationMode = X509ChainTrustMode.CustomRootTrust;
                    
                    // Load fresh certificates for the authentication handler
                    if (!string.IsNullOrEmpty(certSettings.TrustStorePath))
                    {
                        var authTrustStore = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                            certSettings.TrustStorePath,
                            certSettings.TrustStorePassword);
                        
                        foreach (var trustedCert in authTrustStore)
                        {
                            options.CustomTrustStore.Add(trustedCert);
                        }
                    }
                });
            builder.Services.AddAuthorization();
        }
        else
        {
            builder.WebHost.UseUrls($"http://{systemSettings.PrimaryAddress}:{systemSettings.PrimaryPort}");
        }

        return builder;
    }

    /// <summary>
    /// Registers service definitions and starts the ArrowheadProviderService.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configureServices">Action to configure service definitions.</param>
    public static IServiceCollection AddArrowheadProviderServices(
        this IServiceCollection services,
        Action<ServiceDefinitionCollection> configureServices)
    {
        var collection = new ServiceDefinitionCollection();
        configureServices(collection);

        foreach (var definition in collection.Definitions)
        {
            services.AddSingleton(definition);
        }

        services.AddHostedService<ArrowheadProviderService>();

        return services;
    }

    /// <summary>
    /// Configures the application to use Arrowhead authentication if SSL is enabled.
    /// </summary>
    public static WebApplication UseArrowheadAuthentication(this WebApplication app)
    {
        var arrowheadSettings = app.Configuration.GetSection("Arrowhead").Get<ArrowheadSettings>();
        
        if (arrowheadSettings?.SslEnabled == true)
        {
            app.UseAuthentication();
            app.UseAuthorization();
        }

        return app;
    }
}

/// <summary>
/// Collection for building service definitions.
/// </summary>
public class ServiceDefinitionCollection
{
    internal List<ServiceDefinition> Definitions { get; } = new();

    /// <summary>
    /// Adds a service definition to the collection.
    /// </summary>
    public ServiceDefinitionCollection AddService(ServiceDefinition definition)
    {
        Definitions.Add(definition);
        return this;
    }

    /// <summary>
    /// Creates and adds a new service definition.
    /// </summary>
    public ServiceDefinitionCollection AddService(
        string serviceDefinitionName,
        Action<ServiceDefinition.ServiceDefinitionBuilder> configure)
    {
        var builder = ServiceDefinition.Create(serviceDefinitionName);
        configure(builder);
        Definitions.Add(builder.Build());
        return this;
    }
}
