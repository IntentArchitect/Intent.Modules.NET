using System.Text;
using System.Text.Json;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;

/// <summary>
/// npm's package files, <c>package.json</c> (whichever of npm, Yarn or pnpm installs them): the entries of its
/// <c>dependencies</c>, <c>devDependencies</c>, <c>peerDependencies</c> and <c>optionalDependencies</c>, each where it is
/// written. An entry is a project, not a package, where it names another project under the folder read: a
/// <c>workspace:</c>, <c>file:</c>, <c>link:</c> or <c>portal:</c> version, or the name another <c>package.json</c> there
/// declares (a workspace package). An <c>npm:</c> alias is the package it aliases. A lock file lists what these bring in,
/// which no one wrote, so it isn't read.
/// </summary>
public sealed class NpmPackages : IPackageFiles
{
    private static readonly string[] Sections = ["dependencies", "devDependencies", "peerDependencies", "optionalDependencies"];

    private static readonly string[] LocalProtocols = ["workspace:", "file:", "link:", "portal:"];

    public string Name => "npm";

    public bool Reads(string path) => Path.GetFileName(path).Equals("package.json", StringComparison.OrdinalIgnoreCase);

    public void Read(string root, IReadOnlyList<string> files, CodeGraph graph)
    {
        var read = new Dictionary<string, (string? Name, List<(string Name, string Spec, int Line)> Entries)>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            try
            {
                read[file] = Parse(PackageFile.ReadText(root, file));
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                graph.Failures.Add((file, e.Message));
            }
        }

        // The workspace packages: each name a package.json under the folder declares, to that file.
        var local = read.Where(x => x.Value.Name is not null).GroupBy(x => x.Value.Name!, StringComparer.Ordinal)
            .ToDictionary(x => x.Key, x => x.First().Key, StringComparer.Ordinal);
        foreach (var (file, (_, entries)) in read)
        {
            var folder = PackageFile.FolderOf(file);
            var dependencies = new List<DependencyNode>();
            foreach (var (name, spec, line) in entries)
            {
                var at = new Span(file, line);
                var protocol = LocalProtocols.FirstOrDefault(x => spec.StartsWith(x, StringComparison.OrdinalIgnoreCase));
                if (protocol is "workspace:")
                {
                    dependencies.Add(new DependencyNode("project", local.GetValueOrDefault(name) ?? name, null, at));
                }
                else if (protocol is not null)
                {
                    var target = PackageFile.Resolve(root, folder, spec[protocol.Length..]);
                    dependencies.Add(new DependencyNode("project", target.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase) ? target : $"{target}/package.json", null, at));
                }
                else if (local.TryGetValue(name, out var project) && project != file)
                {
                    dependencies.Add(new DependencyNode("project", project, null, at));
                }
                else if (spec.StartsWith("npm:", StringComparison.OrdinalIgnoreCase))
                {
                    // npm:real-name@range, the name's own @ for a scope aside.
                    var aliased = spec[4..];
                    var separator = aliased.IndexOf('@', aliased.StartsWith('@') ? 1 : 0);
                    dependencies.Add(separator < 0
                        ? new DependencyNode("package", aliased, null, at)
                        : new DependencyNode("package", aliased[..separator], aliased[(separator + 1)..], at));
                }
                else
                {
                    dependencies.Add(new DependencyNode("package", name, spec.Length == 0 ? null : spec, at));
                }
            }

            graph.Dependencies[file] = dependencies;
        }
    }

    /// <summary>The name a package.json declares, and each entry of its dependency sections with its version and line, in order.</summary>
    private static (string? Name, List<(string Name, string Spec, int Line)> Entries) Parse(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var starts = PackageFile.LineStarts(text);
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        string? name = null;
        var entries = new List<(string, string, int)>();
        string? section = null;
        string? property = null;
        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.PropertyName when reader.CurrentDepth == 1:
                    property = reader.GetString();
                    section = null;
                    break;
                case JsonTokenType.StartObject when reader.CurrentDepth == 1 && property is not null && Sections.Contains(property, StringComparer.Ordinal):
                    section = property;
                    break;
                case JsonTokenType.String when reader.CurrentDepth == 1 && property == "name":
                    name = reader.GetString();
                    break;
                case JsonTokenType.PropertyName when reader.CurrentDepth == 2 && section is not null:
                    var entry = reader.GetString()!;
                    var line = PackageFile.LineAt(starts, Encoding.UTF8.GetCharCount(bytes, 0, (int)reader.TokenStartIndex));
                    reader.Read();
                    entries.Add((entry, reader.TokenType == JsonTokenType.String ? reader.GetString() ?? "" : "", line));
                    if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
                    {
                        reader.Skip();
                    }

                    break;
                case JsonTokenType.StartObject or JsonTokenType.StartArray when reader.CurrentDepth >= 2 && section is null:
                    reader.Skip();
                    break;
            }
        }

        return (name, entries);
    }
}
