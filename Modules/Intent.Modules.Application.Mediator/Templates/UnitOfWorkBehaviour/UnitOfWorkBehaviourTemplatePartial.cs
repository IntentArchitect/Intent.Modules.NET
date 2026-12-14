using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.Modules.Common.UnitOfWork.Shared;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Application.Mediator.Templates.UnitOfWorkBehaviour
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class UnitOfWorkBehaviourTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.Application.Mediator.UnitOfWorkBehaviour";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public UnitOfWorkBehaviourTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            AddNugetDependency(NugetPackages.MediatorAbstractions(outputTarget));

            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddClass($"UnitOfWorkBehaviour", @class =>
                {
                    @class.WithComments(new[]
                    {
                        "/// <summary>",
                        "/// Ensures that all operations processed as part of handling a <see cref=\"IBaseCommand\"/> either",
                        "/// pass or fail as one unit. This behaviour makes it unnecessary for developers to call",
                        "/// SaveChangesAsync() inside their business logic (e.g. command handlers), and doing so should",
                        "/// be avoided unless absolutely necessary.",
                        "/// </summary>",
                    });
                    @class.AddGenericParameter("TRequest", out var tRequest);
                    @class.AddGenericParameter("TResponse", out var tResponse);
                    @class.ImplementsInterface(UseType($"Mediator.IPipelineBehavior<{tRequest}, {tResponse}>"));
                    @class.AddGenericTypeConstraint(tRequest, c => c.AddType(UseType("Mediator.IBaseCommand")));

                    @class.AddConstructor();

                    @class.AddMethod($"{UseType("System.Threading.Tasks.ValueTask")}<{tResponse}>", "Handle", method =>
                    {
                        method.Async(asValueTask: true);
                        // "message", not "request": the name Mediator's IPipelineBehavior declares (Sonar S927).
                        // Intent.EntityFrameworkCore reads this parameter's name to build its next(...) call.
                        method.AddParameter(tRequest, "message");
                        method.AddParameter(UseType($"Mediator.MessageHandlerDelegate<{tRequest}, {tResponse}>"), "next");
                        method.AddParameter(UseType("System.Threading.CancellationToken"), "cancellationToken");

                        method.ApplyUnitOfWorkImplementations(
                            template: this,
                            constructor: @class.Constructors.First(),
                            invocationStatement: "await next(message, cancellationToken);",
                            returnType: tResponse,
                            resultVariableName: "response",
                            fieldSuffix: "dataSource");
                    });
                });
        }

        public override bool CanRunTemplate()
        {
            return base.CanRunTemplate() && this.SystemUsesPersistenceUnitOfWork();
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Fully)]
        protected override CSharpFileConfig DefineFileConfig()
        {
            return CSharpFile.GetConfig();
        }

        [IntentManaged(Mode.Fully)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }
    }
}
