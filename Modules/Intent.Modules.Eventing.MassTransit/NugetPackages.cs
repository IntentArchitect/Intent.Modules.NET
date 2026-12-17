using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.Modules.Eventing.MassTransit.Settings;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.Eventing.MassTransit
{
    public class NugetPackages : INugetPackages
    {
        [IntentIgnore]
        private readonly IApplicationSettingsProvider _applicationSettingsProvider;

        public const string MassTransitPackageName = "MassTransit";
        public const string MassTransitAbstractionsPackageName = "MassTransit.Abstractions";
        public const string MassTransitAmazonSQSPackageName = "MassTransit.AmazonSQS";
        public const string MassTransitAzureServiceBusCorePackageName = "MassTransit.Azure.ServiceBus.Core";
        public const string MassTransitEntityFrameworkCorePackageName = "MassTransit.EntityFrameworkCore";
        public const string MassTransitRabbitMQPackageName = "MassTransit.RabbitMQ";

        [IntentIgnore]
        public NugetPackages(IApplicationSettingsProvider applicationSettingsProvider)
        {
            _applicationSettingsProvider = applicationSettingsProvider;
        }

        public void RegisterPackages()
        {
            //IntentIgnore
            if (_applicationSettingsProvider.GetMassTransitMessageBusSettings().UsePreCommercialVersion())
            {
                RegisterPrecommercialPackages();
                return;
            }
            NugetRegistry.Register(MassTransitPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("MassTransit.Abstractions", "9.3.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "11.0.0"),
                        ( >= 10, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("MassTransit.Abstractions", "9.3.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.15"),
                        ( >= 9, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("MassTransit.Abstractions", "9.2.6")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "9.0.0"),
                        ( >= 8, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("MassTransit.Abstractions", "9.2.6")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "8.0.0"),
                        ( >= 2, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("MassTransit.Abstractions", "9.3.0")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.15")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "10.0.15")
                            .WithNugetDependency("System.Memory", "4.6.3")
                            .WithNugetDependency("System.Reflection.Emit", "4.7.0")
                            .WithNugetDependency("System.Reflection.Emit.Lightweight", "4.7.0")
                            .WithNugetDependency("System.Text.Json", "10.0.15")
                            .WithNugetDependency("System.Threading.Channels", "10.0.15")
                            .WithNugetDependency("System.Threading.Tasks.Extensions", "4.6.3"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitPackageName}'"),
                    }
                );
            NugetRegistry.Register(MassTransitAbstractionsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("9.3.0"),
                        ( >= 10, >= 0) => new PackageVersion("9.3.0"),
                        ( >= 9, >= 0) => new PackageVersion("9.2.6"),
                        ( >= 8, >= 0) => new PackageVersion("9.2.6"),
                        ( >= 2, >= 0) => new PackageVersion("9.3.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitAbstractionsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MassTransitAmazonSQSPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.1.0.1")
                            .WithNugetDependency("AWSSDK.SQS", "4.1.0.1")
                            .WithNugetDependency("MassTransit", "9.3.0"),
                        ( >= 10, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.1.0.1")
                            .WithNugetDependency("AWSSDK.SQS", "4.1.0.1")
                            .WithNugetDependency("MassTransit", "9.3.0"),
                        ( >= 9, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.0.100.25")
                            .WithNugetDependency("AWSSDK.SQS", "4.0.100.25")
                            .WithNugetDependency("MassTransit", "9.2.6"),
                        ( >= 8, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.0.100.25")
                            .WithNugetDependency("AWSSDK.SQS", "4.0.100.25")
                            .WithNugetDependency("MassTransit", "9.2.6"),
                        ( >= 2, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.1.0.1")
                            .WithNugetDependency("AWSSDK.SQS", "4.1.0.1")
                            .WithNugetDependency("MassTransit", "9.3.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitAmazonSQSPackageName}'"),
                    }
                );
            NugetRegistry.Register(MassTransitAzureServiceBusCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("Azure.Identity", "1.21.0")
                            .WithNugetDependency("Azure.Messaging.ServiceBus", "7.21.0")
                            .WithNugetDependency("MassTransit", "9.3.0"),
                        ( >= 10, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("Azure.Identity", "1.21.0")
                            .WithNugetDependency("Azure.Messaging.ServiceBus", "7.21.0")
                            .WithNugetDependency("MassTransit", "9.3.0"),
                        ( >= 9, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("Azure.Identity", "1.21.0")
                            .WithNugetDependency("Azure.Messaging.ServiceBus", "7.21.0")
                            .WithNugetDependency("MassTransit", "9.2.6"),
                        ( >= 8, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("Azure.Identity", "1.21.0")
                            .WithNugetDependency("Azure.Messaging.ServiceBus", "7.21.0")
                            .WithNugetDependency("MassTransit", "9.2.6"),
                        ( >= 2, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("Azure.Identity", "1.21.0")
                            .WithNugetDependency("Azure.Messaging.ServiceBus", "7.21.0")
                            .WithNugetDependency("MassTransit", "9.3.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitAzureServiceBusCorePackageName}'"),
                    }
                );
            NugetRegistry.Register(MassTransitEntityFrameworkCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("MassTransit", "9.3.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "11.0.0"),
                        ( >= 10, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("MassTransit", "9.3.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "10.0.15")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "10.0.15"),
                        ( >= 9, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("MassTransit", "9.2.6")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "9.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.1"),
                        ( >= 8, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("MassTransit", "9.2.6")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "9.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.1"),
                        ( >= 6, >= 0) => new PackageVersion("8.3.1")
                            .WithNugetDependency("MassTransit", "8.3.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "6.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("8.3.1")
                            .WithNugetDependency("MassTransit", "8.3.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "3.1.18"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitEntityFrameworkCorePackageName}'"),
                    }
                );
            NugetRegistry.Register(MassTransitRabbitMQPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("MassTransit", "9.3.0")
                            .WithNugetDependency("RabbitMQ.Client", "7.2.2"),
                        ( >= 10, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("MassTransit", "9.3.0")
                            .WithNugetDependency("RabbitMQ.Client", "7.2.2"),
                        ( >= 9, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("MassTransit", "9.2.6")
                            .WithNugetDependency("RabbitMQ.Client", "7.2.2"),
                        ( >= 8, >= 0) => new PackageVersion("9.2.6")
                            .WithNugetDependency("MassTransit", "9.2.6")
                            .WithNugetDependency("RabbitMQ.Client", "7.2.2"),
                        ( >= 2, >= 0) => new PackageVersion("9.3.0")
                            .WithNugetDependency("MassTransit", "9.3.0")
                            .WithNugetDependency("RabbitMQ.Client", "7.2.2"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitRabbitMQPackageName}'"),
                    }
                );
        }

        [IntentIgnore]
        public void RegisterPrecommercialPackages()
        {
            NugetRegistry.Register(MassTransitPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                {
                    ( >= 10, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit.Abstractions", "8.5.7")
                        .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "10.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "10.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Options", "10.0.0"),
                    ( >= 9, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit.Abstractions", "8.5.7")
                        .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "9.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "9.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "9.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "9.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Options", "9.0.0"),
                    ( >= 8, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit.Abstractions", "8.5.7")
                        .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Options", "8.0.0"),
                    ( >= 2, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit.Abstractions", "8.5.7")
                        .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "8.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Options", "8.0.0")
                        .WithNugetDependency("System.Diagnostics.DiagnosticSource", "8.0.1")
                        .WithNugetDependency("System.Memory", "4.6.3")
                        .WithNugetDependency("System.Reflection.Emit", "4.7.0")
                        .WithNugetDependency("System.Reflection.Emit.Lightweight", "4.7.0")
                        .WithNugetDependency("System.Text.Json", "8.0.6")
                        .WithNugetDependency("System.Threading.Channels", "8.0.0")
                        .WithNugetDependency("System.Threading.Tasks.Extensions", "4.6.3"),
                    _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitPackageName}'"),
                }
                );
            NugetRegistry.Register(MassTransitAbstractionsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                {
                    ( >= 10, >= 0) => new PackageVersion("8.5.7", true),
                    ( >= 9, >= 0) => new PackageVersion("8.5.7", true),
                    ( >= 8, >= 0) => new PackageVersion("8.5.7", true),
                    ( >= 2, >= 0) => new PackageVersion("8.5.7"),
                    _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitAbstractionsPackageName}'"),
                }
                );
            NugetRegistry.Register(MassTransitAmazonSQSPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                {
                    ( >= 10, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("AWSSDK.SQS", "4.0.1.5")
                        .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.0.1.3"),
                    ( >= 9, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.0.1.3")
                        .WithNugetDependency("AWSSDK.SQS", "4.0.1.5")
                        .WithNugetDependency("MassTransit", "8.5.7"),
                    ( >= 8, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.0.1.3")
                        .WithNugetDependency("AWSSDK.SQS", "4.0.1.5")
                        .WithNugetDependency("MassTransit", "8.5.7"),
                    ( >= 2, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("AWSSDK.SimpleNotificationService", "4.0.1.3")
                        .WithNugetDependency("AWSSDK.SQS", "4.0.1.5")
                        .WithNugetDependency("MassTransit", "8.5.7"),
                    _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitAmazonSQSPackageName}'"),
                }
                );
            NugetRegistry.Register(MassTransitAzureServiceBusCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                {
                    ( >= 10, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("Azure.Identity", "1.17.1")
                        .WithNugetDependency("Azure.Messaging.ServiceBus", "7.20.1"),
                    ( >= 9, >= 0) => new PackageVersion("8.5.7")
                        .WithNugetDependency("Azure.Identity", "1.17.1")
                        .WithNugetDependency("Azure.Messaging.ServiceBus", "7.20.1")
                        .WithNugetDependency("MassTransit", "8.5.7"),
                    ( >= 8, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("Azure.Identity", "1.17.1")
                        .WithNugetDependency("Azure.Messaging.ServiceBus", "7.20.1")
                        .WithNugetDependency("MassTransit", "8.5.7"),
                    ( >= 2, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("Azure.Identity", "1.17.1")
                        .WithNugetDependency("Azure.Messaging.ServiceBus", "7.20.1")
                        .WithNugetDependency("MassTransit", "8.5.7"),
                    _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitAzureServiceBusCorePackageName}'"),
                }
                );
            NugetRegistry.Register(MassTransitEntityFrameworkCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                {
                    ( >= 10, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "10.0.0")
                        .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "10.0.0"),
                    ( >= 9, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "9.0.1")
                        .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.1"),
                    ( >= 8, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "9.0.1")
                        .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.1"),
                    ( >= 6, >= 0) => new PackageVersion("8.3.1", true)
                        .WithNugetDependency("MassTransit", "8.3.1")
                        .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "6.0.1"),
                    ( >= 2, >= 0) => new PackageVersion("8.3.1", true)
                        .WithNugetDependency("MassTransit", "8.3.1")
                        .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "3.1.18"),
                    _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitEntityFrameworkCorePackageName}'"),
                }
                );
            NugetRegistry.Register(MassTransitRabbitMQPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                {
                    ( >= 10, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("RabbitMQ.Client", "7.2.0"),
                    ( >= 9, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("RabbitMQ.Client", "7.2.0"),
                    ( >= 8, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("RabbitMQ.Client", "7.2.0"),
                    ( >= 2, >= 0) => new PackageVersion("8.5.7", true)
                        .WithNugetDependency("MassTransit", "8.5.7")
                        .WithNugetDependency("RabbitMQ.Client", "7.2.0"),
                    _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MassTransitRabbitMQPackageName}'"),
                }
                );
        }

        public static NugetPackageInfo MassTransit(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MassTransitPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MassTransitAbstractions(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MassTransitAbstractionsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MassTransitRabbitMQ(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MassTransitRabbitMQPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MassTransitAzureServiceBusCore(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MassTransitAzureServiceBusCorePackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MassTransitAmazonSQS(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MassTransitAmazonSQSPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MassTransitEntityFrameworkCore(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MassTransitEntityFrameworkCorePackageName, outputTarget.GetMaxNetAppVersion());
    }
}
