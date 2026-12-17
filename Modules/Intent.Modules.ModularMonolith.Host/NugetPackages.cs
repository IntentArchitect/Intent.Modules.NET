using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.ModularMonolith.Host
{
    public class NugetPackages : INugetPackages
    {
        [IntentIgnore] private readonly IApplicationSettingsProvider _applicationSettingsProvider;

        public const string FluentValidationPackageName = "FluentValidation";
        public const string MassTransitPackageName = "MassTransit";
        public const string SwashbuckleAspNetCorePackageName = "Swashbuckle.AspNetCore";

        [IntentIgnore]
        public NugetPackages(IApplicationSettingsProvider applicationSettingsProvider)
        {
            _applicationSettingsProvider = applicationSettingsProvider;
        }

        public void RegisterPackages()
        {
            NugetRegistry.Register(FluentValidationPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 8, >= 0) => new PackageVersion("12.2.0"),
                        ( >= 7, >= 0) => new PackageVersion("11.12.0"),
                        ( >= 6, >= 0) => new PackageVersion("11.12.0"),
                        ( >= 2, >= 1) => new PackageVersion("11.12.0"),
                        ( >= 2, >= 0) => new PackageVersion("11.12.0")
                            .WithNugetDependency("System.Threading.Tasks.Extensions", "4.5.4"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{FluentValidationPackageName}'"),
                    }
                );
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
            NugetRegistry.Register(SwashbuckleAspNetCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("11.0.1")
                            .WithNugetDependency("Microsoft.Extensions.ApiDescription.Server", "11.0.0")
                            .WithNugetDependency("Swashbuckle.AspNetCore.Swagger", "11.0.1")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "11.0.1")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerUI", "11.0.1"),
                        ( >= 10, >= 0) => new PackageVersion("10.2.3", locked: true)
                            .WithNugetDependency("Microsoft.Extensions.ApiDescription.Server", "10.0.0")
                            .WithNugetDependency("Swashbuckle.AspNetCore.Swagger", "10.2.3")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "10.2.3")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerUI", "10.2.3"),
                        ( >= 9, >= 0) => new PackageVersion("10.3.1")
                            .WithNugetDependency("Microsoft.Extensions.ApiDescription.Server", "9.0.0")
                            .WithNugetDependency("Swashbuckle.AspNetCore.Swagger", "10.3.1")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "10.3.1")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerUI", "10.3.1"),
                        ( >= 8, >= 0) => new PackageVersion("10.3.1")
                            .WithNugetDependency("Microsoft.Extensions.ApiDescription.Server", "8.0.0")
                            .WithNugetDependency("Swashbuckle.AspNetCore.Swagger", "10.3.1")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "10.3.1")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerUI", "10.3.1"),
                        ( >= 2, >= 0) => new PackageVersion("8.1.4")
                            .WithNugetDependency("Microsoft.Extensions.ApiDescription.Server", "6.0.5")
                            .WithNugetDependency("Swashbuckle.AspNetCore.Swagger", "8.1.4")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "8.1.4")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerUI", "8.1.4"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{SwashbuckleAspNetCorePackageName}'"),
                    }
                );

            // If MassTransit pre-commercial version is enabled, register those packages and return early
            //IntentIgnore
            if (_applicationSettingsProvider.GetSetting("b1c11f3f-63ce-4917-8ffb-b6c7698346c7", "979a65ec-d5f6-46bd-920a-348c49e712a0").Value == "true")
            {
                NugetRegistry.Register(MassTransitPackageName,
                    (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("8.5.7")
                            .WithNugetDependency("MassTransit.Abstractions", "8.5.7")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.0"),
                        ( >= 9, >= 0) => new PackageVersion("8.5.7")
                            .WithNugetDependency("MassTransit.Abstractions", "8.5.7")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "9.0.0"),
                        ( >= 8, >= 0) => new PackageVersion("8.5.7")
                            .WithNugetDependency("MassTransit.Abstractions", "8.5.7")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "8.0.0"),
                        ( >= 2, >= 0) => new PackageVersion("8.5.7")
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

                return;
            }

            NugetRegistry.Register(MassTransitPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("MassTransit.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "10.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "10.0.0"),
                        ( >= 9, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("MassTransit.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "9.0.0"),
                        ( >= 8, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("MassTransit.Abstractions", "9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.DependencyInjection.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Diagnostics.HealthChecks", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Hosting.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Logging.Abstractions", "8.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Options", "8.0.0"),
                        ( >= 2, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("MassTransit.Abstractions", "9.0.0")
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
            NugetRegistry.Register(SwashbuckleAspNetCorePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 9, >= 0) => new PackageVersion("10.1.4")
                            .WithNugetDependency("Microsoft.Extensions.ApiDescription.Server", "9.0.0")
                            .WithNugetDependency("Swashbuckle.AspNetCore.Swagger", "10.1.4")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "10.1.4")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerUI", "10.1.4"),
                        ( >= 8, >= 0) => new PackageVersion("10.1.4")
                            .WithNugetDependency("Microsoft.Extensions.ApiDescription.Server", "8.0.0")
                            .WithNugetDependency("Swashbuckle.AspNetCore.Swagger", "10.1.4")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "10.1.4")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerUI", "10.1.4"),
                        ( >= 6, >= 0) => new PackageVersion("6.5.0"),
                        ( >= 2, >= 0) => new PackageVersion("8.1.4")
                            .WithNugetDependency("Microsoft.Extensions.ApiDescription.Server", "6.0.5")
                            .WithNugetDependency("Swashbuckle.AspNetCore.Swagger", "8.1.4")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "8.1.4")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerUI", "8.1.4"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{SwashbuckleAspNetCorePackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo FluentValidation(IOutputTarget outputTarget) =>
            NugetRegistry.GetVersion(FluentValidationPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo MassTransit(IOutputTarget outputTarget) =>
            NugetRegistry.GetVersion(MassTransitPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo SwashbuckleAspNetCore(IOutputTarget outputTarget) =>
            NugetRegistry.GetVersion(SwashbuckleAspNetCorePackageName, outputTarget.GetMaxNetAppVersion());
    }
}