using System.Text.Json;
using System.Text.Json.Nodes;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// The packages of a monorepo's workspace (pnpm, npm, Yarn) that hold code in scope: each <c>package.json</c> at or above a
/// file read, inside the output folder, by its <c>name</c>. An import of a package's name (<c>@acme/stores</c>, or a subpath,
/// <c>@acme/ui/es/loading</c>) resolves into the package's folder as Node and TypeScript resolve it: through its
/// <c>exports</c> (the <c>types</c> condition first, then <c>import</c>, <c>development</c> and <c>default</c>; a <c>*</c>
/// subpath pattern too), else its <c>types</c>, <c>typings</c>, <c>module</c> and <c>main</c> fields, else the folder's index.
/// Paths are relative to the output folder, with <c>/</c> separators.
/// </summary>
internal sealed class WorkspacePackages
{
    private static readonly JsonDocumentOptions Json = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    private static readonly string[] Conditions = ["types", "import", "development", "module", "default", "require", "node"];

    private readonly Dictionary<string, (string Folder, JsonNode Json)> _byName;

    private WorkspacePackages(Dictionary<string, (string Folder, JsonNode Json)> byName) => _byName = byName;

    public static WorkspacePackages? Find(string root, IEnumerable<string> files)
    {
        var folders = new Dictionary<string, (string Name, JsonNode Json)?>(StringComparer.Ordinal);
        var byName = new Dictionary<string, (string Folder, JsonNode Json)>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            for (var folder = TsConfig.Folder(file); ; folder = TsConfig.Folder(folder))
            {
                if (!folders.TryGetValue(folder, out var package))
                {
                    folders[folder] = package = Read(Path.Combine(root, TsConfig.Join(folder, "package.json")));
                    if (package is { } found)
                    {
                        byName.TryAdd(found.Name, (folder, found.Json));
                    }
                }

                if (package is not null || folder.Length == 0)
                {
                    break;
                }
            }
        }

        return byName.Count == 0 ? null : new WorkspacePackages(byName);
    }

    /// <summary>The paths a package specifier may name, most likely first, each for the reader to try with its extensions; none for a specifier no workspace package has.</summary>
    public IEnumerable<string> Targets(string specifier)
    {
        var name = _byName.Keys.Where(x => specifier == x || specifier.StartsWith(x + "/", StringComparison.Ordinal)).MaxBy(x => x.Length);
        if (name is null)
        {
            yield break;
        }

        var (folder, json) = _byName[name];
        var subpath = specifier.Length == name.Length ? "." : "." + specifier[name.Length..];
        var exports = json["exports"];
        if (exports is not null)
        {
            foreach (var target in Exported(exports, subpath))
            {
                yield return TsConfig.Normalize(TsConfig.Join(folder, target));
            }

            yield break;
        }

        if (subpath == ".")
        {
            foreach (var field in new[] { "types", "typings", "module", "main" })
            {
                if (json[field] is JsonValue value && value.TryGetValue<string>(out var target))
                {
                    yield return TsConfig.Normalize(TsConfig.Join(folder, target));
                }
            }

            yield return folder;
            yield break;
        }

        yield return TsConfig.Normalize(TsConfig.Join(folder, subpath));
    }

    /// <summary>The targets <c>exports</c> gives a subpath: a string or a conditions object for <c>.</c>, else the subpath's (or a <c>*</c> pattern's) entry.</summary>
    private static IEnumerable<string> Exported(JsonNode exports, string subpath)
    {
        if (exports is JsonObject map && map.Any(x => x.Key.StartsWith('.')))
        {
            if (map[subpath] is { } exact)
            {
                return Conditional(exact, null);
            }

            foreach (var (key, value) in map.Where(x => x.Key.Contains('*') && x.Value is not null))
            {
                var star = key.IndexOf('*');
                if (subpath.StartsWith(key[..star], StringComparison.Ordinal) && subpath.EndsWith(key[(star + 1)..], StringComparison.Ordinal) && subpath.Length >= key.Length - 1)
                {
                    return Conditional(value!, subpath[star..(subpath.Length - (key.Length - star - 1))]);
                }
            }

            return [];
        }

        return subpath == "." ? Conditional(exports, null) : [];
    }

    /// <summary>A target, or a conditions object's targets in the order TypeScript would take them (nested ones too), a <c>*</c> filled in.</summary>
    private static IEnumerable<string> Conditional(JsonNode node, string? star)
    {
        switch (node)
        {
            case JsonValue value when value.TryGetValue<string>(out var target):
                yield return star is null ? target : target.Replace("*", star);
                break;
            case JsonArray items:
                foreach (var item in items.OfType<JsonNode>().SelectMany(x => Conditional(x, star)))
                {
                    yield return item;
                }

                break;
            case JsonObject conditions:
                foreach (var key in Conditions.Concat(conditions.Select(x => x.Key).Except(Conditions)).Where(conditions.ContainsKey))
                {
                    if (conditions[key] is { } inner)
                    {
                        foreach (var target in Conditional(inner, star))
                        {
                            yield return target;
                        }
                    }
                }

                break;
        }
    }

    private static (string Name, JsonNode Json)? Read(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(File.ReadAllText(path), documentOptions: Json) is { } json && json["name"] is JsonValue value && value.TryGetValue<string>(out var name) && name.Length > 0
                ? (name, json)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
