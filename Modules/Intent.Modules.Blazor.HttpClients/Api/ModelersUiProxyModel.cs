#nullable enable
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modelers.UI.Api;
using Intent.Modules.Common.Types.Api;
using Intent.Modules.Contracts.Clients.Shared.Templates.ServiceContract;
using Intent.Modules.Integration.HttpClients.Shared.Templates;
using Intent.Modules.Metadata.Security.Models;
using Intent.Modules.Metadata.WebApi.Models;

namespace Intent.Modules.Blazor.HttpClients.Api;

/// <summary>
/// A Modelers.UI 2.0 Proxy, as both the client the HttpClient template implements and the interface the
/// ServiceContract template declares. Each Proxy Operation becomes one endpoint, named after the Proxy Operation.
/// See <see cref="ModelersUiProxyHelpers"/> for how an operation's endpoint is found.
/// </summary>
internal class ModelersUiProxyModel : IServiceProxyModel, IServiceContractModel
{
    private readonly ProxyModel _proxy;

    public ModelersUiProxyModel(ProxyModel proxy, IReadOnlyList<(ProxyOperationModel Operation, IHttpEndpointModel Endpoint)> operations, bool isExternal, string? baseUrl)
    {
        _proxy = proxy;
        IsExternal = isExternal;
        BaseUrl = baseUrl;
        Endpoints = operations.Select(x => x.Endpoint).ToArray();
        Operations = operations
            .Select(IServiceContractOperationModel (x) => new ContractOperation(x.Operation, x.Endpoint))
            .ToArray();
    }

    public string Id => _proxy.Id;
    public string Name => _proxy.Name;
    public FolderModel Folder => _proxy.Folder;
    public IElement InternalElement => _proxy.InternalElement;
    public IMetadataModel UnderlyingModel => _proxy;

    /// <summary>
    /// One method parameter per endpoint input, as for an explicit Service Proxy. The template's other scheme reads
    /// a Command or Query off the endpoint's element, which an external API's Proxy Operation is not.
    /// </summary>
    public bool CreateParameterPerInput => true;

    public IReadOnlyList<IHttpEndpointModel> Endpoints { get; }
    public IReadOnlyList<IServiceContractOperationModel> Operations { get; }

    /// <summary>
    /// The Proxy describes an API that isn't modelled in Intent (its operations carry HTTP Request), so its base
    /// address comes from its Base URL rather than from a backend application.
    /// </summary>
    public bool IsExternal { get; }

    public string? BaseUrl { get; }

    private class ContractOperation(ProxyOperationModel operation, IHttpEndpointModel endpoint) : IServiceContractOperationModel
    {
        public string Id => operation.Id;
        public string Name => operation.Name;
        public IElement InternalElement => operation.InternalElement;
        public ITypeReference TypeReference => endpoint.TypeReference;

        public IReadOnlyList<IServiceContractOperationParameterModel> Parameters { get; } = endpoint.Inputs
            .Select(IServiceContractOperationParameterModel (x) => new ContractParameter(x))
            .ToArray();
    }

    private class ContractParameter(IHttpEndpointInputModel input) : IServiceContractOperationParameterModel
    {
        public string Id => input.Id;
        public string Name => input.Name;
        public ITypeReference TypeReference => input.TypeReference;
    }
}

/// <summary>
/// A backend operation's endpoint, renamed after the Proxy Operation that calls it, so the generated client method
/// carries the Proxy Operation's name. Everything else, including the element, stays the backend's: that is what
/// the DTO contracts and the request are built from.
/// </summary>
internal class RenamedHttpEndpointModel(IHttpEndpointModel endpoint, string name) : IHttpEndpointModel
{
    public string Id => endpoint.Id;
    public string Name => name;
    public ITypeReference TypeReference => endpoint.TypeReference;
    public HttpVerb Verb => endpoint.Verb;
    public string Route => endpoint.Route;
    public string? BaseRoute => endpoint.BaseRoute;
    public string? SubRoute => endpoint.SubRoute;
    public HttpMediaType? MediaType => endpoint.MediaType;
    public bool SecuredByDefault => endpoint.SecuredByDefault;
    public IReadOnlyCollection<ISecurityModel> SecurityModels => endpoint.SecurityModels;
    public bool AllowAnonymous => endpoint.AllowAnonymous;
    public IElement InternalElement => endpoint.InternalElement;
    public IReadOnlyCollection<IHttpEndpointInputModel> Inputs => endpoint.Inputs;
}

/// <summary>
/// An endpoint described by a Proxy Operation's HTTP Request stereotype, for an API not modelled in Intent. It is
/// never secured: there is no Intent security model to read, and the WebAssembly authorization handler only applies
/// to the application's own APIs.
/// </summary>
internal class ProxyOperationHttpEndpointModel(
    ProxyOperationModel operation,
    HttpVerb verb,
    string route,
    IReadOnlyCollection<IHttpEndpointInputModel> inputs) : IHttpEndpointModel
{
    public string Id => operation.Id;
    public string Name => operation.Name;
    public ITypeReference TypeReference => operation.TypeReference;
    public HttpVerb Verb => verb;
    public string Route => route;
    public string? BaseRoute => null;
    public string? SubRoute => null;
    public HttpMediaType? MediaType => null;
    public bool SecuredByDefault => false;
    public IReadOnlyCollection<ISecurityModel> SecurityModels => [];
    public bool AllowAnonymous => true;
    public IElement InternalElement => operation.InternalElement;
    public IReadOnlyCollection<IHttpEndpointInputModel> Inputs => inputs;
}

internal class ProxyOperationHttpInputModel(ParameterModel parameter, HttpInputSource source) : IHttpEndpointInputModel
{
    public string Id => parameter.Id;
    public string Name => parameter.Name;
    public ITypeReference TypeReference => parameter.TypeReference;
    public HttpInputSource? Source => source;
    public string? HeaderName => null;
    public string? QueryStringName => null;
    public ICanBeReferencedType? MappedPayloadProperty => null;
    public string? Value => null;
}
