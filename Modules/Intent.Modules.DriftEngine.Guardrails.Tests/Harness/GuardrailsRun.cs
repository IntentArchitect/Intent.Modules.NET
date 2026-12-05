using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine;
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
    public static RunResult Run(string elements, params (string Path, string Source)[] files)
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

            return RunIn(root, elements);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>The engine run over a folder's files as they are, with the Root Folder reading <c>src/**</c>.</summary>
    public static RunResult RunIn(string root, string elements)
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
        var packs = new[] { "intent.core" }.Select(Pack.Stock).OfType<Pack>().ToList();
        var extensions = StockExtensions.All.Where(x => !x.ClaimReaders.Any()).Append(new GuardrailsDriftExtension()).ToList();
        return Common.DriftEngine.DriftEngine.Run(new DriftInput(FixtureModel.Build(model), root, packs, extensions));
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
