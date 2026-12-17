using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.AspNetCore.Scalar
{
    public class NugetPackages : INugetPackages
    {
        public const string MicrosoftAspNetCoreOpenApiPackageName = "Microsoft.AspNetCore.OpenApi";
        public const string ScalarAspNetCorePackageName = "Scalar.AspNetCore";

        public void RegisterPackages()
        {
            NugetRegistry.Register(MicrosoftAspNetCoreOpenApiPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.AspNetCore.WebUtilities", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Hosting", "11.0.1")
                            .WithNugetDependency("Microsoft.OpenApi", "3.11.0"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.OpenApi", "2.13.0"),
                        ( >= 9, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Microsoft.OpenApi", "1.6.31"),
                        ( >= 8, >= 0) => new PackageVersion("8.0.34")
                            .WithNugetDependency("Microsoft.OpenApi", "1.6.31"),
                        ( >= 7, >= 0) => new PackageVersion("7.0.20")
                            .WithNugetDependency("Microsoft.OpenApi", "1.4.3"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAspNetCoreOpenApiPackageName}'"),
                    }
                );
            NugetRegistry.Register(ScalarAspNetCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("3.5.0"),
                        ( >= 10, >= 0) => new PackageVersion("3.5.0"),
                        ( >= 9, >= 0) => new PackageVersion("2.21.0"),
                        ( >= 8, >= 0) => new PackageVersion("2.21.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{ScalarAspNetCorePackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo MicrosoftAspNetCoreOpenApi(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAspNetCoreOpenApiPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo ScalarAspNetCore(IOutputTarget outputTarget) => NugetRegistry.GetVersion(ScalarAspNetCorePackageName, outputTarget.GetMaxNetAppVersion());
    }
}