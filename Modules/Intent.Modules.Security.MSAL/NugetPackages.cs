using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.Security.MSAL
{
    public class NugetPackages : INugetPackages
    {
        public const string DuendeIdentityModelPackageName = "Duende.IdentityModel";
        public const string MicrosoftAspNetCoreAuthenticationJwtBearerPackageName = "Microsoft.AspNetCore.Authentication.JwtBearer";
        public const string MicrosoftAspNetCoreAuthenticationOpenIdConnectPackageName = "Microsoft.AspNetCore.Authentication.OpenIdConnect";
        public const string MicrosoftBclCryptographyPackageName = "Microsoft.Bcl.Cryptography";
        public const string MicrosoftIdentityWebPackageName = "Microsoft.Identity.Web";
        public const string MicrosoftIdentityWebMicrosoftGraphPackageName = "Microsoft.Identity.Web.MicrosoftGraph";
        public const string MicrosoftIdentityWebUIPackageName = "Microsoft.Identity.Web.UI";

        public void RegisterPackages()
        {
            NugetRegistry.Register(DuendeIdentityModelPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 8, >= 0) => new PackageVersion("7.1.0", locked: true),
                        ( >= 2, >= 0) => new PackageVersion("7.1.0", locked: true)
                            .WithNugetDependency("System.Text.Json", "8.0.5"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{DuendeIdentityModelPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAspNetCoreAuthenticationJwtBearerPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.19.2"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.19.2"),
                        ( >= 9, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.19.2"),
                        ( >= 8, >= 0) => new PackageVersion("8.0.34")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "7.7.3"),
                        ( >= 7, >= 0) => new PackageVersion("7.0.20"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "6.35.0"),
                        ( >= 2, >= 0) => new PackageVersion("2.3.15")
                            .WithNugetDependency("Microsoft.AspNetCore.Authentication", "2.3.14")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "5.7.1")
                            .WithNugetDependency("System.Security.Cryptography.Xml", "8.0.5"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAspNetCoreAuthenticationJwtBearerPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAspNetCoreAuthenticationOpenIdConnectPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.19.2"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.19.2"),
                        ( >= 9, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.19.2"),
                        ( >= 8, >= 0) => new PackageVersion("8.0.34")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "7.7.3"),
                        ( >= 7, >= 0) => new PackageVersion("7.0.20"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "6.35.0"),
                        ( >= 2, >= 0) => new PackageVersion("2.3.15")
                            .WithNugetDependency("Microsoft.AspNetCore.Authentication.OAuth", "2.3.14")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "5.7.1")
                            .WithNugetDependency("System.Security.Cryptography.Xml", "8.0.5"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAspNetCoreAuthenticationOpenIdConnectPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftBclCryptographyPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("System.Formats.Asn1", "10.0.16"),
                        ( >= 2, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("System.Formats.Asn1", "10.0.16")
                            .WithNugetDependency("System.Memory", "4.6.3")
                            .WithNugetDependency("System.Runtime.CompilerServices.Unsafe", "6.1.2"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftBclCryptographyPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftIdentityWebPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.Certificate", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.Certificateless", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenAcquisition", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenCache", "4.19.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.23.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Validators", "8.23.0")
                            .WithNugetDependency("System.IdentityModel.Tokens.Jwt", "8.23.0"),
                        ( >= 9, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.Certificate", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.Certificateless", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenAcquisition", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenCache", "4.19.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.23.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Validators", "8.23.0")
                            .WithNugetDependency("System.IdentityModel.Tokens.Jwt", "8.23.0"),
                        ( >= 8, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.Certificate", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.Certificateless", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenAcquisition", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenCache", "4.19.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.23.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Validators", "8.23.0")
                            .WithNugetDependency("System.IdentityModel.Tokens.Jwt", "8.23.0"),
                        ( >= 2, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.AspNetCore.DataProtection", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "8.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Hosting", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Http", "8.0.0")
                            .WithNugetDependency("Microsoft.Identity.Client", "4.93.0")
                            .WithNugetDependency("Microsoft.Identity.Web.Certificate", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.Certificateless", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenAcquisition", "4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenCache", "4.19.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "8.23.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Validators", "8.23.0")
                            .WithNugetDependency("System.Formats.Asn1", "10.0.2")
                            .WithNugetDependency("System.IdentityModel.Tokens.Jwt", "8.23.0")
                            .WithNugetDependency("System.Security.Cryptography.Xml", "4.7.1")
                            .WithNugetDependency("System.Text.Json", "8.0.6"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftIdentityWebPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftIdentityWebMicrosoftGraphPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Graph", "4.36.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenAcquisition", "4.19.0"),
                        ( >= 9, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Graph", "4.36.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenAcquisition", "4.19.0"),
                        ( >= 8, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Graph", "4.36.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenAcquisition", "4.19.0"),
                        ( >= 2, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Graph", "4.36.0")
                            .WithNugetDependency("Microsoft.Identity.Web.TokenAcquisition", "4.19.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftIdentityWebMicrosoftGraphPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftIdentityWebUIPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 9, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web", "4.19.0"),
                        ( >= 8, >= 0) => new PackageVersion("4.19.0")
                            .WithNugetDependency("Microsoft.Identity.Web", "4.19.0"),
                        ( >= 7, >= 0) => new PackageVersion("3.16.0")
                            .WithNugetDependency("Microsoft.Identity.Web", "3.16.0"),
                        ( >= 6, >= 0) => new PackageVersion("3.16.0")
                            .WithNugetDependency("Microsoft.Identity.Web", "3.16.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftIdentityWebUIPackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo DuendeIdentityModel(IOutputTarget outputTarget) => NugetRegistry.GetVersion(DuendeIdentityModelPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAspNetCoreAuthenticationOpenIdConnect(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAspNetCoreAuthenticationOpenIdConnectPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftBclCryptography(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftBclCryptographyPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAspNetCoreAuthenticationJwtBearer(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAspNetCoreAuthenticationJwtBearerPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftIdentityWeb(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftIdentityWebPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftIdentityWebMicrosoftGraph(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftIdentityWebMicrosoftGraphPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftIdentityWebUI(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftIdentityWebUIPackageName, outputTarget.GetMaxNetAppVersion());
    }
}
