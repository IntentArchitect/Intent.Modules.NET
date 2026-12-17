using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.FastEndpoints
{
    public class NugetPackages : INugetPackages
    {
        public const string FastEndpointsPackageName = "FastEndpoints";
        public const string FastEndpointsAspVersioningPackageName = "FastEndpoints.AspVersioning";
        public const string FastEndpointsAttributesPackageName = "FastEndpoints.Attributes";
        public const string FastEndpointsSwaggerSwashbucklePackageName = "FastEndpoints.Swagger.Swashbuckle";

        public void RegisterPackages()
        {
            NugetRegistry.Register(FastEndpointsPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("FastEndpoints.Attributes", "9.0.0")
                            .WithNugetDependency("FastEndpoints.JobQueues", "9.0.0")
                            .WithNugetDependency("FastEndpoints.Messaging", "9.0.0")
                            .WithNugetDependency("FluentValidation", "12.2.0"),
                        ( >= 10, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("FastEndpoints.Attributes", "9.0.0")
                            .WithNugetDependency("FastEndpoints.JobQueues", "9.0.0")
                            .WithNugetDependency("FastEndpoints.Messaging", "9.0.0")
                            .WithNugetDependency("FluentValidation", "12.2.0"),
                        ( >= 9, >= 0) => new PackageVersion("8.3.0")
                            .WithNugetDependency("FastEndpoints.Attributes", "8.3.0")
                            .WithNugetDependency("FastEndpoints.JobQueues", "8.3.0")
                            .WithNugetDependency("FastEndpoints.Messaging", "8.3.0")
                            .WithNugetDependency("FluentValidation", "12.1.1"),
                        ( >= 8, >= 0) => new PackageVersion("8.3.0")
                            .WithNugetDependency("FastEndpoints.Attributes", "8.3.0")
                            .WithNugetDependency("FastEndpoints.JobQueues", "8.3.0")
                            .WithNugetDependency("FastEndpoints.Messaging", "8.3.0")
                            .WithNugetDependency("FluentValidation", "12.1.1"),
                        ( >= 7, >= 0) => new PackageVersion("5.35.0")
                            .WithNugetDependency("FastEndpoints.Attributes", "5.35.0")
                            .WithNugetDependency("FastEndpoints.Messaging.Core", "5.35.0")
                            .WithNugetDependency("FluentValidation", "11.11.0"),
                        ( >= 6, >= 0) => new PackageVersion("5.35.0")
                            .WithNugetDependency("FastEndpoints.Attributes", "5.35.0")
                            .WithNugetDependency("FastEndpoints.Messaging.Core", "5.35.0")
                            .WithNugetDependency("FluentValidation", "11.11.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{FastEndpointsPackageName}'"),
                    }
                );
            NugetRegistry.Register(FastEndpointsAspVersioningPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 10, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("Asp.Versioning.Http", "10.2.3")
                            .WithNugetDependency("Asp.Versioning.Mvc.ApiExplorer", "10.2.1")
                            .WithNugetDependency("Asp.Versioning.OpenApi", "10.2.3")
                            .WithNugetDependency("FastEndpoints", "9.0.0")
                            .WithNugetDependency("NSwag.Generation.AspNetCore", "14.7.1"),
                        ( >= 9, >= 0) => new PackageVersion("8.3.0")
                            .WithNugetDependency("Asp.Versioning.Http", "8.1.1")
                            .WithNugetDependency("Asp.Versioning.Mvc.ApiExplorer", "8.1.1")
                            .WithNugetDependency("FastEndpoints", "8.3.0")
                            .WithNugetDependency("NSwag.Generation.AspNetCore", "14.7.1"),
                        ( >= 8, >= 0) => new PackageVersion("8.3.0")
                            .WithNugetDependency("Asp.Versioning.Http", "8.1.1")
                            .WithNugetDependency("Asp.Versioning.Mvc.ApiExplorer", "8.1.1")
                            .WithNugetDependency("FastEndpoints", "8.3.0")
                            .WithNugetDependency("NSwag.Generation.AspNetCore", "14.7.1"),
                        ( >= 7, >= 0) => new PackageVersion("5.35.0")
                            .WithNugetDependency("Asp.Versioning.Http", "7.1.0")
                            .WithNugetDependency("Asp.Versioning.Mvc.ApiExplorer", "7.1.0")
                            .WithNugetDependency("FastEndpoints", "5.35.0")
                            .WithNugetDependency("NSwag.Generation.AspNetCore", "14.2.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{FastEndpointsAspVersioningPackageName}'"),
                    }
                );
            NugetRegistry.Register(FastEndpointsAttributesPackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("9.0.0"),
                        ( >= 10, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "10.0.15"),
                        ( >= 9, >= 0) => new PackageVersion("8.3.0")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "10.0.11"),
                        ( >= 8, >= 0) => new PackageVersion("8.3.0")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "10.0.11"),
                        ( >= 2, >= 0) => new PackageVersion("9.0.0")
                            .WithNugetDependency("Microsoft.Extensions.Primitives", "10.0.15"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{FastEndpointsAttributesPackageName}'"),
                    }
                );
            NugetRegistry.Register(FastEndpointsSwaggerSwashbucklePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 8, >= 0) => new PackageVersion("2.3.0")
                            .WithNugetDependency("FastEndpoints", "5.22.0")
                            .WithNugetDependency("FastEndpoints.ApiExplorer", "2.3.0")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "6.5.0"),
                        ( >= 6, >= 0) => new PackageVersion("2.3.0")
                            .WithNugetDependency("FastEndpoints", "5.22.0")
                            .WithNugetDependency("FastEndpoints.ApiExplorer", "2.3.0")
                            .WithNugetDependency("Swashbuckle.AspNetCore.SwaggerGen", "6.5.0"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{FastEndpointsSwaggerSwashbucklePackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo FastEndpoints(IOutputTarget outputTarget) => NugetRegistry.GetVersion(FastEndpointsPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo FastEndpointsAspVersioning(IOutputTarget outputTarget) => NugetRegistry.GetVersion(FastEndpointsAspVersioningPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo FastEndpointsAttributes(IOutputTarget outputTarget) => NugetRegistry.GetVersion(FastEndpointsAttributesPackageName, outputTarget.GetMaxNetAppVersion());

        public static NugetPackageInfo FastEndpointsSwaggerSwashbuckle(IOutputTarget outputTarget) => NugetRegistry.GetVersion(FastEndpointsSwaggerSwashbucklePackageName, outputTarget.GetMaxNetAppVersion());
    }
}