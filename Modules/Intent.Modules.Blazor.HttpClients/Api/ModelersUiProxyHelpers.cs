#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Intent.Engine;
using Intent.Exceptions;
using Intent.Metadata.Models;
using Intent.Modelers.UI.Api;
using Intent.Modules.Common.Types.Api;
using Intent.Modules.Contracts.Clients.Http.Shared;
using Intent.Modules.Contracts.Clients.Shared.Templates.ServiceContract;
using Intent.Modules.Integration.HttpClients.Shared.Templates;
using Intent.Modules.Metadata.WebApi.Models;
using Intent.Modules.Modelers.UI.Api;

namespace Intent.Modules.Blazor.HttpClients.Api;

/// <summary>
/// Reads the Modelers.UI 2.0 Proxies in the User Interface designer. A Proxy Operation is either a call to an Intent
/// backend operation (a Call Service Operation to an operation with HTTP Settings), which uses that operation's
/// endpoint, or a request to an API Intent doesn't model (HTTP Request), which is built here. A Proxy Operation with
/// neither has nothing to send and is left out. A Proxy may not mix the two, because its client has one base address.
/// </summary>
internal static class ModelersUiProxyHelpers
{
    /// <summary>
    /// Intent.Blazor generates every Contract that isn't nested in a screen, under this role. Referenced by role, not
    /// by type: this module must not depend on Intent.Blazor (see CONTEXT.md).
    /// </summary>
    public const string BlazorContractRole = "Blazor.Client.Model.Definition";

    private const string BlazorModuleId = "Intent.Blazor";

    /// <summary>
    /// Every client this module generates: explicit Service Proxies and implicit proxies (from the shared helpers),
    /// then Modelers.UI 2.0 Proxies.
    /// </summary>
    public static IList<IServiceProxyModel> GetAllServiceProxyModels(this IMetadataManager metadataManager, string applicationId, ISoftwareFactoryExecutionContext context)
    {
        return metadataManager.GetServiceProxyModels(applicationId, context, metadataManager.UserInterface)
            .Concat(metadataManager.GetModelersUiProxyModels(applicationId, context))
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToArray();
    }

    /// <summary>
    /// Every interface this module generates, from the same three sources as <see cref="GetAllServiceProxyModels"/>.
    /// </summary>
    public static IList<IServiceContractModel> GetAllServiceContractModels(this IMetadataManager metadataManager, string applicationId, ISoftwareFactoryExecutionContext context)
    {
        return metadataManager.GetServiceContractModels(applicationId, metadataManager.UserInterface)
            .Concat(metadataManager.GetModelersUiProxyModels(applicationId, context))
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToArray();
    }

    public static IReadOnlyList<ModelersUiProxyModel> GetModelersUiProxyModels(this IMetadataManager metadataManager, string applicationId, ISoftwareFactoryExecutionContext context)
    {
        return metadataManager.UserInterface(applicationId).GetProxyModels()
            .Select(x => Create(x, context))
            .Where(x => x.Endpoints.Count > 0)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToArray();
    }

    private static ModelersUiProxyModel Create(ProxyModel proxy, ISoftwareFactoryExecutionContext context)
    {
        var operations = new List<(ProxyOperationModel, IHttpEndpointModel)>();
        var hasExternal = false;
        var hasBackend = false;

        foreach (var operation in proxy.Operations)
        {
            if (operation.TryGetHTTPRequest(out var httpRequest))
            {
                hasExternal = true;
                operations.Add((operation, GetExternalEndpoint(operation, httpRequest, context)));
                continue;
            }

            var backendOperation = operation.CallServiceOperationActionTargets()
                .Select(x => x.Element as IElement)
                .FirstOrDefault(x => x != null && x.TryGetHttpSettings(out _));
            if (backendOperation != null && context.TryGetHttpEndpoint(backendOperation, null, out var endpoint))
            {
                hasBackend = true;
                operations.Add((operation, new RenamedHttpEndpointModel(endpoint, operation.Name)));
            }
        }

        if (hasExternal && hasBackend)
        {
            throw new ElementException(proxy.InternalElement,
                $"Proxy '{proxy.Name}' has Proxy Operations that call Intent backend operations and others that carry HTTP Request. " +
                "A Proxy's client has one base address, so split it into one Proxy for the backend and one for the external API.");
        }

        return new ModelersUiProxyModel(proxy, operations, hasExternal, hasExternal ? proxy.GetBaseURL()?.Url() : null);
    }

