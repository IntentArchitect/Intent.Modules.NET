using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.Aws.Lambda.Functions
{
    public class NugetPackages : INugetPackages
    {
        public const string AmazonLambdaAnnotationsPackageName = "Amazon.Lambda.Annotations";
        public const string AmazonLambdaAPIGatewayEventsPackageName = "Amazon.Lambda.APIGatewayEvents";
        public const string AmazonLambdaCorePackageName = "Amazon.Lambda.Core";
        public const string AmazonLambdaLoggingAspNetCorePackageName = "Amazon.Lambda.Logging.AspNetCore";
        public const string AmazonLambdaSerializationSystemTextJsonPackageName = "Amazon.Lambda.Serialization.SystemTextJson";
        public const string MicrosoftExtensionsConfigurationBinderPackageName = "Microsoft.Extensions.Configuration.Binder";
        public const string MicrosoftExtensionsConfigurationJsonPackageName = "Microsoft.Extensions.Configuration.Json";
        public const string MicrosoftExtensionsConfigurationUserSecretsPackageName = "Microsoft.Extensions.Configuration.UserSecrets";
        public const string MicrosoftExtensionsDependencyInjectionPackageName = "Microsoft.Extensions.DependencyInjection";
        public const string MicrosoftExtensionsLoggingPackageName = "Microsoft.Extensions.Logging";

        public void RegisterPackages()
        {
            NugetRegistry.Register(AmazonLambdaAnnotationsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("2.4.3")
                            .WithNugetDependency("Amazon.Lambda.Core", "3.4.0"),
                        ( >= 8, >= 0) => new PackageVersion("2.4.3")
                            .WithNugetDependency("Amazon.Lambda.Core", "3.4.0"),
                        ( >= 2, >= 0) => new PackageVersion("2.4.3")
                            .WithNugetDependency("Amazon.Lambda.Core", "3.4.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{AmazonLambdaAnnotationsPackageName}'"),
                    }
                );
            NugetRegistry.Register(AmazonLambdaAPIGatewayEventsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("3.0.1"),
                        ( >= 8, >= 0) => new PackageVersion("3.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("2.7.3")
                            .WithNugetDependency("Newtonsoft.Json", "13.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{AmazonLambdaAPIGatewayEventsPackageName}'"),
                    }
                );
            NugetRegistry.Register(AmazonLambdaCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("3.4.0"),
                        ( >= 8, >= 0) => new PackageVersion("3.4.0"),
                        ( >= 2, >= 0) => new PackageVersion("3.4.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{AmazonLambdaCorePackageName}'"),
                    }
                );
            NugetRegistry.Register(AmazonLambdaLoggingAspNetCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("5.1.1")
                            .WithNugetDependency("Amazon.Lambda.Core", "3.4.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "2.1.0"),
                        ( >= 8, >= 0) => new PackageVersion("5.1.1")
                            .WithNugetDependency("Amazon.Lambda.Core", "3.4.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "2.1.0"),
                        ( >= 6, >= 0) => new PackageVersion("4.1.1")
                            .WithNugetDependency("Amazon.Lambda.Core", "2.7.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "2.1.0"),
                        ( >= 2, >= 0) => new PackageVersion("3.1.1")
                            .WithNugetDependency("Amazon.Lambda.Core", "2.5.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "2.1.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "2.1.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{AmazonLambdaLoggingAspNetCorePackageName}'"),
                    }
                );
            NugetRegistry.Register(AmazonLambdaSerializationSystemTextJsonPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("3.0.1")
                            .WithNugetDependency("Amazon.Lambda.Core", "3.3.0"),
                        ( >= 8, >= 0) => new PackageVersion("3.0.1")
                            .WithNugetDependency("Amazon.Lambda.Core", "3.3.0"),
                        ( >= 6, >= 0) => new PackageVersion("2.4.5")
                            .WithNugetDependency("Amazon.Lambda.Core", "2.8.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{AmazonLambdaSerializationSystemTextJsonPackageName}'"),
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
                        ( >= 6, >= 0) => new PackageVersion("6.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "6.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationBinderPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsConfigurationJsonPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 9, >= 0) => new PackageVersion("8.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "8.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "8.0.0"),
                        ( >= 8, >= 0) => new PackageVersion("8.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "8.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "8.0.0"),
                        ( >= 2, >= 1) => new PackageVersion("8.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "8.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "8.0.0")
                            .WithNugetDependency("System.Text.Json", "8.0.5"),
                        ( >= 2, >= 0) => new PackageVersion("8.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "8.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "8.0.0")
                            .WithNugetDependency("System.Text.Json", "8.0.5"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationJsonPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftExtensionsConfigurationUserSecretsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 9, >= 0) => new PackageVersion("8.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "8.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "8.0.0"),
                        ( >= 8, >= 0) => new PackageVersion("8.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "8.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "8.0.0"),
                        ( >= 2, >= 0) => new PackageVersion("8.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "8.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "8.0.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationUserSecretsPackageName}'"),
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
                        ( >= 6, >= 0) => new PackageVersion("6.0.2", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "6.0.0"),
                        ( >= 2, >= 1) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1")
                            .WithNugetDependency("System.Threading.Tasks.Extensions", "4.6.3"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsDependencyInjectionPackageName}'"),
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
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.16"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "6.0.2")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "6.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "6.0.4")
                            .WithNugetDependency("Microsoft.Extensions.Options", "6.0.1")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "6.0.2"),
                        ( >= 2, >= 1) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Options", "11.0.1")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "11.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Options", "11.0.1")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsLoggingPackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo AmazonLambdaAnnotations(IOutputTarget outputTarget) => NugetRegistry.GetVersion(AmazonLambdaAnnotationsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo AmazonLambdaAPIGatewayEvents(IOutputTarget outputTarget) => NugetRegistry.GetVersion(AmazonLambdaAPIGatewayEventsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo AmazonLambdaCore(IOutputTarget outputTarget) => NugetRegistry.GetVersion(AmazonLambdaCorePackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo AmazonLambdaLoggingAspNetCore(IOutputTarget outputTarget) => NugetRegistry.GetVersion(AmazonLambdaLoggingAspNetCorePackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo AmazonLambdaSerializationSystemTextJson(IOutputTarget outputTarget) => NugetRegistry.GetVersion(AmazonLambdaSerializationSystemTextJsonPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationBinder(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationBinderPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationJson(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationJsonPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationUserSecrets(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationUserSecretsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsDependencyInjection(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsDependencyInjectionPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsLogging(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsLoggingPackageName, outputTarget.GetMaxNetAppVersion());
    }
}