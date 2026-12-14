using System.Collections.Generic;
using System.Linq;

namespace Intent.Modules.Types.Net
{
    /// <summary>
    /// The templates, owned by other modules, that generate a type which can implement an interface, keyed by the
    /// element type they generate from. Each exposes a C# file builder, so <c>: IFoo</c> is added from outside
    /// without changing the owning module.
    /// </summary>
    public static class Implementers
    {
        public const string DomainEntity = "Intent.Entities.DomainEntity";
        public const string DataContract = "Intent.Entities.DataContract";
        public const string DtoModel = "Intent.Application.Dtos.DtoModel";
        // A Service's : IFoo goes on its implementation class, not its contract interface (user decision, 2026-12-14): on the
        // contract, every copied member would re-declare the interface's member and warn CS0108.
        public const string ServiceImplementation = "Intent.Application.ServiceImplementations.ServiceImplementation";
        public const string MediatRCommand = "Intent.Application.MediatR.CommandModels";
        public const string MediatRQuery = "Intent.Application.MediatR.QueryModels";
        public const string MediatorCommand = "Intent.Application.Mediator.CommandModels";
        public const string MediatorQuery = "Intent.Application.Mediator.QueryModels";
        public const string WolverineCommand = "Intent.Application.Wolverine.CommandModels";
        public const string WolverineQuery = "Intent.Application.Wolverine.QueryModels";
        public const string BlazorDtoContract = "Intent.Blazor.HttpClients.DtoContract";
        public const string ClientsDtoContract = "Intent.Application.Contracts.Clients.DtoContract";
        public const string IntegrationEventMessage = "Intent.Eventing.Contracts.IntegrationEventMessage";
        public const string IntegrationEventDto = "Intent.Eventing.Contracts.IntegrationEventDto";
        public const string BlazorPageCodeBehind = "Intent.Blazor.Templates.Client.PageCodeBehindTemplate";
        public const string BlazorComponentCodeBehind = "Intent.Blazor.Templates.Client.RazorComponentCodeBehindTemplate";
        public const string BlazorDialogCodeBehind = "Intent.Blazor.Templates.Client.DialogCodeBehindTemplate";
        public const string BlazorModelDefinition = "Intent.Blazor.Templates.Client.ModelDefinitionTemplate";

        /// <summary>Implementer element type name to the templates that may generate it, in order of preference.</summary>
        public static readonly IReadOnlyDictionary<string, string[]> ByElementType = new Dictionary<string, string[]>
        {
            ["Class"] = new[] { DomainEntity },
            ["Data Contract"] = new[] { DataContract },
            ["Service"] = new[] { ServiceImplementation },
            ["DTO"] = new[] { DtoModel, BlazorDtoContract, ClientsDtoContract },
            ["Command"] = new[] { MediatRCommand, MediatorCommand, WolverineCommand, BlazorDtoContract, ClientsDtoContract },
            ["Query"] = new[] { MediatRQuery, MediatorQuery, WolverineQuery, BlazorDtoContract, ClientsDtoContract },
            ["Message"] = new[] { IntegrationEventMessage },
            ["Eventing DTO"] = new[] { IntegrationEventDto },
            ["Page"] = new[] { BlazorPageCodeBehind },
            ["Component"] = new[] { BlazorComponentCodeBehind },
            ["Dialog"] = new[] { BlazorDialogCodeBehind },
            ["Contract"] = new[] { BlazorModelDefinition },
        };

        /// <summary>Templates whose output project is an interface's home, per home designer, in order of preference.</summary>
        public static readonly IReadOnlyDictionary<HomeDesigner, string[]> HomeTemplates = new Dictionary<HomeDesigner, string[]>
        {
            [HomeDesigner.Domain] = new[] { DomainEntity, DataContract },
            [HomeDesigner.Services] = new[] { DtoModel, MediatRCommand, MediatorCommand, WolverineCommand, ServiceImplementation, BlazorDtoContract, ClientsDtoContract },
            [HomeDesigner.Eventing] = new[] { IntegrationEventMessage, IntegrationEventDto },
            [HomeDesigner.UserInterface] = new[] { BlazorPageCodeBehind, BlazorComponentCodeBehind, BlazorModelDefinition },
        };

        /// <summary>
        /// Templates that generate, in this application, a contract modelled in another application: the DTOs, Commands
        /// and Queries of a service it calls, and the messages it subscribes to.
        /// </summary>
        public static readonly IReadOnlyCollection<string> ForeignContractTemplates = new HashSet<string>
        {
            BlazorDtoContract, ClientsDtoContract, IntegrationEventMessage, IntegrationEventDto
        };

        public static IEnumerable<string> All => ByElementType.Values.SelectMany(x => x).Distinct();
    }
}
