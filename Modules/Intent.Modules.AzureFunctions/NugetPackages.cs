using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.AzureFunctions
{
    public class NugetPackages : INugetPackages
    {
        public const string AutoMapperPackageName = "AutoMapper";
        public const string AzureMessagingEventHubsPackageName = "Azure.Messaging.EventHubs";
        public const string MediatRPackageName = "MediatR";
        public const string MicrosoftApplicationInsightsWorkerServicePackageName = "Microsoft.ApplicationInsights.WorkerService";
        public const string MicrosoftAzureFunctionsExtensionsPackageName = "Microsoft.Azure.Functions.Extensions";
        public const string MicrosoftAzureFunctionsWorkerPackageName = "Microsoft.Azure.Functions.Worker";
        public const string MicrosoftAzureFunctionsWorkerApplicationInsightsPackageName = "Microsoft.Azure.Functions.Worker.ApplicationInsights";
        public const string MicrosoftAzureFunctionsWorkerExtensionsCosmosDBPackageName = "Microsoft.Azure.Functions.Worker.Extensions.CosmosDB";
        public const string MicrosoftAzureFunctionsWorkerExtensionsEventHubsPackageName = "Microsoft.Azure.Functions.Worker.Extensions.EventHubs";
        public const string MicrosoftAzureFunctionsWorkerExtensionsHttpPackageName = "Microsoft.Azure.Functions.Worker.Extensions.Http";
        public const string MicrosoftAzureFunctionsWorkerExtensionsHttpAspNetCorePackageName = "Microsoft.Azure.Functions.Worker.Extensions.Http.AspNetCore";
        public const string MicrosoftAzureFunctionsWorkerExtensionsRabbitMQPackageName = "Microsoft.Azure.Functions.Worker.Extensions.RabbitMQ";
        public const string MicrosoftAzureFunctionsWorkerExtensionsServiceBusPackageName = "Microsoft.Azure.Functions.Worker.Extensions.ServiceBus";
        public const string MicrosoftAzureFunctionsWorkerExtensionsStorageQueuesPackageName = "Microsoft.Azure.Functions.Worker.Extensions.Storage.Queues";
        public const string MicrosoftAzureFunctionsWorkerExtensionsTimerPackageName = "Microsoft.Azure.Functions.Worker.Extensions.Timer";
        public const string MicrosoftAzureFunctionsWorkerSdkPackageName = "Microsoft.Azure.Functions.Worker.Sdk";
        public const string MicrosoftAzureServiceBusPackageName = "Microsoft.Azure.ServiceBus";
        public const string MicrosoftAzureWebJobsExtensionsCosmosDBPackageName = "Microsoft.Azure.WebJobs.Extensions.CosmosDB";
        public const string MicrosoftAzureWebJobsExtensionsEventHubsPackageName = "Microsoft.Azure.WebJobs.Extensions.EventHubs";
        public const string MicrosoftAzureWebJobsExtensionsRabbitMQPackageName = "Microsoft.Azure.WebJobs.Extensions.RabbitMQ";
        public const string MicrosoftAzureWebJobsExtensionsServiceBusPackageName = "Microsoft.Azure.WebJobs.Extensions.ServiceBus";
        public const string MicrosoftAzureWebJobsExtensionsStorageQueuesPackageName = "Microsoft.Azure.WebJobs.Extensions.Storage.Queues";
        public const string MicrosoftEntityFrameworkCorePackageName = "Microsoft.EntityFrameworkCore";
        public const string MicrosoftEntityFrameworkCoreCosmosPackageName = "Microsoft.EntityFrameworkCore.Cosmos";
        public const string MicrosoftEntityFrameworkCoreDesignPackageName = "Microsoft.EntityFrameworkCore.Design";
        public const string MicrosoftEntityFrameworkCoreInMemoryPackageName = "Microsoft.EntityFrameworkCore.InMemory";
        public const string MicrosoftEntityFrameworkCoreProxiesPackageName = "Microsoft.EntityFrameworkCore.Proxies";
        public const string MicrosoftEntityFrameworkCoreSqlServerPackageName = "Microsoft.EntityFrameworkCore.SqlServer";
        public const string MicrosoftEntityFrameworkCoreToolsPackageName = "Microsoft.EntityFrameworkCore.Tools";
        public const string MicrosoftExtensionsConfigurationAbstractionsPackageName = "Microsoft.Extensions.Configuration.Abstractions";
        public const string MicrosoftExtensionsConfigurationBinderPackageName = "Microsoft.Extensions.Configuration.Binder";
        public const string MicrosoftExtensionsConfigurationEnvironmentVariablesPackageName = "Microsoft.Extensions.Configuration.EnvironmentVariables";
        public const string MicrosoftExtensionsConfigurationFileExtensionsPackageName = "Microsoft.Extensions.Configuration.FileExtensions";
        public const string MicrosoftExtensionsConfigurationJsonPackageName = "Microsoft.Extensions.Configuration.Json";
        public const string MicrosoftExtensionsConfigurationUserSecretsPackageName = "Microsoft.Extensions.Configuration.UserSecrets";
        public const string MicrosoftExtensionsDependencyInjectionPackageName = "Microsoft.Extensions.DependencyInjection";
        public const string MicrosoftExtensionsHttpPackageName = "Microsoft.Extensions.Http";
        public const string MicrosoftExtensionsLoggingPackageName = "Microsoft.Extensions.Logging";
        public const string MicrosoftNETSdkFunctionsPackageName = "Microsoft.NET.Sdk.Functions";
        public const string RabbitMQClientPackageName = "RabbitMQ.Client";

        public void RegisterPackages()
        {
            NugetRegistry.Register(AutoMapperPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("17.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        ( >= 10, >= 0) => new PackageVersion("17.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        ( >= 9, >= 0) => new PackageVersion("16.3.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        ( >= 8, >= 0) => new PackageVersion("16.3.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        ( >= 6, >= 0) => new PackageVersion("13.0.1", locked: true),
                        ( >= 2, >= 0) => new PackageVersion("17.0.0")
                            .WithNugetDependency("Microsoft.Bcl.HashCode", "6.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0")
                            .WithNugetDependency("System.Reflection.Emit", "4.7.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{AutoMapperPackageName}'"),
                    }
                );
            NugetRegistry.Register(AzureMessagingEventHubsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("5.12.1", locked: true)
                            .WithNugetDependency("Azure.Core", "1.44.1")
                            .WithNugetDependency("Azure.Core.Amqp", "1.3.1")
                            .WithNugetDependency("Microsoft.Azure.Amqp", "2.6.9")
                            .WithNugetDependency("System.Reflection.TypeExtensions", "4.7.0")
                            .WithNugetDependency("System.Threading.Channels", "6.0.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{AzureMessagingEventHubsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MediatRPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("15.0.0")
                            .WithNugetDependency("MediatR.Contracts", "2.0.1")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        ( >= 10, >= 0) => new PackageVersion("15.0.0")
                            .WithNugetDependency("MediatR.Contracts", "2.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        ( >= 9, >= 0) => new PackageVersion("14.3.0")
                            .WithNugetDependency("MediatR.Contracts", "2.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        ( >= 8, >= 0) => new PackageVersion("14.3.0")
                            .WithNugetDependency("MediatR.Contracts", "2.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        ( >= 6, >= 0) => new PackageVersion("12.1.1", locked: true)
                            .WithNugetDependency("MediatR.Contracts", "2.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "6.0.0"),
                        ( >= 2, >= 0) => new PackageVersion("15.0.0")
                            .WithNugetDependency("MediatR.Contracts", "2.0.1")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "8.14.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MediatRPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftApplicationInsightsWorkerServicePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("3.2.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights", "3.2.0")
                            .WithNugetDependency("OpenTelemetry.Extensions.Hosting", "1.19.1")
                            .WithNugetDependency("OpenTelemetry.Instrumentation.Http", "1.19.0")
                            .WithNugetDependency("OpenTelemetry.Instrumentation.SqlClient", "1.19.0"),
                        ( >= 9, >= 0) => new PackageVersion("3.2.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights", "3.2.0")
                            .WithNugetDependency("OpenTelemetry.Extensions.Hosting", "1.19.1")
                            .WithNugetDependency("OpenTelemetry.Instrumentation.Http", "1.19.0")
                            .WithNugetDependency("OpenTelemetry.Instrumentation.SqlClient", "1.19.0"),
                        ( >= 8, >= 0) => new PackageVersion("3.2.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights", "3.2.0")
                            .WithNugetDependency("OpenTelemetry.Extensions.Hosting", "1.19.1")
                            .WithNugetDependency("OpenTelemetry.Instrumentation.Http", "1.19.0")
                            .WithNugetDependency("OpenTelemetry.Instrumentation.SqlClient", "1.19.0"),
                        ( >= 2, >= 0) => new PackageVersion("2.23.0", locked: true)
                            .WithNugetDependency("Microsoft.ApplicationInsights", "2.23.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights.DependencyCollector", "2.23.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights.EventCounterCollector", "2.23.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights.PerfCounterCollector", "2.23.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights.WindowsServer", "2.23.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights.WindowsServer.TelemetryChannel", "2.23.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "2.1.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.ApplicationInsights", "2.23.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftApplicationInsightsWorkerServicePackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsExtensionsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("1.1.0", locked: true),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsExtensionsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Grpc", "2.52.0"),
                        ( >= 9, >= 0) => new PackageVersion("2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Grpc", "2.52.0"),
                        ( >= 8, >= 0) => new PackageVersion("2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Grpc", "2.52.0"),
                        ( >= 7, >= 0) => new PackageVersion("2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Grpc", "2.52.0"),
                        ( >= 6, >= 0) => new PackageVersion("2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Grpc", "2.52.0"),
                        ( >= 2, >= 0) => new PackageVersion("2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "2.52.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Grpc", "2.52.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerApplicationInsightsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("2.51.0")
                            .WithNugetDependency("Azure.Identity", "1.17.0")
                            .WithNugetDependency("Microsoft.ApplicationInsights.PerfCounterCollector", "2.23.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "2.52.0")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "10.0.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerApplicationInsightsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerExtensionsCosmosDBPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("4.16.1")
                            .WithNugetDependency("Microsoft.Azure.Cosmos", "3.60.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "1.19.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0")
                            .WithNugetDependency("Microsoft.Extensions.Azure", "1.12.0")
                            .WithNugetDependency("Newtonsoft.Json", "13.0.3"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerExtensionsCosmosDBPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerExtensionsEventHubsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("6.5.0")
                            .WithNugetDependency("Azure.Messaging.EventHubs", "5.11.5")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "1.19.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0")
                            .WithNugetDependency("Microsoft.Extensions.Azure", "1.12.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerExtensionsEventHubsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerExtensionsHttpPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("3.3.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "1.19.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerExtensionsHttpPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerExtensionsHttpAspNetCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 8, >= 0) => new PackageVersion("2.1.1")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker", "2.1.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Http", "3.3.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Http.AspNetCore.Analyzers", "1.0.4"),
                        ( >= 6, >= 0) => new PackageVersion("2.1.1")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker", "2.1.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Http", "3.3.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Http.AspNetCore.Analyzers", "1.0.4"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerExtensionsHttpAspNetCorePackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerExtensionsRabbitMQPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("2.1.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerExtensionsRabbitMQPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerExtensionsServiceBusPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("5.24.0")
                            .WithNugetDependency("Azure.Identity", "1.16.0")
                            .WithNugetDependency("Azure.Messaging.ServiceBus", "7.20.1")
                            .WithNugetDependency("Google.Protobuf", "3.32.1")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Rpc", "1.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Azure", "1.13.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerExtensionsServiceBusPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerExtensionsStorageQueuesPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("5.5.6")
                            .WithNugetDependency("Azure.Storage.Queues", "12.21.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "1.20.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerExtensionsStorageQueuesPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerExtensionsTimerPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("4.3.1")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Core", "1.18.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Extensions.Abstractions", "1.3.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerExtensionsTimerPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureFunctionsWorkerSdkPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 2, >= 0) => new PackageVersion("2.1.0")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Sdk.Analyzers", "1.2.2")
                            .WithNugetDependency("Microsoft.Azure.Functions.Worker.Sdk.Generators", "1.4.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureFunctionsWorkerSdkPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureServiceBusPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("5.2.0", locked: true),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureServiceBusPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureWebJobsExtensionsCosmosDBPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("4.9.0", locked: true)
                            .WithNugetDependency("Microsoft.Azure.Core.NewtonsoftJson", "2.0.0")
                            .WithNugetDependency("Microsoft.Azure.Cosmos", "3.44.1")
                            .WithNugetDependency("Microsoft.Azure.WebJobs", "3.0.41")
                            .WithNugetDependency("Microsoft.CSharp", "4.7.0")
                            .WithNugetDependency("Microsoft.Extensions.Azure", "1.7.5"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureWebJobsExtensionsCosmosDBPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureWebJobsExtensionsEventHubsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("5.5.0", locked: true)
                            .WithNugetDependency("Azure.Messaging.EventHubs", "5.9.2")
                            .WithNugetDependency("Azure.Storage.Blobs", "12.16.0")
                            .WithNugetDependency("Microsoft.Azure.WebJobs", "3.0.37")
                            .WithNugetDependency("Microsoft.Extensions.Azure", "1.6.3"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureWebJobsExtensionsEventHubsPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureWebJobsExtensionsRabbitMQPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("2.1.0", locked: true)
                            .WithNugetDependency("Microsoft.Azure.WebJobs", "3.0.41")
                            .WithNugetDependency("Newtonsoft.Json", "13.0.1")
                            .WithNugetDependency("RabbitMQ.Client", "6.8.1")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "8.0.1")
                            .WithNugetDependency("System.Json", "4.8.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureWebJobsExtensionsRabbitMQPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureWebJobsExtensionsServiceBusPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("5.16.6", locked: true)
                            .WithNugetDependency("Azure.Messaging.ServiceBus", "7.19.0")
                            .WithNugetDependency("Google.Protobuf", "3.24.3")
                            .WithNugetDependency("Microsoft.Azure.WebJobs", "3.0.37")
                            .WithNugetDependency("Microsoft.Azure.WebJobs.Extensions.Rpc", "3.0.37")
                            .WithNugetDependency("Microsoft.Extensions.Azure", "1.8.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureWebJobsExtensionsServiceBusPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftAzureWebJobsExtensionsStorageQueuesPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("5.3.3", locked: true)
                            .WithNugetDependency("Azure.Storage.Queues", "12.19.1")
                            .WithNugetDependency("Microsoft.Azure.WebJobs", "3.0.37")
                            .WithNugetDependency("Microsoft.Extensions.Azure", "1.7.6"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftAzureWebJobsExtensionsStorageQueuesPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftEntityFrameworkCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Analyzers", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Analyzers", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Abstractions", "9.0.23")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Analyzers", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "9.0.23"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36", locked: true)
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Abstractions", "6.0.36")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Analyzers", "6.0.36")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "6.0.3")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "6.0.2")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "6.0.1")
                            .WithNugetDependency("System.Collections.Immutable", "6.0.1")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "6.0.2"),
                        ( >= 2, >= 1) => new PackageVersion("5.0.17")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Abstractions", "5.0.17")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Analyzers", "5.0.17")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "5.0.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "5.0.2")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "5.0.0")
                            .WithNugetDependency("System.Collections.Immutable", "5.0.0")
                            .WithNugetDependency("System.ComponentModel.Annotations", "5.0.0")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "5.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("3.1.32")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "1.1.1")
                            .WithNugetDependency("Microsoft.Bcl.HashCode", "1.1.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Abstractions", "3.1.32")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Analyzers", "3.1.32")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "3.1.32")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection", "3.1.32")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "3.1.32")
                            .WithNugetDependency("System.Collections.Immutable", "1.7.1")
                            .WithNugetDependency("System.ComponentModel.Annotations", "4.7.0")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "4.7.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftEntityFrameworkCorePackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftEntityFrameworkCoreCosmosPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Azure.Cosmos", "3.64.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("Newtonsoft.Json", "13.0.4"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Azure.Cosmos", "3.64.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16")
                            .WithNugetDependency("Newtonsoft.Json", "13.0.4"),
                        ( >= 8, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Microsoft.Azure.Cosmos", "3.63.2")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "9.0.23")
                            .WithNugetDependency("Newtonsoft.Json", "13.0.4")
                            .WithNugetDependency("System.Text.Json", "9.0.23"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36", locked: true)
                            .WithNugetDependency("Microsoft.Azure.Cosmos", "3.29.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "6.0.36")
                            .WithNugetDependency("System.Net.Http", "4.3.4")
                            .WithNugetDependency("System.Text.RegularExpressions", "4.3.1"),
                        ( >= 2, >= 1) => new PackageVersion("5.0.17")
                            .WithNugetDependency("Microsoft.Azure.Cosmos", "3.12.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "5.0.17"),
                        ( >= 2, >= 0) => new PackageVersion("3.1.32")
                            .WithNugetDependency("Microsoft.Azure.Cosmos", "3.3.3")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "3.1.32"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftEntityFrameworkCoreCosmosPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftEntityFrameworkCoreDesignPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Humanizer.Core", "3.0.10")
                            .WithNugetDependency("Microsoft.Build.Framework", "18.9.6")
                            .WithNugetDependency("Microsoft.CodeAnalysis.CSharp", "5.9.0")
                            .WithNugetDependency("Microsoft.CodeAnalysis.CSharp.Workspaces", "5.9.0")
                            .WithNugetDependency("Microsoft.CodeAnalysis.Workspaces.MSBuild", "5.9.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyModel", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("Mono.TextTemplating", "3.0.0"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Humanizer.Core", "2.14.1")
                            .WithNugetDependency("Microsoft.Build.Framework", "18.0.2")
                            .WithNugetDependency("Microsoft.CodeAnalysis.CSharp", "5.0.0")
                            .WithNugetDependency("Microsoft.CodeAnalysis.CSharp.Workspaces", "5.0.0")
                            .WithNugetDependency("Microsoft.CodeAnalysis.Workspaces.MSBuild", "5.0.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyModel", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16")
                            .WithNugetDependency("Mono.TextTemplating", "3.0.0")
                            .WithNugetDependency("Newtonsoft.Json", "13.0.4"),
                        ( >= 8, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Humanizer.Core", "2.14.1")
                            .WithNugetDependency("Microsoft.Build.Framework", "17.8.43")
                            .WithNugetDependency("Microsoft.Build.Locator", "1.7.8")
                            .WithNugetDependency("Microsoft.CodeAnalysis.CSharp", "4.8.0")
                            .WithNugetDependency("Microsoft.CodeAnalysis.CSharp.Workspaces", "4.8.0")
                            .WithNugetDependency("Microsoft.CodeAnalysis.Workspaces.MSBuild", "4.8.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.DependencyModel", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "9.0.23")
                            .WithNugetDependency("Mono.TextTemplating", "3.0.0")
                            .WithNugetDependency("System.Text.Json", "9.0.23"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36", locked: true)
                            .WithNugetDependency("Humanizer.Core", "2.8.26")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "6.0.36"),
                        ( >= 2, >= 1) => new PackageVersion("5.0.17")
                            .WithNugetDependency("Humanizer.Core", "2.8.26")
                            .WithNugetDependency("Microsoft.CSharp", "4.7.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "5.0.17"),
                        ( >= 2, >= 0) => new PackageVersion("3.1.32")
                            .WithNugetDependency("Microsoft.CSharp", "4.7.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "3.1.32"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftEntityFrameworkCoreDesignPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftEntityFrameworkCoreInMemoryPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "9.0.23"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36", locked: true)
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "6.0.36"),
                        ( >= 2, >= 1) => new PackageVersion("5.0.17")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "5.0.17"),
                        ( >= 2, >= 0) => new PackageVersion("3.1.32")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "3.1.32"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftEntityFrameworkCoreInMemoryPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftEntityFrameworkCoreProxiesPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Castle.Core", "5.2.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Castle.Core", "5.2.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Castle.Core", "5.2.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "9.0.23"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36", locked: true)
                            .WithNugetDependency("Castle.Core", "4.4.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "6.0.36"),
                        ( >= 2, >= 1) => new PackageVersion("5.0.17")
                            .WithNugetDependency("Castle.Core", "4.4.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "5.0.17"),
                        ( >= 2, >= 0) => new PackageVersion("3.1.32")
                            .WithNugetDependency("Castle.Core", "4.4.0")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore", "3.1.32"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftEntityFrameworkCoreProxiesPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftEntityFrameworkCoreSqlServerPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Data.SqlClient", "7.1.2")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("System.Security.Cryptography.Pkcs", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Data.SqlClient", "6.1.8")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16")
                            .WithNugetDependency("System.Security.Cryptography.Pkcs", "10.0.13"),
                        ( >= 8, >= 0) => new PackageVersion("9.0.23")
                            .WithNugetDependency("Microsoft.Data.SqlClient", "5.1.9")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Caching.Memory", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "9.0.23")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "9.0.23")
                            .WithNugetDependency("System.Text.Json", "9.0.23"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36", locked: true)
                            .WithNugetDependency("Microsoft.Data.SqlClient", "2.1.7")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "6.0.36")
                            .WithNugetDependency("Microsoft.IdentityModel.JsonWebTokens", "6.36.0")
                            .WithNugetDependency("Microsoft.IdentityModel.Protocols.OpenIdConnect", "6.36.0")
                            .WithNugetDependency("System.Drawing.Common", "4.7.3"),
                        ( >= 2, >= 1) => new PackageVersion("5.0.17")
                            .WithNugetDependency("Microsoft.Data.SqlClient", "2.0.1")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "5.0.17"),
                        ( >= 2, >= 0) => new PackageVersion("3.1.32")
                            .WithNugetDependency("Microsoft.Data.SqlClient", "1.1.3")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Relational", "3.1.32"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftEntityFrameworkCoreSqlServerPackageName}'"),
                    }
                );
            NugetRegistry.Register(MicrosoftEntityFrameworkCoreToolsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Design", "10.0.16"),
                        ( >= 9, >= 0) => new PackageVersion("9.0.23", locked: true)
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Design", "9.0.23"),
                        ( >= 8, >= 0) => new PackageVersion("8.0.34", locked: true)
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Design", "8.0.34"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.36", locked: true)
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Design", "6.0.36"),
                        ( >= 2, >= 0) => new PackageVersion("5.0.17")
                            .WithNugetDependency("Microsoft.EntityFrameworkCore.Design", "5.0.17"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftEntityFrameworkCoreToolsPackageName}'"),
                    }
                );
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
                        ( >= 6, >= 0) => new PackageVersion("6.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "6.0.1"),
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
                        ( >= 6, >= 0) => new PackageVersion("6.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "6.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsConfigurationBinderPackageName}'"),
                    }
                );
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
                        ( >= 6, >= 0) => new PackageVersion("6.0.2", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "6.0.2")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "6.0.1"),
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
                        ( >= 6, >= 0) => new PackageVersion("6.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "6.0.2")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "6.0.1"),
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
                        ( >= 6, >= 0) => new PackageVersion("6.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration", "6.0.2")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.FileExtensions", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "6.0.1")
                            .WithNugetDependency("System.Text.Json", "6.0.11"),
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
                        ( >= 6, >= 0) => new PackageVersion("6.0.2", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "6.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Json", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.FileProviders.Physical", "11.0.1"),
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
            NugetRegistry.Register(MicrosoftExtensionsHttpPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Options", "11.0.1"),
                        ( >= 9, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.16"),
                        ( >= 8, >= 0) => new PackageVersion("10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.16")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.16"),
                        ( >= 6, >= 0) => new PackageVersion("6.0.1", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "6.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "6.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "6.0.4")
                            .WithNugetDependency("Microsoft.Extensions.Options", "6.0.1"),
                        ( >= 2, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Configuration.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.Options", "11.0.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftExtensionsHttpPackageName}'"),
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
            NugetRegistry.Register(MicrosoftNETSdkFunctionsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 6, >= 0) => new PackageVersion("4.6.0", locked: true)
                            .WithNugetDependency("Microsoft.Azure.Functions.Analyzers", "1.0.0")
                            .WithNugetDependency("Microsoft.Azure.WebJobs", "3.0.32")
                            .WithNugetDependency("Microsoft.Azure.WebJobs.Extensions", "3.0.6")
                            .WithNugetDependency("Microsoft.Azure.WebJobs.Extensions.Http", "3.2.0")
                            .WithNugetDependency("Microsoft.Azure.WebJobs.Script.ExtensionsMetadataGenerator", "4.0.1")
                            .WithNugetDependency("Newtonsoft.Json", "13.0.1")
                            .WithNugetDependency("System.Net.Http", "4.3.4")
                            .WithNugetDependency("System.Text.Encodings.Web", "4.7.2")
                            .WithNugetDependency("System.Text.RegularExpressions", "4.3.1"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{MicrosoftNETSdkFunctionsPackageName}'"),
                    }
                );
            NugetRegistry.Register(RabbitMQClientPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 8, >= 0) => new PackageVersion("7.3.1")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "9.0.4")
                            .WithNugetDependency("System.IO.Pipelines", "8.0.0")
                            .WithNugetDependency("System.Threading.RateLimiting", "8.0.0"),
                        ( >= 2, >= 0) => new PackageVersion("7.3.1")
                            .WithNugetDependency("Microsoft.Bcl.AsyncInterfaces", "8.0.0")
                            .WithNugetDependency("System.Diagnostics.DiagnosticSource", "9.0.4")
                            .WithNugetDependency("System.IO.Pipelines", "8.0.0")
                            .WithNugetDependency("System.Memory", "4.5.5")
                            .WithNugetDependency("System.Threading.Channels", "8.0.0")
                            .WithNugetDependency("System.Threading.RateLimiting", "8.0.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{RabbitMQClientPackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo AutoMapper(IOutputTarget outputTarget) => NugetRegistry.GetVersion(AutoMapperPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftNETSdkFunctions(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftNETSdkFunctionsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo RabbitMQClient(IOutputTarget outputTarget) => NugetRegistry.GetVersion(RabbitMQClientPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsHttp(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsHttpPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsLogging(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsLoggingPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsExtensions(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsExtensionsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorker(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerApplicationInsights(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerApplicationInsightsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerExtensionsCosmosDB(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerExtensionsCosmosDBPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerExtensionsEventHubs(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerExtensionsEventHubsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerExtensionsHttp(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerExtensionsHttpPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerExtensionsHttpAspNetCore(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerExtensionsHttpAspNetCorePackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerExtensionsRabbitMQ(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerExtensionsRabbitMQPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerExtensionsServiceBus(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerExtensionsServiceBusPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerExtensionsStorageQueues(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerExtensionsStorageQueuesPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureServiceBus(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureServiceBusPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureWebJobsExtensionsServiceBus(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureWebJobsExtensionsServiceBusPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureWebJobsExtensionsStorageQueues(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureWebJobsExtensionsStorageQueuesPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftEntityFrameworkCore(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftEntityFrameworkCorePackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftEntityFrameworkCoreCosmos(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftEntityFrameworkCoreCosmosPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftEntityFrameworkCoreDesign(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftEntityFrameworkCoreDesignPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftEntityFrameworkCoreInMemory(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftEntityFrameworkCoreInMemoryPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftEntityFrameworkCoreProxies(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftEntityFrameworkCoreProxiesPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftEntityFrameworkCoreSqlServer(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftEntityFrameworkCoreSqlServerPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftEntityFrameworkCoreTools(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftEntityFrameworkCoreToolsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationAbstractions(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationAbstractionsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationBinder(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationBinderPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationEnvironmentVariables(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationEnvironmentVariablesPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationFileExtensions(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationFileExtensionsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationJson(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationJsonPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsConfigurationUserSecrets(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsConfigurationUserSecretsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureWebJobsExtensionsEventHubs(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureWebJobsExtensionsEventHubsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerExtensionsTimer(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerExtensionsTimerPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureFunctionsWorkerSdk(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureFunctionsWorkerSdkPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo AzureMessagingEventHubs(IOutputTarget outputTarget) => NugetRegistry.GetVersion(AzureMessagingEventHubsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MediatR(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MediatRPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftApplicationInsightsWorkerService(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftApplicationInsightsWorkerServicePackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureWebJobsExtensionsCosmosDB(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureWebJobsExtensionsCosmosDBPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftAzureWebJobsExtensionsRabbitMQ(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftAzureWebJobsExtensionsRabbitMQPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MicrosoftExtensionsDependencyInjection(IOutputTarget outputTarget) => NugetRegistry.GetVersion(MicrosoftExtensionsDependencyInjectionPackageName, outputTarget.GetMaxNetAppVersion());
    }
}
