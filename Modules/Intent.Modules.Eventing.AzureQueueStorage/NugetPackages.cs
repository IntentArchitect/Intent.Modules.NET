using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.Eventing.AzureQueueStorage
{
    public class NugetPackages : INugetPackages
    {
        public const string AzureStorageQueuesPackageName = "Azure.Storage.Queues";
        public const string MicrosoftExtensionsHostingPackageName = "Microsoft.Extensions.Hosting";

        public void RegisterPackages()
        {
            NugetRegistry.Register(AzureStorageQueuesPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("12.28.2")
                            .WithNugetDependency("Azure.Core", "1.60.0")
                            .WithNugetDependency("Azure.Storage.Common", "12.29.1"),
                        ( >= 8, >= 0) => new PackageVersion("12.28.2")
                            .WithNugetDependency("Azure.Core", "1.60.0")
                            .WithNugetDependency("Azure.Storage.Common", "12.29.1"),
                        ( >= 2, >= 1) => new PackageVersion("12.28.2")
                            .WithNugetDependency("Azure.Core", "1.60.0")
                            .WithNugetDependency("Azure.Storage.Common", "12.29.1"),
                        ( >= 2, >= 0) => new PackageVersion("12.28.2")
                            .WithNugetDependency("Azure.Core", "1.60.0")
                            .WithNugetDependency("Azure.Storage.Common", "12.29.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{AzureStorageQueuesPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsHostingPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Binder", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.CommandLine", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.EnvironmentVariables", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.UserSecrets", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Console", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Debug", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventLog", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventSource", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Binder", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.CommandLine", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.EnvironmentVariables", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.UserSecrets", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Console", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Debug", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventLog", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventSource", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Options", "11.0.1"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Binder", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.CommandLine", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.EnvironmentVariables", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.UserSecrets", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Console", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Debug", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventLog", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventSource", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Binder", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.CommandLine", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.EnvironmentVariables", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.UserSecrets", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Configuration", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Console", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Debug", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventLog", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventSource", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.16"),
                        ( >= 2, >= 1) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Binder", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.CommandLine", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.EnvironmentVariables", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.UserSecrets", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Console", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Debug", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventLog", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventSource", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Options", "11.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Binder", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.CommandLine", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.EnvironmentVariables", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.UserSecrets", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Console", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Debug", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventLog", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.EventSource", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Options", "11.0.1")
                            .WithNugetDependency("System.Threading.Tasks.Extensions", "4.6.3"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsHostingPackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo AzureStorageQueues(IOutputTarget outputTarget) => NugetRegistry.GetVersion(AzureStorageQueuesPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsHosting(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsHostingPackageName, outputTarget.GetMaxNetAppVersion());
    }
}