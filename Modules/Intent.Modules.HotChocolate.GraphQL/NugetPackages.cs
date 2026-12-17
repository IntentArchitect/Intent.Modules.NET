using System;
using Intent.Engine;
using Intent.Modules.Common.CSharp.Nuget;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.NugetPackages", Version = "1.0")]

namespace Intent.Modules.HotChocolate.GraphQL
{
    public class NugetPackages : INugetPackages
    {
        public const string HotChocolatePackageName = "HotChocolate";

        public void RegisterPackages()
        {
            NugetRegistry.Register(HotChocolatePackageName,
                (framework) => (framework.Major, framework.Minor) switch
                    {
                        ( >= 11, >= 0) => new PackageVersion("16.8.2")
                            .WithNugetDependency("HotChocolate.Authorization", "16.8.2")
                            .WithNugetDependency("HotChocolate.CostAnalysis", "16.8.2")
                            .WithNugetDependency("HotChocolate.Execution.Projections", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination.Extensions", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.Mutations", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.Queries", "16.8.2")
                            .WithNugetDependency("HotChocolate.Validation", "16.8.2"),
                        ( >= 10, >= 0) => new PackageVersion("16.8.2")
                            .WithNugetDependency("HotChocolate.Authorization", "16.8.2")
                            .WithNugetDependency("HotChocolate.CostAnalysis", "16.8.2")
                            .WithNugetDependency("HotChocolate.Execution.Projections", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination.Extensions", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.Mutations", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.Queries", "16.8.2")
                            .WithNugetDependency("HotChocolate.Validation", "16.8.2"),
                        ( >= 9, >= 0) => new PackageVersion("16.8.2")
                            .WithNugetDependency("HotChocolate.Authorization", "16.8.2")
                            .WithNugetDependency("HotChocolate.CostAnalysis", "16.8.2")
                            .WithNugetDependency("HotChocolate.Execution.Projections", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination.Extensions", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.Mutations", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.Queries", "16.8.2")
                            .WithNugetDependency("HotChocolate.Validation", "16.8.2"),
                        ( >= 8, >= 0) => new PackageVersion("16.8.2")
                            .WithNugetDependency("HotChocolate.Authorization", "16.8.2")
                            .WithNugetDependency("HotChocolate.CostAnalysis", "16.8.2")
                            .WithNugetDependency("HotChocolate.Execution.Projections", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination.Extensions", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.Mutations", "16.8.2")
                            .WithNugetDependency("HotChocolate.Types.Queries", "16.8.2")
                            .WithNugetDependency("HotChocolate.Validation", "16.8.2"),
                        ( >= 7, >= 0) => new PackageVersion("14.3.8")
                            .WithNugetDependency("HotChocolate.Authorization", "14.3.8")
                            .WithNugetDependency("HotChocolate.CostAnalysis", "14.3.8")
                            .WithNugetDependency("HotChocolate.Execution", "14.3.8")
                            .WithNugetDependency("HotChocolate.Fetching", "14.3.8")
                            .WithNugetDependency("HotChocolate.Pagination.Mappings", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.Mutations", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.OffsetPagination", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.Queries", "14.3.8")
                            .WithNugetDependency("HotChocolate.Validation", "14.3.8"),
                        ( >= 6, >= 0) => new PackageVersion("14.3.8")
                            .WithNugetDependency("HotChocolate.Authorization", "14.3.8")
                            .WithNugetDependency("HotChocolate.Execution", "14.3.8")
                            .WithNugetDependency("HotChocolate.Fetching", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.Mutations", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.OffsetPagination", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.Queries", "14.3.8")
                            .WithNugetDependency("HotChocolate.Validation", "14.3.8"),
                        ( >= 2, >= 0) => new PackageVersion("14.3.8")
                            .WithNugetDependency("HotChocolate.Authorization", "14.3.8")
                            .WithNugetDependency("HotChocolate.Execution", "14.3.8")
                            .WithNugetDependency("HotChocolate.Fetching", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.CursorPagination", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.Mutations", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.OffsetPagination", "14.3.8")
                            .WithNugetDependency("HotChocolate.Types.Queries", "14.3.8")
                            .WithNugetDependency("HotChocolate.Validation", "14.3.8"),
                        _ => throw new Exception($"Unsupported Framework `{framework.Major}` for NuGet package '{HotChocolatePackageName}'"),
                    }
                );
        }

        public static NugetPackageInfo HotChocolate(IOutputTarget outputTarget) => NugetRegistry.GetVersion(HotChocolatePackageName, outputTarget.GetMaxNetAppVersion());
    }
}
