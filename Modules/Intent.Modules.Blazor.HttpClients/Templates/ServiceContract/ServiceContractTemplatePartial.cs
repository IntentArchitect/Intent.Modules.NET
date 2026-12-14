using System;
using System.Collections.Generic;
using Intent.Engine;
using Intent.Modules.Blazor.HttpClients.Templates.DtoContract;
using Intent.Modules.Blazor.HttpClients.Templates.EnumContract;
using Intent.Modules.Blazor.HttpClients.Templates.PagedResult;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.Modules.Contracts.Clients.Shared.Templates.ServiceContract;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Blazor.HttpClients.Templates.ServiceContract
{
    [IntentManaged(Mode.Ignore)]
    public class ServiceContractTemplate : ServiceContractTemplateBase
    {
        [IntentManaged(Mode.Fully)]
        public const string TemplateId = "Intent.Blazor.HttpClients.ServiceContract";

        public ServiceContractTemplate(IOutputTarget outputTarget, IServiceContractModel model)
            : base(
                templateId: TemplateId,
                outputTarget: outputTarget,
                model: model,
                dtoContractTemplateId: DtoContractTemplate.TemplateId,
                enumContractTemplateId: EnumContractTemplate.TemplateId,
                pagedResultTemplateId: PagedResultTemplate.TemplateId)
        {
            // A Modelers.UI 2.0 Proxy over an external API uses Contracts, which Intent.Blazor generates.
            AddTypeSource(ModelersUiProxyHelpers.BlazorContractRole);
        }
    }
}