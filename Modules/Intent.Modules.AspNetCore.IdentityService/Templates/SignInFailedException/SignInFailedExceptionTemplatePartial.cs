using System;
using System.Collections.Generic;
using Intent.Engine;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.AspNetCore.IdentityService.Templates.SignInFailedException
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class SignInFailedExceptionTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.AspNetCore.IdentityService.SignInFailedException";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public SignInFailedExceptionTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            // A failed sign-in whose message is the SignInResult ("Failed", "LockedOut" or "NotAllowed"). It derives from
            // UnauthorizedAccessException so any host maps it to a 401; with Intent.AspNetCore.Controllers, the
            // ApplicationSecurityConfigurationExtension adds a filter case that also returns the message as the problem's
            // detail, as ASP.NET Core Identity's MapIdentityApi does. Only this type's message reaches the client.
            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddUsing("System")
                .AddClass($"SignInFailedException", @class =>
                {
                    @class.WithBaseType("UnauthorizedAccessException");
                    @class.AddConstructor(ctor =>
                    {
                        ctor.AddParameter("string", "message");
                        ctor.CallsBase(b => b.AddArgument("message"));
                    });
                });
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