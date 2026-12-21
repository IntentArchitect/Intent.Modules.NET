using System;
using System.Linq;
using System.Threading;
using Intent.Engine;
using Intent.Exceptions;
using Intent.Modelers.Domain.Api;
using Intent.Modules.AspNetCore.Identity;
using Intent.Modules.AspNetCore.IdentityService.Settings;
using Intent.Modules.AspNetCore.IdentityService.Templates.EmailSenderOptions;
using Intent.Modules.AspNetCore.IdentityService.Templates.IdentityServiceManager;
using Intent.Modules.AspNetCore.IdentityService.Templates.IdentityServiceManagerInterface;
using Intent.Modules.AspNetCore.IdentityService.Templates.SignInFailedException;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Plugins;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;
using Intent.Modules.Modelers.Services.Settings;
using Intent.Plugins.FactoryExtensions;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.FactoryExtension", Version = "1.0")]

namespace Intent.Modules.AspNetCore.IdentityService.FactoryExtensions
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public class ApplicationSecurityConfigurationExtension : FactoryExtensionBase
    {
        public override string Id => "Intent.AspNetCore.IdentityService.ApplicationSecurityConfigurationExtension";

        [IntentManaged(Mode.Ignore)]
        public override int Order => 0;

        protected override void OnAfterTemplateRegistrations(IApplication application)
        {
            RequireConfirmedAccountToSignIn(application);
            AddSignInFailedExceptionFilterCase(application);

            var applicationSecurityConfigurationTemplate = application.FindTemplateInstance<ICSharpFileBuilderTemplate>("Intent.Application.Identity.ApplicationSecurityConfiguration");

            if (applicationSecurityConfigurationTemplate is null)
            {
                return;
            }

            var dbContextTemplate = GetDbContextTemplate(application, applicationSecurityConfigurationTemplate.ExecutionContext);

            ConfigureIdentityStore(application, dbContextTemplate);
        }

        /// <summary>
        /// With Requires Confirmed Account on, Register sends a confirmation email, and ASP.NET Core Identity must also refuse
        /// to sign in an unconfirmed user: CheckPasswordSignInAsync and CanSignInAsync read IdentityOptions.SignIn. A
        /// separate Configure call composes with Intent.AspNetCore.Identity's own, which this module doesn't own.
        /// </summary>
        private static void RequireConfirmedAccountToSignIn(IApplication application)
        {
            var identityConfigurationTemplate = application.FindTemplateInstance<ICSharpFileBuilderTemplate>("Intent.AspNetCore.Identity.AspNetCoreIdentityConfiguration");
            if (identityConfigurationTemplate is null ||
                !identityConfigurationTemplate.ExecutionContext.Settings.GetIdentityServiceSettings().RequiresConfirmedAccount())
            {
                return;
            }

            identityConfigurationTemplate.CSharpFile.AfterBuild(file =>
            {
                var method = file.Classes.First().FindMethod("ConfigureIdentity");
                method?.AddStatement("services.Configure<IdentityOptions>(options => options.SignIn.RequireConfirmedAccount = true);");
            });
        }

        /// <summary>
        /// Login throws SignInFailedException with the SignInResult ("Failed", "LockedOut", "NotAllowed") as its message. With
        /// Intent.AspNetCore.Controllers this adds a filter case answering it with a 401 problem whose detail is that message,
        /// as ASP.NET Core Identity's MapIdentityApi does. Only this module's own exception exposes its message: the filter's
        /// UnauthorizedAccessException case stays an empty 401, since framework messages (file access, for one) carry paths.
        /// The exception derives from UnauthorizedAccessException, so its case must sit above that one (CS8120 otherwise);
        /// it is added after the filter's own cases (order 1000) and moved there.
        /// </summary>
        private static void AddSignInFailedExceptionFilterCase(IApplication application)
        {
            var filterTemplate = application.FindTemplateInstance<ICSharpFileBuilderTemplate>("Intent.AspNetCore.Controllers.ExceptionFilter");
            if (filterTemplate is null)
            {
                return;
            }

            filterTemplate.CSharpFile.OnBuild(file =>
            {
                var switchStatement = file.Classes
                    .FirstOrDefault(c => c.Name == "ExceptionFilter")?
                    .FindMethod("OnException")?
                    .FindStatement(s => s.HasMetadata("exception-switch")) as CSharpSwitchStatement;
                if (switchStatement is null)
                {
                    return;
                }

                var exceptionType = filterTemplate.GetTypeName(SignInFailedExceptionTemplate.TemplateId);
                if (switchStatement.Statements.Any(s => s.GetText(string.Empty).TrimStart().StartsWith($"case {exceptionType} ")))
                {
                    return;
                }

                file.AddUsing("Microsoft.AspNetCore.Http");
                switchStatement.AddCase($"{exceptionType} exception", block => block
                    .AddInvocationStatement("context.Result = new UnauthorizedObjectResult", invoke => invoke
                        .AddArgument(new CSharpObjectInitializerBlock("new ProblemDetails")
                            .AddInitStatement("Status", "StatusCodes.Status401Unauthorized")
                            .AddInitStatement("Title", "\"Unauthorized\"")
                            .AddInitStatement("Detail", "exception.Message"))
                        .WithoutSemicolon())
                    .AddInvocationStatement(".AddContextInformation", stmt => stmt.AddArgument("context"))
                    .AddStatement("context.ExceptionHandled = true;")
                    .WithBreak());

                var added = switchStatement.Statements.Last();
                var insertBefore = switchStatement.Statements.FirstOrDefault(s => IsCaseFor(s, "UnauthorizedAccessException"))
                    ?? switchStatement.Statements.FirstOrDefault(s => s.GetText(string.Empty).TrimStart().StartsWith("default"));
                if (insertBefore is not null && insertBefore != added)
                {
                    switchStatement.Statements.Remove(added);
                    switchStatement.Statements.Insert(switchStatement.Statements.IndexOf(insertBefore), added);
                }
            }, 1000);
        }

        private static bool IsCaseFor(CSharpStatement statement, string typeName)
        {
            var text = statement.GetText(string.Empty).TrimStart();
            return text.StartsWith($"case {typeName}:") || text.StartsWith($"case {typeName} ") ||
                   text.StartsWith($"case System.{typeName}:") || text.StartsWith($"case System.{typeName} ");
        }

        private ICSharpFileBuilderTemplate ConfigureIdentityStore(IApplication application, ICSharpFileBuilderTemplate dbContext)
        {
            var infrastructureDependencyInjection = application.FindTemplateInstance<ICSharpFileBuilderTemplate>("Intent.Infrastructure.DependencyInjection.DependencyInjection");

            if (infrastructureDependencyInjection is not null)
            {
                infrastructureDependencyInjection.AddNugetDependency(NugetPackages.MicrosoftAspNetCoreIdentityEntityFrameworkCore(infrastructureDependencyInjection.OutputTarget));
                infrastructureDependencyInjection.AddNugetDependency(NugetPackages.MicrosoftAspNetCoreIdentity(infrastructureDependencyInjection.OutputTarget));
                infrastructureDependencyInjection.AddNugetDependency(NugetPackages.SystemIdentityModelTokensJwt(infrastructureDependencyInjection.OutputTarget));
                // Security pin: System.IdentityModel.Tokens.Jwt 8.x pulls Microsoft.IdentityModel.Tokens 8.x, whose
                // Microsoft.Bcl.Cryptography >= 10.0.2 dependency resolves to a version GHSA-jhxf-6qff-p2jg covers, on every
                // framework. A direct reference overrides it.
                infrastructureDependencyInjection.AddNugetDependency(NugetPackages.MicrosoftBclCryptography(infrastructureDependencyInjection.OutputTarget));
                // Security pin: Microsoft.AspNetCore.Identity 2.3.x pulls Microsoft.AspNetCore.Http 2.3.x, whose
                // Microsoft.AspNetCore.WebUtilities >= 2.3.13 dependency resolves to a version GHSA-6527-9fp8-r4x6 covers
                // (>= 2.3.0, <= 2.3.13), on every framework. A direct reference overrides it.
                infrastructureDependencyInjection.AddNugetDependency(NugetPackages.MicrosoftAspNetCoreWebUtilities(infrastructureDependencyInjection.OutputTarget));
            }

            if (dbContext == null)
            {
                return null;
            }

            return dbContext;
        }

        private static ICSharpFileBuilderTemplate GetDbContextTemplate(IApplication application, ISoftwareFactoryExecutionContext executionContext)
        {
            var result = application.FindTemplateInstance<ICSharpFileBuilderTemplate>(TemplateDependency.OnTemplate(TemplateRoles.Infrastructure.Data.DbContext));
            if (result != null) return result;
            result = application.FindTemplateInstance<ICSharpFileBuilderTemplate>(TemplateDependency.OnTemplate("Intent.EntityFrameworkCore.DbContext"));

            if (result != null)
            {
                return result;
            }

            throw new Exception("Unable to find DB Context template. The 'Intent.AspNetCore.IdentityService' modules require the 'Intent.EntityFrameworkCore' module to be installed, along with a properly configured Domain package.");
        }
    }
}