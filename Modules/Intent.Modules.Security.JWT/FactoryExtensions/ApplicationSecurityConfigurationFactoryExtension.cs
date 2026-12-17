using System.Linq;
using System.Reflection.Metadata;
using Intent.Engine;
using Intent.Modules.Application.Identity.Templates.ApplicationSecurityConfiguration;
using Intent.Modules.AspNetCore.Events;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.DependencyInjection;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.VisualStudio;
using Intent.Modules.Common.Plugins;
using Intent.Modules.Common.Templates;
using Intent.Modules.Common.VisualStudio;
using Intent.Modules.Security.JWT.Settings;
using Intent.Plugins.FactoryExtensions;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.FactoryExtension", Version = "1.0")]

namespace Intent.Modules.Security.JWT.FactoryExtensions;

[IntentManaged(Mode.Fully, Body = Mode.Merge)]
public class ApplicationSecurityConfigurationFactoryExtension : FactoryExtensionBase
{
    public override string Id => "Intent.Security.JWT.ApplicationSecurityConfigurationFactoryExtension";

    [IntentManaged(Mode.Ignore)] public override int Order => 0;

    protected override void OnAfterTemplateRegistrations(IApplication application)
    {
        var templates = application.FindTemplateInstances<ApplicationSecurityConfigurationTemplate>(TemplateDependency.OnTemplate(ApplicationSecurityConfigurationTemplate.TemplateId));
        foreach (var template in templates)
        {
            if (!template.OutputTarget.GetProject().HasMicrosoftNetSdkWeb())
            {
                continue;
            }

            // Remove the deprecated "IdentityModel" package, superseded by Duende.IdentityModel
            application.EventDispatcher.Publish(new RemoveNugetPackageEvent("IdentityModel", template.OutputTarget));

            template.AddNugetDependency(NugetPackages.MicrosoftAspNetCoreAuthenticationJwtBearer(template.OutputTarget));
            template.AddNugetDependency(NugetPackages.DuendeIdentityModel(template.OutputTarget));
            // Security pin: JwtBearer 10.x/11.x pulls Microsoft.IdentityModel 8.x, whose Microsoft.Bcl.Cryptography >= 10.0.2
            // dependency resolves to a version GHSA-jhxf-6qff-p2jg covers. A direct reference overrides it.
            if (template.OutputTarget.GetMaxNetAppVersion().Major >= 10)
            {
                template.AddNugetDependency(NugetPackages.MicrosoftBclCryptography(template.OutputTarget));
            }

            // Intent.Security.MSAL's ApplicationSecurityConfigurationFactoryExtension also adds a
            // "ConfigureAuthorization" method to this same template when both modules are installed
            // together. Claim it synchronously here (before scheduling AfterBuild) so whichever
            // extension runs second skips adding it - checking inside the AfterBuild callback itself
            // wouldn't work, since each extension's callback runs against its own isolated view and
            // can't see the other's additions.
            var canAddConfigureAuthorization = !template.CSharpFile.TryGetMetadata<bool>("configure-authorization-method-added", out _);
            if (canAddConfigureAuthorization)
            {
                template.CSharpFile.AddMetadata("configure-authorization-method-added", true);
            }

            template.CSharpFile.AfterBuild(file =>
            {
            file.AddUsing("System")
                .AddUsing("System.IdentityModel.Tokens.Jwt")
                .AddUsing("Microsoft.AspNetCore.Authentication.JwtBearer")
                .AddUsing("Microsoft.AspNetCore.Authorization")
                .AddUsing("Microsoft.Extensions.Configuration")
                .AddUsing("Microsoft.Extensions.DependencyInjection");
            var priClass = file.Classes.First();

            var configMethod = priClass.FindMethod("ConfigureApplicationSecurity");
            configMethod.FindStatement(stmt => stmt.GetText("").Contains("return services")).Remove();


            var jwtBearer = new CSharpInvocationStatement("AddJwtBearer");
            switch (application.GetSettings().GetJWTSecuritySettings().JWTBearerAuthenticationType().AsEnum())
            {
                case JWTSecuritySettings.JWTBearerAuthenticationTypeOptionsEnum.Manual:
                        var tokenValidationParametersType = file.Template.UseType("Microsoft.IdentityModel.Tokens.TokenValidationParameters");
                        var symmetricSecurityKeyType = file.Template.UseType("Microsoft.IdentityModel.Tokens.SymmetricSecurityKey");
                        jwtBearer
                            .AddArgument("JwtBearerDefaults.AuthenticationScheme")
                            .AddArgument(new CSharpLambdaBlock("options")
                                .AddStatement(new CSharpObjectInitializerBlock($"options.TokenValidationParameters = new {tokenValidationParametersType}")
                                    .AddInitStatement("ValidateIssuer", "true")
                                    .AddInitStatement("ValidIssuer", @"configuration.GetSection(""JwtToken:Issuer"").Get<string>()")
                                    .AddInitStatement("ValidateAudience", "true")
                                    .AddInitStatement("ValidAudience", @"configuration.GetSection(""JwtToken:Audience"").Get<string>()")
                                    .AddInitStatement("ValidateIssuerSigningKey", "true")
                                    .AddInitStatement("IssuerSigningKey", $@"new {symmetricSecurityKeyType}(Convert.FromBase64String(configuration.GetSection(""JwtToken:SigningKey"").Get<string>()!))")
                                    .AddInitStatement("NameClaimType", @"""sub""")
                                    .WithSemicolon())
                                .AddStatement(@"options.TokenValidationParameters.RoleClaimType = ""role"";")
                                .AddStatement("options.SaveToken = true;"))
                            .WithArgumentsOnNewLines();
                        break;
                case JWTSecuritySettings.JWTBearerAuthenticationTypeOptionsEnum.Oidc:
                default:
                    jwtBearer
                        .AddArgument("JwtBearerDefaults.AuthenticationScheme")
                        .AddArgument(new CSharpLambdaBlock("options")
                            .AddStatements($@"
                        options.Authority = configuration.GetSection(""Security.Bearer:Authority"").Get<string>();
                        options.Audience = configuration.GetSection(""Security.Bearer:Audience"").Get<string>();

                        options.TokenValidationParameters.RoleClaimType = ""role"";
                        options.SaveToken = true;"))
                        .WithArgumentsOnNewLines();
                    break;
                }


                configMethod.AddStatement("JwtSecurityTokenHandler.DefaultMapInboundClaims = false;")
                    .AddStatement("services.AddHttpContextAccessor();")
                    .AddStatement(new CSharpMethodChainStatement("services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)")
                        .AddChainStatement(jwtBearer)
                        .WithoutSemicolon()
                        .AddMetadata("add-authentication", true))
                    .AddMethodChainStatement("services.AddAuthorization(ConfigureAuthorization)", stmt => stmt.AddMetadata("add-authorization", true))
                    .AddStatement("return services;", s => s.SeparatedFromPrevious());

                if (canAddConfigureAuthorization)
                {
                    priClass.AddMethod("void", "ConfigureAuthorization", method => method
                        .Private().Static()
                        .AddAttribute(CSharpIntentManagedAttribute.Ignore())
                        .AddParameter("AuthorizationOptions", "options")
                        .AddStatement("// Configure policies and other authorization options here. For example:")
                        .AddStatement("// options.AddPolicy(\"EmployeeOnly\", policy => policy.RequireClaim(\"role\", \"employee\"));")
                        .AddStatement("// options.AddPolicy(\"AdminOnly\", policy => policy.RequireClaim(\"role\", \"admin\"));"));
                }
            }, 1);
        }
    }
}