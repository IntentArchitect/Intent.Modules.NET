using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.AspNetCore.Identity.AccountController
{
    public class NugetPackages : INugetPackages
    {
        public const string DuendeIdentityModelPackageName = "Duende.IdentityModel";
        public const string MicrosoftAspNetCoreAuthenticationJwtBearerPackageName = "Microsoft.AspNetCore.Authentication.JwtBearer";
        public const string MicrosoftBclCryptographyPackageName = "Microsoft.Bcl.Cryptography";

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
        }

        public static NugetPackageInfo DuendeIdentityModel(IOutputTarget outputTarget) => NugetRegistry.GetVersion(DuendeIdentityModelPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAspNetCoreAuthenticationJwtBearer(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAspNetCoreAuthenticationJwtBearerPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftBclCryptography(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftBclCryptographyPackageName, outputTarget.GetMaxNetAppVersion());
    }
}