    private static IHttpEndpointModel GetExternalEndpoint(ProxyOperationModel operation, ProxyOperationModelStereotypeExtensions.HTTPRequest httpRequest, ISoftwareFactoryExecutionContext context)
    {
        var verb = httpRequest.Verb().AsEnum() switch
        {
            ProxyOperationModelStereotypeExtensions.HTTPRequest.VerbOptionsEnum.GET => HttpVerb.Get,
            ProxyOperationModelStereotypeExtensions.HTTPRequest.VerbOptionsEnum.POST => HttpVerb.Post,
            ProxyOperationModelStereotypeExtensions.HTTPRequest.VerbOptionsEnum.PUT => HttpVerb.Put,
            ProxyOperationModelStereotypeExtensions.HTTPRequest.VerbOptionsEnum.PATCH => HttpVerb.Patch,
            ProxyOperationModelStereotypeExtensions.HTTPRequest.VerbOptionsEnum.DELETE => HttpVerb.Delete,
            var other => throw new InvalidOperationException($"Unsupported HTTP Request verb: {other}")
        };

        // Relative to the client's base address, and with route constraints dropped ({id:guid} becomes {id}), since
        // the request is built by substituting values into the route's placeholders.
        var route = Regex.Replace((httpRequest.Route() ?? string.Empty).Trim().TrimStart('/'), @"\{([^}:?]+)[^}]*\}", "{$1}");
        var routeParameterNames = Regex.Matches(route, @"\{([^}]+)\}")
            .Select(x => x.Groups[1].Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // A parameter named in the route goes in the route. Otherwise a scalar goes in the query string, and a
        // Contract or DTO is the body, which only POST, PUT and PATCH have and of which there is one.
        var inputs = new List<IHttpEndpointInputModel>();
        ParameterModel? bodyParameter = null;
        foreach (var parameter in operation.Parameters)
        {
            if (routeParameterNames.Contains(parameter.Name))
            {
                inputs.Add(new ProxyOperationHttpInputModel(parameter, HttpInputSource.FromRoute));
                continue;
            }

            if (!IsComplexType(parameter.TypeReference))
            {
                inputs.Add(new ProxyOperationHttpInputModel(parameter, HttpInputSource.FromQuery));
                continue;
            }

            if (verb is not (HttpVerb.Post or HttpVerb.Put or HttpVerb.Patch))
            {
                throw new ElementException(parameter.InternalElement,
                    $"Parameter '{parameter.Name}' of Proxy Operation '{operation.Name}' is a {parameter.TypeReference.Element.SpecializationType}, " +
                    $"which a {verb.ToString().ToUpperInvariant()} request can't send: it has no body, and its other parameters go in the route or query string. " +
                    "Use scalar parameters, or change the HTTP Request's Verb to POST, PUT or PATCH.");
            }

            if (bodyParameter != null)
            {
                throw new ElementException(operation.InternalElement,
                    $"Proxy Operation '{operation.Name}' has more than one {parameter.TypeReference.Element.SpecializationType} parameter " +
                    $"('{bodyParameter.Name}' and '{parameter.Name}'), but a request has one body. Combine them into one Contract.");
            }

            bodyParameter = parameter;
            inputs.Add(new ProxyOperationHttpInputModel(parameter, HttpInputSource.FromBody));
        }

        EnsureContractsAreGenerated(operation, context);

        return new ProxyOperationHttpEndpointModel(operation, verb, route, inputs);
    }

    private static bool IsComplexType(ITypeReference? typeReference)
    {
        return typeReference?.Element != null &&
               typeReference.Element.SpecializationTypeId is not (TypeDefinitionModel.SpecializationTypeId or EnumModel.SpecializationTypeId);
    }

    /// <summary>
    /// The client resolves Contract types from Intent.Blazor's Contract template, which only exists with Intent.Blazor
    /// installed and skips a Contract nested in a Page, Dialog or Component (that one is emitted inside the screen's
    /// code-behind). Either way the type can't resolve, so say which Contract and why, rather than letting type
    /// resolution fail later with no element to point at.
    /// </summary>
    private static void EnsureContractsAreGenerated(ProxyOperationModel operation, ISoftwareFactoryExecutionContext context)
    {
        var contracts = operation.Parameters
            .Select(x => x.TypeReference)
            .Append(operation.TypeReference)
            .Select(x => x?.Element as IElement)
            .Where(x => x?.SpecializationTypeId == ContractModel.SpecializationTypeId)
            .Cast<IElement>()
            .DistinctBy(x => x.Id);

        foreach (var contract in contracts)
        {
            if (!context.InstalledModules.Any(x => x.ModuleId == BlazorModuleId))
            {
                throw new ElementException(contract,
                    $"Contract '{contract.Name}' is used by Proxy Operation '{operation.Name}', but nothing generates it: Contracts are generated by Intent.Blazor, " +
                    "which isn't installed. Install Intent.Blazor.");
            }

            if (contract.ParentElement != null && contract.ParentElement.SpecializationTypeId != FolderModel.SpecializationTypeId)
            {
                throw new ElementException(contract,
                    $"Contract '{contract.Name}' is used by Proxy Operation '{operation.Name}' but is declared inside {contract.ParentElement.SpecializationType} " +
                    $"'{contract.ParentElement.Name}', so it is generated inside that screen's code-behind where the client can't use it. Move it to a folder or the package.");
            }
        }
    }
}
