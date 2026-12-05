using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.CSharp;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// The names C# code refers to (<see cref="FileNode.References"/>), what they may stand for (<see cref="CodeGraph.QualifiedNames"/>)
/// and what a project file declares it builds with (<see cref="CodeGraph.Dependencies"/>): what policy rules such as a banned
/// API or a dependency restriction read.
/// </summary>
public class CSharpReferencesTests
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk.Web">
          <PropertyGroup>
            <ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Microsoft.EntityFrameworkCore" Version="8.0.0" />
            <PackageReference Include="MediatR">
              <Version>12.2.0</Version>
            </PackageReference>
            <ProjectReference Include="..\Domain\Shop.Domain.csproj" />
            <Using Include="Shop.Common" />
            <Using Remove="System.Net.Http" />
          </ItemGroup>
        </Project>
        """;

    private const string Source = """
        using System.Runtime.Serialization.Formatters.Binary;
        using Clock = System.DateTime;

        namespace Shop.Api.Orders;

        [Obsolete("Use the new one")]
        public class OrderExporter : Exporter<Order>
        {
            private readonly BinaryFormatter _formatter = new BinaryFormatter();

            public string Export(List<Order> orders)
            {
                var stamp = DateTime.Now.AddDays(1).Year;
                var other = System.DateTime.UtcNow;
                var aliased = Clock.Today;
                var name = nameof(DateTime.Now);
                Console.WriteLine(string.Join(",", orders));
                return Map<OrderDto>(orders).ToString();
            }
        }
        """;

    [Fact]
    public void Its_references_are_the_types_it_names_and_the_chains_of_names_it_reaches_members_through()
    {
        var file = Read().Files.Single(x => x.Path == "src/Api/OrderExporter.cs");
        file.ReferencesKnown.ShouldBeTrue();
        // The usings, the namespace and var refer to nothing; nameof names without using.
        file.References.Select(x => (x.Text, x.IsType)).ShouldBe(
        [
            ("Obsolete", true), ("Exporter", true), ("Order", true), ("BinaryFormatter", true), ("BinaryFormatter", true), ("List", true), ("Order", true),
            ("DateTime.Now.AddDays", false), ("System.DateTime.UtcNow", false), ("Clock.Today", false), ("Console.WriteLine", false),
            ("System.String.Join", false), ("OrderDto", true)
        ], ignoreOrder: true);
        file.References.Single(x => x.Text == "Obsolete").IsAttribute.ShouldBeTrue();
        file.References.Single(x => x.Text == "DateTime.Now.AddDays").At.Line.ShouldBe(13);
    }

    [Fact]
    public void A_reference_stands_for_what_its_files_imports_its_projects_implicit_usings_and_its_namespaces_name()
    {
        var graph = Read();
        var file = graph.Files.Single(x => x.Path == "src/Api/OrderExporter.cs");
        // The Web SDK's implicit usings and the project's own Using item, less the one it removes.
        file.BuildImports.ShouldContain("System");
        file.BuildImports.ShouldContain("Microsoft.AspNetCore.Http");
        file.BuildImports.ShouldContain("Shop.Common");
        file.BuildImports.ShouldNotContain("System.Net.Http");

        IReadOnlyList<string> NamesOf(string text) => graph.QualifiedNames(file, file.References.First(x => x.Text == text));
        NamesOf("DateTime.Now.AddDays").ShouldContain("System.DateTime.Now.AddDays");
        NamesOf("BinaryFormatter").ShouldContain("System.Runtime.Serialization.Formatters.Binary.BinaryFormatter");
        NamesOf("System.DateTime.UtcNow").ShouldContain("System.DateTime.UtcNow");
        // An alias stands for what it names, and only that.
        NamesOf("Clock.Today").ShouldBe(["System.DateTime.Today"]);
        // An attribute may leave its suffix off.
        NamesOf("Obsolete").ShouldContain("System.ObsoleteAttribute");
        // The code's own type of the name hides a library's: Order is Shop.Api.Order, never System.Order.
        NamesOf("Order").ShouldBe(["Shop.Api.Order"]);
    }

    [Fact]
    public void A_project_file_declares_its_packages_and_projects_where_it_writes_them()
    {
        var graph = Read();
        graph.Dependencies["src/Api/Shop.Api.csproj"].ShouldBe(
        [
            new DependencyNode("package", "Microsoft.EntityFrameworkCore", "8.0.0", new Span("src/Api/Shop.Api.csproj", 6)),
            new DependencyNode("package", "MediatR", "12.2.0", new Span("src/Api/Shop.Api.csproj", 7)),
            new DependencyNode("project", "src/Domain/Shop.Domain.csproj", null, new Span("src/Api/Shop.Api.csproj", 10))
        ]);
    }

    [Fact]
    public void A_project_without_implicit_usings_imports_only_its_Using_items()
    {
        var graph = ReadAll(
            ("src/Lib/Shop.Lib.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><Using Include=\"System.Text\" /></ItemGroup></Project>"),
            ("src/Lib/Thing.cs", "namespace Shop.Lib;\n\npublic class Thing { }\n"));
        graph.Files.Single(x => x.Path == "src/Lib/Thing.cs").BuildImports.ShouldBe(["System.Text"]);
    }

    private static CodeGraph Read() => ReadAll(
        ("src/Api/Shop.Api.csproj", Project),
        ("src/Api/OrderExporter.cs", Source),
        ("src/Api/Order.cs", "namespace Shop.Api;\n\npublic class Order { }\n"),
        ("src/Domain/Shop.Domain.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"></Project>"));

    private static CodeGraph ReadAll(params (string Path, string Source)[] files)
    {
        var root = Directory.CreateTempSubdirectory("driftengine-references-").FullName;
        try
        {
            foreach (var (path, source) in files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, path))!);
                File.WriteAllText(Path.Combine(root, path), source);
            }

            var graph = new CodeGraph();
            new CSharpExtension().Languages.Single().Read(root, files.Select(x => x.Path).ToList(), graph, TestContext.Current.CancellationToken);
            return graph;
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
