using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Channels;
using Intent.AI;
using Intent.Engine;
using Intent.Modelers.Services.CQRS.Api;
using Intent.Modules.Application.Cqrs.Shared;
using Intent.Modules.Application.DependencyInjection.MediatR;
using Intent.Modules.Application.MediatR.Settings;
using Intent.Modules.Application.MediatR.Templates.QueryHandlerSkill;
using Intent.Modules.Application.MediatR.Templates.QueryModels;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.TypeResolvers;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;
using static Intent.Modules.Constants.TemplateRoles.Blazor.Client;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Application.MediatR.Templates.QueryHandler
{
    [IntentManaged(Mode.Merge, Signature = Mode.Merge)]
    public partial class QueryHandlerTemplate : CSharpTemplateBase<QueryModel, QueryHandlerDecorator>, ICSharpFileBuilderTemplate
    {
        [IntentManaged(Mode.Fully)]
        public const string TemplateId = "Intent.Application.MediatR.QueryHandler";

        [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
        public QueryHandlerTemplate(IOutputTarget outputTarget, QueryModel model) : base(TemplateId, outputTarget, model)
        {
            SetDefaultCollectionFormatter(CSharpCollectionFormatter.CreateList());
            CSharpFile = new CSharpFile($"{this.GetQueryNamespace()}", $"{this.GetQueryFolderPath()}");
            Configure(this, model);
        }

        public override bool CanRunTemplate()
        {
            return base.CanRunTemplate() && !ExecutionContext.Settings.GetCQRSSettings().ConsolidateCommandQueryAssociatedFilesIntoSingleFile();
        }

        public static void Configure(ICSharpFileBuilderTemplate template, QueryModel model)
        {
            template.AddNugetDependency(NugetPackages.MediatR(template.OutputTarget));
            template.AddTypeSource(TemplateRoles.Application.Query);
            template.AddTypeSource(TemplateRoles.Domain.Enum);
            template.AddTypeSource(TemplateRoles.Domain.DataContract);
            template.AddTypeSource(TemplateRoles.Application.Contracts.Dto);
            template.AddTypeSource(TemplateRoles.Application.Contracts.Enum);
            template.AddTypeSource(TemplateRoles.Application.Contracts.Clients.Dto);
            template.AddTypeSource(TemplateRoles.Application.Contracts.Clients.Enum);
            var closedUse = CqrsGenericRequestHelpers.GetClosedUse(model.InternalElement);
            if (closedUse != null)
            {
                // The closed use's type arguments are Queries or Commands
                template.AddTypeSource(QueryModelsTemplate.TemplateId);
                template.AddTypeSource(CommandModels.CommandModelsTemplate.TemplateId);
            }

            template.CSharpFile
                .AddUsing("System")
                .AddUsing("System.Threading")
                .AddUsing("System.Threading.Tasks")
                .AddUsing("MediatR")
                .AddClass($"{model.Name}Handler", @class =>
                {
                    @class.AddMetadata("handler", true);
                    @class.AddMetadata("model", model);
                    var responseType = CqrsGenericRequestHelpers.GetResponseTypeName(template, model.InternalElement);
                    CqrsGenericRequestHelpers.AddGenericParameters(template, @class, model.InternalElement, CqrsGenericConstraintRules.MediatR);
                    CqrsGenericRequestHelpers.MakeAbstractWhenGeneric(@class, model.InternalElement);
                    if (closedUse != null)
                    {
                        // A closed use's handler is the open handler closed with its type arguments. The developer wires the
                        // constructor's base(...) call and any abstract hooks the open handler declares.
                        @class.WithBaseType(CqrsGenericRequestHelpers.GetClosedBaseHandlerName(template, closedUse, TemplateId));
                    }

                    // A generic Query's handler implements no MediatR interface: it is a base for its closed uses' handlers,
                    // each of which handles its own closed use only (see CqrsGenericRequestHelpers.IsGeneric).
                    if (!CqrsGenericRequestHelpers.IsGeneric(model.InternalElement))
                    {
                        @class.ImplementsInterface(GetRequestHandlerInterface(template, model));
                    }

                    @class.AddAttribute("IntentManaged(Mode.Merge, Signature = Mode.Fully)");
                    @class.AddConstructor(ctor =>
                    {
                        ctor.AddAttribute(CSharpIntentManagedAttribute.Merge());
                        CqrsGenericRequestHelpers.MakeProtectedWhenGeneric(ctor, model.InternalElement);
                    });
                    @class.AddMethod($"Task<{responseType}>", "Handle", method =>
                    {
                        if (closedUse != null)
                        {
                            // Starts by delegating to the open handler. The body is the developer's, like every other
                            // handler's: it is where the closed use's own fields can be used before or after base.Handle.
                            method.TryAddXmlDocComments(model.InternalElement);
                            method.Async();
                            method.AddAttribute(CSharpIntentManagedAttribute.Fully().WithBodyIgnored());
                            method.AddParameter(GetQueryModelName(template, model), "request");
                            method.AddParameter("CancellationToken", "cancellationToken");
                            method.AddStatement("return await base.Handle(request, cancellationToken);");
                            return;
                        }

                        method.RegisterAsProcessingHandlerForModel(model);
                        method.TryAddXmlDocComments(model.InternalElement);
                        method.Async();
                        CqrsGenericRequestHelpers.MakeProtectedWhenGeneric(method, model.InternalElement);
                        method.AddAttribute(template.ExecutionContext.GetHandleMethodIntentManagedAttribute());
                        method.AddParameter(GetQueryModelName(template, model), "request");
                        method.AddParameter("CancellationToken", "cancellationToken");

                        method.AddStatement("// IntentInitialGen");
                        method.AddStatement($"// TODO: Implement {method.Name} ({@class.Name}) functionality");
                        method.AddStatement("""throw new NotImplementedException("Your implementation here...");""");
                    });
                });
        }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        protected override CSharpFileConfig DefineFileConfig()
        {
            return new CSharpFileConfig(
                className: $"{Model.Name}Handler",
                // Consolidation-aware, like the CSharpFile: with Queries consolidated this template writes nothing,
                // but its type name still resolves (a closed use's base handler), and must name the query's namespace.
                @namespace: $"{this.GetQueryNamespace()}",
                relativeLocation: $"{this.GetQueryFolderPath()}")
                    .WithAISummary("MediatR Handler implementation for the " + Model.Name + " query.")
                    .WithAIContext($"""
                                   Use the `{QueryHandlerSkillTemplate.SkillName}` skill when modifying this handler.
                                   """);
        }

        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }

        private static string GetRequestHandlerInterface(ICSharpTemplate template, QueryModel model)
        {
            var responseType = CqrsGenericRequestHelpers.GetResponseTypeName(template, model.InternalElement);
            return responseType != null
                ? $"IRequestHandler<{GetQueryModelName(template, model)}, {responseType}>"
                : $"IRequestHandler<{GetQueryModelName(template, model)}>";
        }

        private static string GetQueryModelName(ICSharpTemplate template, QueryModel model)
        {
            return template.GetTypeName(QueryModelsTemplate.TemplateId, model) + CqrsGenericRequestHelpers.GetGenericTypeParameterList(model.InternalElement);
        }
    }

}