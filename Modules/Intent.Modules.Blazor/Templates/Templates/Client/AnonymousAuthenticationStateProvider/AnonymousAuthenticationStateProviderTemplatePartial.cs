using System;
using System.Collections.Generic;
using Intent.Engine;
using Intent.Modules.Blazor.Templates.Templates.Client.Program;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;
using Intent.Utils;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Blazor.Templates.Templates.Client.AnonymousAuthenticationStateProvider
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class AnonymousAuthenticationStateProviderTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.Blazor.Templates.Client.AnonymousAuthenticationStateProviderTemplate";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public AnonymousAuthenticationStateProviderTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddUsing("System.Security.Claims")
                .AddUsing("Microsoft.AspNetCore.Components.Authorization")
                .AddClass("AnonymousAuthenticationStateProvider", @class =>
                {
                    var task = UseType("System.Threading.Tasks.Task");
                    @class.WithBaseType("AuthenticationStateProvider");
                    @class.AddField($"{task}<AuthenticationState>", "AnonymousState", field =>
                    {
                        field.PrivateReadOnly().Static();
                        field.WithAssignment($"{task}.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())))");
                    });
                    @class.AddMethod($"{task}<AuthenticationState>", "GetAuthenticationStateAsync", method =>
                    {
                        method.Override();
                        method.WithExpressionBody("AnonymousState");
                    });
                });
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Ignore)]
        public override bool CanRunTemplate()
        {
            return base.CanRunTemplate() && TemplateHelper.NeedsAnonymousAuthenticationStateProvider(ExecutionContext);
        }

        [IntentManaged(Mode.Ignore)]
        public override void BeforeTemplateExecution()
        {
            if (!CanRunTemplate())
            {
                return;
            }

            var program = ExecutionContext.FindTemplateInstance<IBlazorProgramTemplate>(ProgramTemplate.TemplateId);
            if (program == null)
            {
                Logging.Log.Warning("Unable to register AnonymousAuthenticationStateProvider. Program class could not be found.");
                return;
            }

            program.CSharpFile.AfterBuild(_ =>
            {
                program.ProgramFile.ConfigureMainStatementsBlock(main =>
                {
                    main.FindStatement(x => x.HasMetadata("run-builder"))
                        ?.InsertAbove(new CSharpInvocationStatement(
                            $"builder.Services.AddScoped<{program.UseType("Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider")}, {program.UseType(GetFullyQualifiedTypeName(Id))}>").SeparatedFromNext());
                });
            });
        }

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
