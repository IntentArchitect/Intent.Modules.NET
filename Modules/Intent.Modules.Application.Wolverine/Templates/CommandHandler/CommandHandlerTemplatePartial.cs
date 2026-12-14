using System;
using System.Collections.Generic;
using Intent.Engine;
using Intent.Modelers.Services.CQRS.Api;
using Intent.Modules.Application.Cqrs.Shared;
using Intent.Modules.Application.Wolverine.Templates.CommandHandlerSkill;
using Intent.Modules.Application.Wolverine.Templates.CommandModels;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.TypeResolvers;
using Intent.Modules.Common.Templates;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Application.Wolverine.Templates.CommandHandler
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class CommandHandlerTemplate : CSharpTemplateBase<CommandModel>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.Application.Wolverine.CommandHandler";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public CommandHandlerTemplate(IOutputTarget outputTarget, CommandModel model) : base(TemplateId, outputTarget, model)
        {
            AddNugetDependency(NugetPackages.WolverineFx(outputTarget));
            SetDefaultCollectionFormatter(CSharpCollectionFormatter.CreateList());
            AddTypeSource(CommandModelsTemplate.TemplateId);
            AddTypeSource("Domain.Enum");
            AddTypeSource("Domain.DataContract");
            AddTypeSource("Application.Contract.Dto");
            AddTypeSource("Application.Contract.Enum");
            AddTypeSource("Application.Contracts.Client.Dto");
            AddTypeSource("Application.Contracts.Client.Enum");
            var closedUse = CqrsGenericRequestHelpers.GetClosedUse(model.InternalElement);
            if (closedUse != null)
            {
                // The closed use's type arguments are Commands or Queries
                AddTypeSource(QueryModels.QueryModelsTemplate.TemplateId);
            }

            CSharpFile = new CSharpFile(this.GetNamespace(additionalFolders: Model.GetConceptName()), this.GetFolderPath(additionalFolders: Model.GetConceptName()))
                .AddUsing("System")
                .AddUsing("System.Threading")
                .AddUsing("System.Threading.Tasks")
                .AddClass($"{Model.Name}Handler", @class =>
                {
                    @class.AddAttribute(CSharpIntentManagedAttribute.Merge().WithSignatureFully());
                    // A generic Command's handler is abstract: Wolverine never discovers an open handler, so each closed
                    // use subclasses it (see CONTEXT.md).
                    CqrsGenericRequestHelpers.AddGenericParameters(this, @class, Model.InternalElement, CqrsGenericConstraintRules.Wolverine);
                    CqrsGenericRequestHelpers.MakeAbstractWhenGeneric(@class, Model.InternalElement);
                    if (closedUse != null)
                    {
                        // The developer wires the constructor's base(...) call and any abstract hooks the open handler declares
                        @class.WithBaseType(CqrsGenericRequestHelpers.GetClosedBaseHandlerName(this, closedUse, TemplateId));
                    }

                    @class.AddConstructor(ctor =>
                    {
                        ctor.AddAttribute(CSharpIntentManagedAttribute.Merge());
                        CqrsGenericRequestHelpers.MakeProtectedWhenGeneric(ctor, Model.InternalElement);
                    });
                    @class.AddMethod(GetReturnType(), "Handle", method =>
                    {
                        if (closedUse != null)
                        {
                            // Wolverine routes the closed use only through a Handle of its own. It starts by delegating
                            // to the open handler's, and the body is the developer's, like every other handler's: it is
                            // where the closed use's own fields can be used before or after base.Handle.
                            method.Async();
                            method.AddAttribute(CSharpIntentManagedAttribute.Fully().WithBodyIgnored());
                            method.AddParameter(GetRequestTypeName(), "request");
                            method.AddParameter(UseType("System.Threading.CancellationToken"), "cancellationToken");
                            method.AddStatement(CqrsGenericRequestHelpers.GetResponseTypeName(this, Model.InternalElement) != null
                                ? "return await base.Handle(request, cancellationToken);"
                                : "await base.Handle(request, cancellationToken);");
                            return;
                        }

                        method.Async();
                        // Protected when generic: Wolverine discovers public Handle methods, and every closed use's
                        // handler would inherit a public one as a handler for the open request with its type arguments.
                        CqrsGenericRequestHelpers.MakeProtectedWhenGeneric(method, Model.InternalElement);
                        method.AddAttribute(ExecutionContext.GetHandleMethodIntentManagedAttribute());
                        method.AddParameter(GetRequestTypeName(), "request");
                        method.AddParameter(UseType("System.Threading.CancellationToken"), "cancellationToken");
                        method.AddStatement("// IntentInitialGen");
                        method.AddStatement($"// TODO: Implement {method.Name} ({@class.Name}) functionality");
                        method.AddStatement("""throw new NotImplementedException("Your implementation here...");""");
                    });
                });
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Ignore)]
        protected override CSharpFileConfig DefineFileConfig()
        {
            return CSharpFile.GetConfig()
                .WithAISummary("Wolverine Handler implementation for the " + Model.Name + " command.")
                    .WithAIContext(
                            $"""
                            Use the `{CommandHandlerSkillTemplate.SkillName}` skill when modifying this handler.
                            """);
        }

        [IntentManaged(Mode.Fully)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }

        private string GetReturnType() => CqrsGenericRequestHelpers.GetResponseTypeName(this, Model.InternalElement) is { } responseType
            ? $"Task<{responseType}>"
            : "Task";

        private string GetRequestTypeName() => GetTypeName(CommandModelsTemplate.TemplateId, Model) +
                                               CqrsGenericRequestHelpers.GetGenericTypeParameterList(Model.InternalElement);
    }
}
