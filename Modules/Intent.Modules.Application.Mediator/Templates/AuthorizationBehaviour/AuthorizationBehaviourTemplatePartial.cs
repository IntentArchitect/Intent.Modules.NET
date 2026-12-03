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

namespace Intent.Modules.Application.Mediator.Templates.AuthorizationBehaviour
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class AuthorizationBehaviourTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.Application.Mediator.AuthorizationBehaviour";

        private const string CurrentUserServiceInterfaceTemplateId = "Intent.Application.Identity.CurrentUserServiceInterface";
        private const string AuthorizeAttributeTemplateId = "Intent.Application.Identity.AuthorizeAttribute";
        private const string ForbiddenAccessExceptionTemplateId = "Intent.Application.Identity.ForbiddenAccessException";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public AuthorizationBehaviourTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            AddNugetDependency(NugetPackages.MediatorAbstractions(outputTarget));

            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddUsing("System.Linq")
                .AddUsing("System.Reflection")
                .AddClass($"AuthorizationBehaviour", @class =>
                {
                    @class.AddGenericParameter("TRequest", out var tRequest);
                    @class.AddGenericParameter("TResponse", out var tResponse);
                    @class.ImplementsInterface(UseType($"Mediator.IPipelineBehavior<{tRequest}, {tResponse}>"));
                    // Qualified because the Infrastructure project can also import NServiceBus.IMessage (a global using).
                    @class.AddGenericTypeConstraint(tRequest, c => c.AddType("global::Mediator.IMessage"));

                    if (!IdentityIsInstalled())
                    {
                        // Without Intent.Application.Identity no request can be secured (CqrsModelTemplateHelpers
                        // raises an ElementException for one that is), so the behaviour passes every request through.
                        @class.AddMethod($"{UseType("System.Threading.Tasks.ValueTask")}<{tResponse}>", "Handle", method =>
                        {
                            method.AddParameter(tRequest, "message");
                            method.AddParameter(UseType($"Mediator.MessageHandlerDelegate<{tRequest}, {tResponse}>"), "next");
                            method.AddParameter(UseType("System.Threading.CancellationToken"), "cancellationToken");
                            method.AddStatement("return next(message, cancellationToken);");
                        });
                        return;
                    }

                    @class.AddConstructor(ctor =>
                    {
                        ctor.AddParameter(GetTypeName(CurrentUserServiceInterfaceTemplateId), "currentUserService", param => param.IntroduceReadonlyField());
                    });

                    // Handle only walks the attributes; each check is a private method so that no single method
                    // nests loops inside conditions (Sonar's cognitive complexity rule flagged the inline version at 27).
                    @class.AddMethod($"{UseType("System.Threading.Tasks.ValueTask")}<{tResponse}>", "Handle", method =>
                    {
                        method.Async(asValueTask: true);
                        // "message", not "request": the name Mediator's IPipelineBehavior declares (Sonar S927).
                        method.AddParameter(tRequest, "message");
                        method.AddParameter(UseType($"Mediator.MessageHandlerDelegate<{tRequest}, {tResponse}>"), "next");
                        method.AddParameter(UseType("System.Threading.CancellationToken"), "cancellationToken");

                        method.AddStatement($"var authorizeAttributes = message.GetType().GetCustomAttributes<{GetTypeName(AuthorizeAttributeTemplateId)}>();");
                        method.AddForEachStatement("authorizeAttribute", "authorizeAttributes", foreachAttribute =>
                        {
                            foreachAttribute.AddStatement("await EnsureAuthenticatedAsync();");
                            foreachAttribute.AddStatement("await EnsureInAnyRoleAsync(authorizeAttribute.Roles);");
                            foreachAttribute.AddStatement("await EnsureAnyPolicyAsync(authorizeAttribute.Policy);");
                        });

                        method.AddStatement("// User is authorized / authorization not required", s => s.SeparatedFromPrevious());
                        method.AddStatement("return await next(message, cancellationToken);");
                    });

                    var task = UseType("System.Threading.Tasks.Task");
                    var unauthorizedAccessException = UseType("System.UnauthorizedAccessException");
                    var forbiddenAccessException = GetTypeName(ForbiddenAccessExceptionTemplateId);

                    @class.AddMethod(task, "EnsureAuthenticatedAsync", method =>
                    {
                        method.Private();
                        method.Async();
                        method.AddStatement("// Must be an authenticated user");
                        method.AddIfStatement("await _currentUserService.GetAsync() is null", @if =>
                        {
                            @if.SeparatedFromPrevious(false);
                            @if.AddStatement($"throw new {unauthorizedAccessException}();");
                        });
                    });

                    AddAnyOfCheck(@class, task, forbiddenAccessException,
                        methodName: "EnsureInAnyRoleAsync",
                        parameterName: "roles",
                        itemName: "role",
                        checkInvocation: "_currentUserService.IsInRoleAsync(role)",
                        comment: "// Role-based authorization: must be a member of at least one role in roles");

                    AddAnyOfCheck(@class, task, forbiddenAccessException,
                        methodName: "EnsureAnyPolicyAsync",
                        parameterName: "policies",
                        itemName: "policy",
                        checkInvocation: "_currentUserService.AuthorizeAsync(policy)",
                        comment: "// Policy-based authorization: must be authorized by at least one policy");
                });
        }

        // Emits a check over a comma-separated attribute value: a blank value requires nothing, otherwise at least
        // one item must pass or the request is forbidden. Roles and policies share this shape.
        private static void AddAnyOfCheck(
            CSharpClass @class,
            string task,
            string forbiddenAccessException,
            string methodName,
            string parameterName,
            string itemName,
            string checkInvocation,
            string comment)
        {
            @class.AddMethod(task, methodName, method =>
            {
                method.Private();
                method.Async();
                method.AddParameter("string", parameterName);

                method.AddStatement(comment);
                method.AddIfStatement($"string.IsNullOrWhiteSpace({parameterName})", @if =>
                {
                    @if.SeparatedFromPrevious(false);
                    @if.AddStatement("return;");
                });

                method.AddForEachStatement(itemName, $"{parameterName}.Split(\",\").Select(x => x.Trim())", @foreach =>
                {
                    @foreach.AddIfStatement($"await {checkInvocation}", @if =>
                    {
                        @if.SeparatedFromPrevious(false);
                        @if.AddStatement("return;");
                    });
                });

                method.AddStatement($"throw new {forbiddenAccessException}();", s => s.SeparatedFromPrevious());
            });
        }

        private bool IdentityIsInstalled()
        {
            return TryGetTypeName(CurrentUserServiceInterfaceTemplateId, out _) &&
                TryGetTypeName(AuthorizeAttributeTemplateId, out _) &&
                TryGetTypeName(ForbiddenAccessExceptionTemplateId, out _);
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
