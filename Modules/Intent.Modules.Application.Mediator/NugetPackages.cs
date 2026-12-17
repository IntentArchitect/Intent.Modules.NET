using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.Application.Mediator
{
    public class NugetPackages : INugetPackages
    {
        public const string MediatorAbstractionsPackageName = "Mediator.Abstractions";
        public const string MediatorSourceGeneratorPackageName = "Mediator.SourceGenerator";
        public const string MicrosoftExtensionsConfigurationBinderPackageName = "Microsoft.Extensions.Configuration.Binder";
        public const string MicrosoftExtensionsLoggingPackageName = "Microsoft.Extensions.Logging";

        public void RegisterPackages()
        {
            NugetRegistry.Register(MediatorAbstractionsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 8, >= 0) => new PackageVersion("3.0.2", locked: true),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MediatorAbstractionsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MediatorSourceGeneratorPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 8, >= 0) => new PackageVersion("3.0.2", locked: true)
                            .SpecifyAssetsBehaviour(privateAssets: new[] { "all" }, includeAssets: new[] { "runtime", "build", "native", "contentFiles", "analyzers" }),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MediatorSourceGeneratorPackageName}'"),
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
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationBinderPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsLoggingPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Options", "11.0.1"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.16"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsLoggingPackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo MediatorAbstractions(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MediatorAbstractionsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MediatorSourceGenerator(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MediatorSourceGeneratorPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationBinder(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationBinderPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsLogging(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsLoggingPackageName, outputTarget.GetMaxNetAppVersion());
    }
}