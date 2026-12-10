using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Real;

/// <summary>
/// Times the engine over a generated C# codebase of the shape that made reading Entity Actions slow: operations that reach
/// many helper methods, each with LINQ chains whose calls the code doesn't type, and each operation linked to Domain classes
/// by an Update and a Query Entity Action. Set DRIFTENGINE_SCALE to a folder; the code is generated under it and the summary
/// (the time, each part's timing, every Entity Action claim's outcome and every finding) written beside it, so a change's
/// summary can be compared with the one before it. SCALE_ENTITIES, SCALE_HELPERS, SCALE_METHODS and SCALE_OPS set the sizes,
/// SCALE_OUT the summary's file name, and SCALE_INTERACTIONS=1 turns on a Must Be Modelled rule with Interactions on the Root
/// Folder, so <c>unmodelled.entityAction</c> reads every operation against every Domain class.
/// </summary>
public class ScaleRunTests
{
    [Fact]
    public void Entity_Actions_read_over_a_generated_codebase()
    {
        var folder = Environment.GetEnvironmentVariable("DRIFTENGINE_SCALE");
        if (folder is null)
        {
            Assert.Skip("Set DRIFTENGINE_SCALE.");
        }

        int entities = Int("SCALE_ENTITIES", 40), helpers = Int("SCALE_HELPERS", 100), methods = Int("SCALE_METHODS", 10), operations = Int("SCALE_OPS", 60);
        var output = Path.Combine(folder, "code");
        if (Directory.Exists(output))
        {
            Directory.Delete(output, true);
        }

        Directory.CreateDirectory(Path.Combine(output, "src"));
        void Write(string path, string text)
        {
            var full = Path.Combine(output, "src", path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, text);
        }

        var domain = new JsonArray();
        Write("Domain/IRepository.cs", """
            namespace Acme.Domain;

            public interface IRepository<T>
            {
                T? Find(Guid id);
                IQueryable<T> Query();
                void Save();
            }
            """);
        for (var i = 0; i < entities; i++)
        {
            Write($"Domain/E{i}.cs", $$"""
                namespace Acme.Domain;

                public class E{{i}}
                {
                    public Guid Id { get; set; }
                    public string Name { get; set; } = "";
                    public List<string> Tags { get; set; } = [];
                    public void Touch() { Name = Name.Trim(); }
                }
                """);
            Write($"Domain/IE{i}Repository.cs", i % 2 == 0
                ? $$"""
                namespace Acme.Domain;

                public interface IE{{i}}Repository : IRepository<E{{i}}>
                {
                }
                """
                : $$"""
                namespace Acme.Domain;

                public interface IE{{i}}Repository
                {
                    E{{i}}? Find(Guid id);
                    IQueryable<E{{i}}> Query();
                    void Save();
                }
                """);
            domain.Add(JsonNode.Parse($$"""
                { "id": "e{{i}}", "type": "Class", "name": "E{{i}}", "children": [
                  { "id": "e{{i}}-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } },
                  { "id": "e{{i}}-name", "type": "Attribute", "name": "Name", "typeRef": { "type": "string" } } ] }
                """));
        }

        for (var h = 0; h < helpers; h++)
        {
            var body = new StringBuilder();
            for (var k = 0; k < methods; k++)
            {
                body.AppendLine($$"""
                        public string M{{k}}(string input)
                        {
                            var names = _items.Where(x => x.Length > {{k}}).Select(x => x.Trim()).ToList();
                            var joined = string.Join(",", names.Distinct().OrderBy(x => x).Take(5));
                            return _next.M{{k}}(joined) + _other.M{{(k + 1) % methods}}(input.ToUpperInvariant().Trim());
                        }

                    """);
            }

            Write($"Helpers/H{h}.cs", $$"""
                namespace Acme.Helpers;

                public class H{{h}}(H{{(h + 1) % helpers}} next, H{{(h * 7 + 3) % helpers}} other)
                {
                    private readonly List<string> _items = [];
                    private readonly H{{(h + 1) % helpers}} _next = next;
                    private readonly H{{(h * 7 + 3) % helpers}} _other = other;

                {{body}}
                }
                """);
        }

        var services = new JsonArray();
        var associations = new JsonArray();
        var perService = 10;
        for (var s = 0; s * perService < operations; s++)
        {
            var body = new StringBuilder();
            var fields = new StringBuilder();
            var children = new JsonArray();
            for (var o = s * perService; o < Math.Min(operations, (s + 1) * perService); o++)
            {
                int e = o % entities, q = (o + 1) % entities;
                fields.AppendLine($"    private readonly IE{e}Repository _r{o} = null!;");
                fields.AppendLine($"    private readonly IE{q}Repository _q{o} = null!;");
                body.AppendLine($$"""
                        public void Op{{o}}(Guid id)
                        {
                            var item = _r{{o}}.Find(id)!;
                            item.Touch();
                            var others = _q{{o}}.Query().Where(x => x.Name.Length > 0).Select(x => x.Name).ToList();
                            item.Name = _h.M{{o % methods}}(string.Join(",", others.OrderBy(x => x)));
                            _r{{o}}.Save();
                        }

                    """);
                children.Add(JsonNode.Parse($$"""
                    { "id": "op{{o}}", "type": "Operation", "name": "Op{{o}}", "children": [ { "id": "op{{o}}-id", "type": "Parameter", "name": "id", "typeRef": { "type": "guid" } } ] }
                    """));
                associations.Add(JsonNode.Parse($$"""{ "id": "op{{o}}-updates", "type": "Update Entity Action", "source": { "element": "op{{o}}" }, "target": { "element": "e{{e}}" } }"""));
                associations.Add(JsonNode.Parse($$"""{ "id": "op{{o}}-queries", "type": "Query Entity Action", "source": { "element": "op{{o}}" }, "target": { "element": "e{{q}}" } }"""));
            }

            Write($"Services/S{s}Service.cs", $$"""
                using Acme.Domain;
                using Acme.Helpers;

                namespace Acme.Services;

                public class S{{s}}Service
                {
                    private readonly H{{s % helpers}} _h = null!;
                {{fields}}
                {{body}}
                }
                """);
            services.Add(new JsonObject { ["id"] = $"s{s}", ["type"] = "Service", ["name"] = $"S{s}Service", ["children"] = children });
        }

        var structure = JsonNode.Parse("""
            { "packages": [{ "id": "root", "name": "Root", "type": "Root Folder", "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }] }
            """)!;
        if (Environment.GetEnvironmentVariable("SCALE_INTERACTIONS") == "1")
        {
            structure["packages"]![0]!["elements"] = JsonNode.Parse("""
                [ { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Services", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } } ]
                """);
        }

        var model = new JsonObject
        {
            ["designers"] = new JsonObject
            {
                ["Domain"] = new JsonObject { ["packages"] = new JsonArray(new JsonObject { ["id"] = "domain", ["name"] = "Acme.Domain", ["elements"] = domain }) },
                ["Services"] = new JsonObject
                {
                    ["packages"] = new JsonArray(new JsonObject { ["id"] = "services", ["name"] = "Acme.Services", ["elements"] = services }),
                    ["associations"] = associations
                },
                ["Codebase Structure"] = structure
            }
        };

        var packs = new[] { "intent.core", "intent.domain", "intent.services" }.Select(x => Pack.Stock(x)).OfType<Pack>().ToList();
        var input = new DriftInput(FixtureModel.Build(model), output, packs, StockExtensions.All);
        DriftEngine.ForgetKeptCode(output);
        var watch = Stopwatch.StartNew();
        var result = DriftEngine.Run(input);
        watch.Stop();
        List<string> lines =
        [
            $"{result.Files.Count} files, {result.Claims.Count} claims, {watch.ElapsedMilliseconds} ms",
            "timings: " + string.Join(", ", result.Timings.Where(x => x.Milliseconds > 200).Select(x => $"{x.What} {x.Milliseconds:0} ms")),
            .. result.Claims.GroupBy(x => $"{x.Kind} {x.Outcome}{(x.Reason is null ? "" : $" ({x.Reason})")}").OrderBy(x => x.Key).Select(x => $"  {x.Key}: {x.Count()}"),
            .. result.Claims.Where(x => x.Kind is "intent.updates" or "intent.queries")
                .OrderBy(x => x.Element, StringComparer.Ordinal).Select(x => $"    {x.Element} {x.Outcome} {x.Reading?.At?.File}:{x.Reading?.At?.Line}"),
            .. result.Findings.Select(x => $"{x.Severity} {x.Rule}: {x.Message}")
        ];
        File.WriteAllLines(Path.Combine(folder, Environment.GetEnvironmentVariable("SCALE_OUT") ?? "summary.txt"), lines);
    }

    private static int Int(string name, int otherwise) => int.TryParse(Environment.GetEnvironmentVariable(name), out var value) ? value : otherwise;
}
