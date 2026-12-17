using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.EntityFrameworkCore.DesignTimeDbContextFactory
{
    public class NugetPackages : INugetPackages
    {
        public const string MicrosoftExtensionsConfigurationEnvironmentVariablesPackageName = "Microsoft.Extensions.Configuration.EnvironmentVariables";
        public const string MicrosoftExtensionsConfigurationFileExtensionsPackageName = "Microsoft.Extensions.Configuration.FileExtensions";
        public const string MicrosoftExtensionsConfigurationJsonPackageName = "Microsoft.Extensions.Configuration.Json";
        public const string MicrosoftExtensionsConfigurationUserSecretsPackageName = "Microsoft.Extensions.Configuration.UserSecrets";

        public void RegisterPackages()
        {
            NugetRegistry.Register(MicrosoftExtensionsConfigurationEnvironmentVariablesPackageName,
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
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationEnvironmentVariablesPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsConfigurationFileExtensionsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "11.0.1"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "10.0.16"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationFileExtensionsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsConfigurationJsonPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("System.Text.Json", "11.0.1"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "10.0.16")
                            .WithNugetDependency("System.Text.Json", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "10.0.16")
                            .WithNugetDependency("System.Text.Json", "10.0.16"),
                        ( >= 2, >= 1) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("System.Text.Json", "11.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("System.Text.Json", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationJsonPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsConfigurationUserSecretsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "10.0.16"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationUserSecretsPackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo MicrosoftExtensionsConfigurationFileExtensions(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationFileExtensionsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationJson(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationJsonPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationUserSecrets(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationUserSecretsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationEnvironmentVariables(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationEnvironmentVariablesPackageName, outputTarget.GetMaxNetAppVersion());
    }
}
