using Arrowhead.Client;
using Arrowhead.Client.Constants;
using Arrowhead.Client.Dto.Service;
using Arrowhead.Client.Settings;

namespace Arrowhead.Provider;

/// <summary>
/// Represents a service definition that will be registered with Arrowhead.
/// Use the fluent builder API to create service definitions.
/// </summary>
public class ServiceDefinition
{
    /// <summary>
    /// Gets the service definition name.
    /// </summary>
    public string ServiceDefinitionName { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the service version.
    /// </summary>
    public string Version { get; private set; } = "1.0.0";

    /// <summary>
    /// Gets the base path for the service endpoints.
    /// </summary>
    public string BasePath { get; private set; } = "/";

    /// <summary>
    /// Gets the operations defined for this service.
    /// </summary>
    public Dictionary<string, ServiceOperation> Operations { get; } = new();

    /// <summary>
    /// Gets the metadata for this service.
    /// </summary>
    public Dictionary<string, object> Metadata { get; } = new();

    private ServiceDefinition() { }

    /// <summary>
    /// Creates a new service definition builder.
    /// </summary>
    /// <param name="serviceDefinitionName">The service definition name (e.g., "createCar", "getTemperature").</param>
    /// <returns>A service definition builder.</returns>
    public static ServiceDefinitionBuilder Create(string serviceDefinitionName)
    {
        return new ServiceDefinitionBuilder(serviceDefinitionName);
    }

    /// <summary>
    /// Builds the ServiceInstanceCreateRequestDto from this definition.
    /// </summary>
    internal ServiceInstanceCreateRequestDto Build(SystemSettings systemSettings, ArrowheadClient client)
    {
        var operationsMap = new Dictionary<string, object>();
        foreach (var op in Operations)
        {
            operationsMap[op.Key] = new Dictionary<string, object>
            {
                ["method"] = op.Value.Method,
                ["path"] = op.Value.Path
            };
        }

        var interfaceDto = client.CreateHttpInterface(
            accessAddresses: systemSettings.Addresses,
            accessPort: systemSettings.PrimaryPort,
            basePath: BasePath,
            operations: operationsMap.Count > 0 ? operationsMap : null);

        return new ServiceInstanceCreateRequestDto
        {
            ServiceDefinitionName = ServiceDefinitionName,
            Version = Version,
            Metadata = Metadata.Count > 0 ? Metadata : null,
            Interfaces = new List<ServiceInstanceInterfaceRequestDto> { interfaceDto }
        };
    }

    /// <summary>
    /// Builder for creating service definitions with fluent API.
    /// </summary>
    public class ServiceDefinitionBuilder
    {
        private readonly ServiceDefinition _definition;

        internal ServiceDefinitionBuilder(string serviceDefinitionName)
        {
            _definition = new ServiceDefinition
            {
                ServiceDefinitionName = serviceDefinitionName
            };
        }

        /// <summary>
        /// Sets the version for this service.
        /// </summary>
        public ServiceDefinitionBuilder WithVersion(string version)
        {
            _definition.Version = version;
            return this;
        }

        /// <summary>
        /// Sets the base path for this service's endpoints.
        /// </summary>
        public ServiceDefinitionBuilder WithBasePath(string basePath)
        {
            _definition.BasePath = basePath;
            return this;
        }

        /// <summary>
        /// Adds an operation to this service.
        /// </summary>
        /// <param name="operationName">The operation name (e.g., "create-car", "get-by-id").</param>
        /// <param name="method">The HTTP method (e.g., "GET", "POST").</param>
        /// <param name="path">The path relative to base path (e.g., "/", "/{id}").</param>
        public ServiceDefinitionBuilder WithOperation(string operationName, string method, string path)
        {
            _definition.Operations[operationName] = new ServiceOperation(method, path);
            return this;
        }

        /// <summary>
        /// Adds metadata to this service.
        /// </summary>
        public ServiceDefinitionBuilder WithMetadata(string key, object value)
        {
            _definition.Metadata[key] = value;
            return this;
        }

        /// <summary>
        /// Builds the service definition.
        /// </summary>
        public ServiceDefinition Build()
        {
            return _definition;
        }
    }
}

/// <summary>
/// Represents a service operation (HTTP method + path).
/// </summary>
public record ServiceOperation(string Method, string Path);
