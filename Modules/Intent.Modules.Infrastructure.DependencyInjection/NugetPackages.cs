using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.Infrastructure.DependencyInjection
{
    public class NugetPackages : INugetPackages
    {
        public const string MicrosoftExtensionsConfigurationAbstractionsPackageName = "Microsoft.Extensions.Configuration.Abstractions";
        public const string MicrosoftExtensionsConfigurationBinderPackageName = "Microsoft.Extensions.Configuration.Binder";
        public const string MicrosoftExtensionsDependencyInjectionPackageName = "Microsoft.Extensions.DependencyInjection";

        public void RegisterPackages()
        {
            NugetRegistry.Register(MicrosoftExtensionsConfigurationAbstractionsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "11.0.1"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "10.0.16"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationAbstractionsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsConfigurationBinderPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationBinderPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsDependencyInjectionPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.16"),
                        ( >= 2, >= 1) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1")
                            .WithNugetDependency("System.Threading.Tasks.Extensions", "4.6.3"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsDependencyInjectionPackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo MicrosoftExtensionsConfigurationAbstractions(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationAbstractionsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsDependencyInjection(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsDependencyInjectionPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationBinder(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationBinderPackageName, outputTarget.GetMaxNetAppVersion());
    }
}
