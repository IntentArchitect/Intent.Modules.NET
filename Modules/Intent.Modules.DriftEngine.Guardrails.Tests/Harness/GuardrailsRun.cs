using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Tests.Harness;
using Intent.Modules.DriftEngine.Guardrails.FactoryExtensions;

namespace Intent.Modules.DriftEngine.Guardrails.Tests.Harness;

/// <summary>
/// Runs the drift engine with the stock extensions and the guardrails' over files written to a temporary folder, with a
/// Codebase Structure whose Root Folder reads <c>src/**</c> and holds the given rule elements and folders.
/// </summary>
internal static class GuardrailsRun
{
    /// <param name="elements">The Root Folder's child elements, as JSON array items: rule elements, and folders holding them.</param>
    /// <param name="files">The code, by path relative to the output folder.</param>
    public static RunResult Run(string elements, params (string Path, string Source)[] files) => Run(elements, "", files);

    /// <param name="elements">The Root Folder's child elements, as JSON array items: rule elements, and folders holding them.</param>
    /// <param name="associations">The designer's associations, as JSON array items: a Layer's May Depend On.</param>
    /// <param name="files">The code, by path relative to the output folder.</param>
    public static RunResult Run(string elements, string associations, params (string Path, string Source)[] files)
    {
        var root = Directory.CreateTempSubdirectory("guardrails-").FullName;
        try
        {
            foreach (var (path, source) in files)
            {
                var file = Path.Combine(root, path);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, source);
            }

            return RunIn(root, elements, associations);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>The engine run over a folder's files as they are, with the Root Folder reading <c>src/**</c>.</summary>
    public static RunResult RunIn(string root, string elements, string associations = "")
    {
        var packs = new[] { "intent.core" }.Select(Pack.Stock).OfType<Pack>().ToList();
        return Common.DriftEngine.DriftEngine.Run(new DriftInput(FixtureModel.Build(CodebaseStructure(elements, associations)), root, packs, Extensions()));
    }

    /// <summary>The architecture guidance file of the <c>Shop</c> application, whose Root Folder holds the given elements.</summary>
    public static string? Guidance(string elements, string associations = "") =>
        ArchitectureGuidance.Write("Shop", FixtureModel.Build(CodebaseStructure(elements, associations)).GetValueOrDefault("Codebase Structure"),
            new Dictionary<string, string>(), Extensions());

    private static List<Common.DriftEngine.Extensions.IDriftExtension> Extensions() =>
        StockExtensions.All.Where(x => !x.ClaimReaders.Any()).Append(new GuardrailsDriftExtension()).ToList();

    /// <summary>A Codebase Structure whose Root Folder reads <c>src/**</c> and holds the given elements, with the given associations.</summary>
    private static JsonNode CodebaseStructure(string elements, string associations)
    {
        var model = JsonNode.Parse("""
            {
              "designers": {
                "Codebase Structure": {
                  "packages": [{
                    "id": "root", "name": "Shop", "type": "Root Folder",
                    "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } }
                  }]
                }
              }
            }
            """)!;
        model["designers"]!["Codebase Structure"]!["packages"]![0]!["elements"] = JsonNode.Parse($"[ {elements} ]");
        model["designers"]!["Codebase Structure"]!["associations"] = JsonNode.Parse($"[ {associations} ]");
        return model;
    }

    /// <summary>
    /// The engine run over a folder's files with a Services designer as well, given as fixture JSON (its <c>packages</c>), its
    /// claims read from the code by the stock readers, and the application's Intent metadata in <paramref name="metadataFolder"/>,
    /// where a rule reads the model at the base.
    /// </summary>
    public static RunResult RunWithServices(string root, JsonNode services, string metadataFolder, string elements = "", IReadOnlyList<SolutionApplication>? solution = null)
    {
        var model = JsonNode.Parse("""
            {
              "designers": {
                "Codebase Structure": {
                  "packages": [{
                    "id": "root", "name": "Shop", "type": "Root Folder",
                    "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } }
                  }]
                }
              }
            }
            """)!;
        model["designers"]!["Codebase Structure"]!["packages"]![0]!["elements"] = JsonNode.Parse($"[ {elements} ]");
        model["designers"]!["Services"] = services.DeepClone();
        var packs = new[] { "intent.core", "intent.services" }.Select(Pack.Stock).OfType<Pack>().ToList();
        var extensions = StockExtensions.All.Append(new GuardrailsDriftExtension()).ToList();
        return Common.DriftEngine.DriftEngine.Run(new DriftInput(FixtureModel.Build(model), root, packs, extensions)
        {
            MetadataFolder = metadataFolder,
            Solution = solution ?? []
        });
    }

    /// <summary>
    /// The engine run over files written to a temporary folder, with designers besides the Codebase Structure given as fixture
    /// JSON by name (<c>{ "Domain": { "packages": [...] }, "Services": {...} }</c>), their claims read by the stock readers.
    /// </summary>
    public static RunResult RunWithModel(string designers, string elements, params (string Path, string Source)[] files)
    {
        var root = Directory.CreateTempSubdirectory("guardrails-").FullName;
        try
        {
            foreach (var (path, source) in files)
            {
                var file = Path.Combine(root, path);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, source);
            }

            var model = CodebaseStructure(elements, "");
            foreach (var (name, designer) in JsonNode.Parse(designers)!.AsObject())
            {
                model["designers"]![name] = designer!.DeepClone();
            }

            var packs = new[] { "intent.core", "intent.domain", "intent.services" }.Select(Pack.Stock).OfType<Pack>().ToList();
            return Common.DriftEngine.DriftEngine.Run(new DriftInput(FixtureModel.Build(model), root, packs, StockExtensions.All.Append(new GuardrailsDriftExtension()).ToList()));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Another application of the solution: its Services designer as fixture JSON, its code in <paramref name="outputFolder"/>.</summary>
    public static SolutionApplication Application(string id, string name, string outputFolder, JsonNode services)
    {
        var designers = FixtureModel.Build(JsonNode.Parse($$"""{ "designers": { "Services": {{services.ToJsonString()}} } }""")!);
        return new SolutionApplication(id, name, outputFolder, designer => designers.GetValueOrDefault(designer) ?? []);
    }

    /// <summary>A rule element of a guardrails type with its settings, and its exceptions as children.</summary>
    public static string Rule(string id, string type, string name, IReadOnlyDictionary<string, string> settings, string exceptions = "") =>
        $$"""
        { "id": "{{id}}", "type": "{{type}}", "name": "{{name}}",
          "stereotypes": { "{{type}}": {{new JsonObject(settings.Select(x => KeyValuePair.Create(x.Key, (JsonNode?)JsonValue.Create(x.Value)))).ToJsonString()}} },
          "children": [ {{exceptions}} ] }
        """;

    /// <summary>A folder of the Codebase Structure holding elements, one per path segment.</summary>
    public static string Folder(string path, string elements)
    {
        var segments = path.Split('/');
        var json = elements;
        for (var i = segments.Length - 1; i >= 0; i--)
        {
            json = $$"""{ "id": "folder-{{string.Join("-", segments[..(i + 1)])}}", "type": "Folder", "name": "{{segments[i]}}", "children": [ {{json}} ] }""";
        }

        return json;
    }

    /// <summary>The findings of a rule, in file and line order.</summary>
    public static IReadOnlyList<Finding> Of(this RunResult result, string rule) =>
        result.Findings.Where(x => x.Rule == rule).OrderBy(x => x.Subject.File, StringComparer.Ordinal).ThenBy(x => x.Subject.Line).ToList();
}
