using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.QuartzScheduler
{
    public class NugetPackages : INugetPackages
    {
        public const string QuartzPackageName = "Quartz";
        public const string QuartzAspNetCorePackageName = "Quartz.AspNetCore";
        public const string QuartzExtensionsHostingPackageName = "Quartz.Extensions.Hosting";

        public void RegisterPackages()
        {
            NugetRegistry.Register(QuartzPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("4.10.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Binder", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options.ConfigurationExtensions", "10.0.0"),
                        ( >= 10, >= 0) => new PackageVersion("4.10.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Binder", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options.ConfigurationExtensions", "10.0.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{QuartzPackageName}'"),
                    }
                );
            NugetRegistry.Register(QuartzAspNetCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("4.10.0")
                            .WithNugetDependency("Quartz", "4.10.0"),
                        ( >= 9, >= 0) => new PackageVersion("3.22.14")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "9.0.0")
                            .WithNugetDependency("Quartz.Extensions.Hosting", "3.22.14"),
                        ( >= 8, >= 0) => new PackageVersion("3.22.14")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "8.0.0")
                            .WithNugetDependency("Quartz.Extensions.Hosting", "3.22.14"),
                        ( >= 2, >= 0) => new PackageVersion("3.22.14")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "2.1.1")
                            .WithNugetDependency("Quartz.Extensions.Hosting", "3.22.14"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{QuartzAspNetCorePackageName}'"),
                    }
                );
            NugetRegistry.Register(QuartzExtensionsHostingPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("4.10.0")
                            .WithNugetDependency("Quartz", "4.10.0"),
                        ( >= 9, >= 0) => new PackageVersion("3.22.14")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "9.0.0")
                            .WithNugetDependency("Quartz.Extensions.DependencyInjection", "3.22.14"),
                        ( >= 8, >= 0) => new PackageVersion("3.22.14")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "8.0.0")
                            .WithNugetDependency("Quartz.Extensions.DependencyInjection", "3.22.14"),
                        ( >= 2, >= 0) => new PackageVersion("3.22.14")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "2.1.1")
                            .WithNugetDependency("Quartz.Extensions.DependencyInjection", "3.22.14"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{QuartzExtensionsHostingPackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo Quartz(IOutputTarget outputTarget) => NugetRegistry.GetVersion(QuartzPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo QuartzExtensionsHosting(IOutputTarget outputTarget) => NugetRegistry.GetVersion(QuartzExtensionsHostingPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo QuartzAspNetCore(IOutputTarget outputTarget) => NugetRegistry.GetVersion(QuartzAspNetCorePackageName, outputTarget.GetMaxNetAppVersion());
    }
}
