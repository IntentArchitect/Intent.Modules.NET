using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;

/// <summary>
/// Gradle's package files, <c>build.gradle</c> and <c>build.gradle.kts</c>: each dependency its <c>dependencies { }</c>
/// blocks declare, every configuration, where it is written.
/// <list type="bullet">
/// <item>A coordinate as written, <c>'group:name:version'</c>, or as named parts (<c>group: 'g', name: 'n', version: 'v'</c>,
/// or Kotlin's <c>group = "g"</c>), as <c>group:name</c>.</item>
/// <item>A version catalog's library (<c>libs.spring.web</c>) or bundle (<c>libs.bundles.web</c>), from the nearest
/// <c>gradle/libs.versions.toml</c> in its folder or above.</item>
/// <item><c>kotlin("test")</c>, as <c>org.jetbrains.kotlin:kotlin-test</c>.</item>
/// <item><c>project(':core')</c>, a project: the build file of the folder its path names, under the settings file's folder.</item>
/// </list>
/// <c>platform(...)</c> and the like wrap a dependency, which is read; <c>files(...)</c> and <c>fileTree(...)</c> are local
/// files, no package. <c>constraints { }</c> only version what a dependency names, and plugins are tools (a
/// <c>buildscript { }</c> block's dependencies too), so none of them is read. A dependency written as code the reader can't
/// evaluate (a coordinate built in a loop) can't be read.
/// </summary>
public sealed partial class GradlePackages : IPackageFiles
{
    private static readonly string[] BuildFiles = ["build.gradle", "build.gradle.kts"];

    /// <summary>Calls inside a <c>dependencies { }</c> block that name local files or Gradle's own libraries: no package.</summary>
    private static readonly HashSet<string> NoPackage = ["files", "fileTree", "gradleApi", "localGroovy", "gradleTestKit"];

    public string Name => "Gradle";

    public bool Reads(string path) => BuildFiles.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);

    public void Read(string root, IReadOnlyList<string> files, CodeGraph graph)
    {
        var catalogs = new Dictionary<string, Catalog?>(StringComparer.Ordinal);
        var given = files.ToHashSet(StringComparer.Ordinal);
        foreach (var file in files)
        {
            try
            {
                var tokens = Lex(PackageFile.ReadText(root, file));
                var folder = PackageFile.FolderOf(file);
                var catalog = CatalogFor(root, folder, catalogs);
                var settings = SettingsFolder(root, folder);
                var dependencies = new List<DependencyNode>();
                foreach (var block in Blocks(tokens, "dependencies"))
                {
                    foreach (var statement in Statements(tokens, block))
                    {
                        Dependencies(tokens, statement, file, settings, given, catalog, dependencies);
                    }
                }

                graph.Dependencies[file] = dependencies;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
            {
                graph.Failures.Add((file, e.Message));
            }
        }
    }

    /// <summary>What a statement inside a <c>dependencies { }</c> block declares: a configuration's call and its arguments.</summary>
    private static void Dependencies(IReadOnlyList<Token> tokens, (int Start, int End) statement, string file, string settings, IReadOnlySet<string> given, Catalog? catalog,
        List<DependencyNode> dependencies)
    {
        var at = new Span(file, tokens[statement.Start].Line);
        var i = statement.Start;
        if (tokens[i].Kind != TokenKind.Name)
        {
            return;
        }

        // A string the call is given: a coordinate.
        for (i++; i < statement.End; i++)
        {
            var token = tokens[i];
            if (token.Kind == TokenKind.String && Coordinate().Match(token.Text) is { Success: true } match)
            {
                dependencies.Add(new DependencyNode("package", $"{match.Groups[1].Value}:{match.Groups[2].Value}", match.Groups[3].Success ? match.Groups[3].Value : null, at));
            }
            else if (token.Kind == TokenKind.Name && token.Text is "group" && Named(tokens, i, statement.End) is { } parts)
            {
                dependencies.Add(new DependencyNode("package", $"{parts.Group}:{parts.Name}", parts.Version, at));
                i = parts.End;
            }
            else if (token.Kind == TokenKind.Name && token.Text == "project" && Next(tokens, i, statement.End) is { Kind: TokenKind.Punctuation, Text: "(" })
            {
                var path = Enumerable.Range(i + 2, Math.Max(0, statement.End - i - 2)).Select(x => tokens[x]).FirstOrDefault(x => x.Kind == TokenKind.String)?.Text;
                if (path is not null)
                {
                    var folder = string.Join('/', path.Split(':', StringSplitOptions.RemoveEmptyEntries));
                    var projectFolder = settings.Length == 0 ? folder : folder.Length == 0 ? settings : $"{settings}/{folder}";
                    dependencies.Add(new DependencyNode("project", PackageFile.ProjectIn(projectFolder, given, BuildFiles), null, at));
                }

                i = Close(tokens, i + 1, statement.End);
            }
            else if (token.Kind == TokenKind.Name && token.Text == "kotlin" && Next(tokens, i, statement.End) is { Kind: TokenKind.Punctuation, Text: "(" }
                     && Next(tokens, i + 1, statement.End) is { Kind: TokenKind.String } module)
            {
                dependencies.Add(new DependencyNode("package", $"org.jetbrains.kotlin:kotlin-{module.Text}", null, at));
                i = Close(tokens, i + 1, statement.End);
            }
            else if (token.Kind == TokenKind.Name && NoPackage.Contains(token.Text) && Next(tokens, i, statement.End) is { Kind: TokenKind.Punctuation, Text: "(" })
            {
                i = Close(tokens, i + 1, statement.End);
            }
            else if (token.Kind == TokenKind.Name && token.Text == "libs" && catalog is not null)
            {
                // libs.a.b.c: the accessor's names to its end.
                var names = new List<string>();
                var j = i + 1;
                while (j + 1 < statement.End && tokens[j] is { Kind: TokenKind.Punctuation, Text: "." } && tokens[j + 1].Kind == TokenKind.Name)
                {
                    names.Add(tokens[j + 1].Text);
                    j += 2;
                }

                foreach (var library in catalog.Libraries(names))
                {
                    dependencies.Add(new DependencyNode("package", library.Module, library.Version, at));
                }

                i = j - 1;
            }
        }
    }

    /// <summary>A dependency given as named parts, from its <c>group</c>: group, name and version, and the last token read.</summary>
    private static (string Group, string Name, string? Version, int End)? Named(IReadOnlyList<Token> tokens, int start, int end)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var i = start;
        for (; i + 2 < end; i++)
        {
            if (tokens[i].Kind == TokenKind.Name && tokens[i + 1] is { Kind: TokenKind.Punctuation, Text: ":" or "=" } && tokens[i + 2].Kind == TokenKind.String)
            {
                values[tokens[i].Text] = tokens[i + 2].Text;
                i += 2;
            }
            else if (tokens[i] is not { Kind: TokenKind.Punctuation, Text: "," })
            {
                break;
            }
        }

        return values.TryGetValue("group", out var group) && values.TryGetValue("name", out var name) ? (group, name, values.GetValueOrDefault("version"), i - 1) : null;
    }

    private static Token? Next(IReadOnlyList<Token> tokens, int i, int end) => i + 1 < end ? tokens[i + 1] : null;

    /// <summary>The token closing the bracket at <paramref name="open"/>, or the end.</summary>
    private static int Close(IReadOnlyList<Token> tokens, int open, int end)
    {
        var depth = 0;
        for (var i = open; i < end; i++)
        {
            if (tokens[i].Kind != TokenKind.Punctuation)
            {
                continue;
            }

            depth += tokens[i].Text switch { "(" or "[" or "{" => 1, ")" or "]" or "}" => -1, _ => 0 };
            if (depth == 0)
            {
                return i;
            }
        }

        return end - 1;
    }

    /// <summary>
    /// The token ranges inside each <c>name { ... }</c> block, at any depth: <c>dependencies</c> inside <c>subprojects { }</c>
    /// too, but not inside <c>buildscript { }</c>, whose dependencies are the build's plugins.
    /// </summary>
    private static IEnumerable<(int Start, int End)> Blocks(IReadOnlyList<Token> tokens, string name)
    {
        for (var i = 0; i + 1 < tokens.Count; i++)
        {
            if (tokens[i] is { Kind: TokenKind.Name, Text: "buildscript" } && tokens[i + 1] is { Kind: TokenKind.Punctuation, Text: "{" })
            {
                i = Close(tokens, i + 1, tokens.Count);
                continue;
            }

            if (tokens[i] is { Kind: TokenKind.Name } token && token.Text == name && tokens[i + 1] is { Kind: TokenKind.Punctuation, Text: "{" }
                && (i == 0 || tokens[i - 1] is not { Kind: TokenKind.Punctuation, Text: "." }))
            {
                var close = Close(tokens, i + 1, tokens.Count);
                yield return (i + 2, close);
                i = close;
            }
        }
    }

    /// <summary>
    /// A block's statements: each starts on a new line or after a <c>;</c> and runs to the next, brackets and a trailing
    /// closure included. A nested <c>constraints { }</c> block only versions dependencies, so it is left out.
    /// </summary>
    private static IEnumerable<(int Start, int End)> Statements(IReadOnlyList<Token> tokens, (int Start, int End) block)
    {
        var i = block.Start;
        while (i < block.End)
        {
            if (tokens[i] is { Kind: TokenKind.Punctuation, Text: ";" })
            {
                i++;
                continue;
            }

            var start = i;
            var depth = 0;
            for (; i < block.End; i++)
            {
                var token = tokens[i];
                if (token.Kind == TokenKind.Punctuation)
                {
                    depth += token.Text switch { "(" or "[" or "{" => 1, ")" or "]" or "}" => -1, _ => 0 };
                    if (depth == 0 && token.Text == ";")
                    {
                        break;
                    }
                }

                // A statement goes on over a line break inside brackets, or after a comma (Groovy's list of coordinates).
                if (depth == 0 && i + 1 < block.End && tokens[i + 1].Line > token.Line && !(token is { Kind: TokenKind.Punctuation, Text: "," })
                    && tokens[i + 1] is not { Kind: TokenKind.Punctuation, Text: "{" or "." or "(" })
                {
                    i++;
                    break;
                }
            }

            if (tokens[start] is { Kind: TokenKind.Name, Text: "constraints" or "components" or "modules" })
            {
                continue;
            }

            yield return (start, Math.Min(i, block.End));
        }
    }

    /// <summary>The nearest version catalog, <c>gradle/libs.versions.toml</c>, in the folder or above, read once.</summary>
    private static Catalog? CatalogFor(string root, string folder, Dictionary<string, Catalog?> catalogs)
    {
        if (catalogs.TryGetValue(folder, out var known))
        {
            return known;
        }

        var path = folder.Length == 0 ? "gradle/libs.versions.toml" : $"{folder}/gradle/libs.versions.toml";
        Catalog? catalog;
        if (File.Exists(Path.Combine(root, path)))
        {
            try
            {
                catalog = new Catalog(Toml.Parse(PackageFile.ReadText(root, path)));
            }
            catch (FormatException)
            {
                // A catalog that isn't TOML names no library.
                catalog = null;
            }
        }
        else
        {
            catalog = folder.Length == 0 ? null : CatalogFor(root, PackageFile.FolderOf(folder), catalogs);
        }

        return catalogs[folder] = catalog;
    }

    /// <summary>The folder of the nearest settings file in the folder or above, which project paths are under; the root without one.</summary>
    private static string SettingsFolder(string root, string folder)
    {
        for (var current = folder; ; current = PackageFile.FolderOf(current))
        {
            if (File.Exists(Path.Combine(root, current, "settings.gradle")) || File.Exists(Path.Combine(root, current, "settings.gradle.kts")))
            {
                return current;
            }

            if (current.Length == 0)
            {
                return "";
            }
        }
    }

    [GeneratedRegex(@"^([^:\s'""$]+):([^:\s'""$]+)(?::([^:\s@'""]+))?(?::[^:\s@]+)?(?:@\w+)?$")]
    private static partial Regex Coordinate();

    /// <summary>A version catalog's libraries and bundles, by the accessor Gradle makes of each alias (<c>-</c>, <c>_</c> and <c>.</c> all become <c>.</c>).</summary>
    private sealed class Catalog
    {
        private readonly Dictionary<string, (string Module, string? Version)> _libraries = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<string>> _bundles = new(StringComparer.Ordinal);

        public Catalog(TomlValue toml)
        {
            var versions = (toml["versions"]?.Table ?? []).ToDictionary(x => x.Key, x => Version(x.Value), StringComparer.Ordinal);
            foreach (var (alias, value) in toml["libraries"]?.Table ?? [])
            {
                if (value.String is { } text && Coordinate().Match(text) is { Success: true } match)
                {
                    _libraries[Accessor(alias)] = ($"{match.Groups[1].Value}:{match.Groups[2].Value}", match.Groups[3].Success ? match.Groups[3].Value : null);
                }
                else if (value.Table is not null)
                {
                    var module = value["module"]?.String ?? (value["group"]?.String is { } group && value["name"]?.String is { } name ? $"{group}:{name}" : null);
                    if (module is null)
                    {
                        continue;
                    }

                    var version = value["version.ref"]?.String is { } reference ? versions.GetValueOrDefault(reference) : value["version"] is { } written ? Version(written) : null;
                    _libraries[Accessor(alias)] = (module, version);
                }
            }

            foreach (var (alias, value) in toml["bundles"]?.Table ?? [])
            {
                _bundles[Accessor(alias)] = (value.Array ?? []).Select(x => x.String).OfType<string>().Select(Accessor).ToList();
            }
        }

        /// <summary>What an accessor's names (<c>spring.web</c>, <c>bundles.web</c>) give: a library, a bundle's libraries, or nothing (<c>plugins.x</c>, <c>versions.x</c>).</summary>
        public IEnumerable<(string Module, string? Version)> Libraries(IReadOnlyList<string> names)
        {
            if (names.Count == 0 || names[0] is "plugins" or "versions")
            {
                return [];
            }

            if (names[0] == "bundles")
            {
                return _bundles.GetValueOrDefault(string.Join('.', names.Skip(1))) is { } bundle ? bundle.Where(_libraries.ContainsKey).Select(x => _libraries[x]).ToList() : [];
            }

            // libs.spring.web.get() and the like end in a call that isn't part of the alias.
            for (var count = names.Count; count > 0; count--)
            {
                if (_libraries.TryGetValue(string.Join('.', names.Take(count)), out var library))
                {
                    return [library];
                }
            }

            return [];
        }

        private static string Accessor(string alias) => alias.Replace('-', '.').Replace('_', '.');

        private static string? Version(TomlValue value) => value.String ?? value["strictly"]?.String ?? value["require"]?.String ?? value["prefer"]?.String;
    }

    private enum TokenKind
    {
        Name,
        String,
        Punctuation,
        Other
    }

    private sealed record Token(TokenKind Kind, string Text, int Line);

    /// <summary>
    /// A Groovy or Kotlin build script as tokens: names, strings (their text, with any <c>$</c> template as written), and
    /// punctuation, each with its line; comments dropped.
    /// </summary>
    private static List<Token> Lex(string text)
    {
        var tokens = new List<Token>();
        var line = 1;
        for (var i = 0; i < text.Length;)
        {
            var c = text[i];
            if (c == '\n')
            {
                line++;
                i++;
            }
            else if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n')
                {
                    i++;
                }
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
            {
                var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                end = end < 0 ? text.Length : end + 2;
                line += text.AsSpan(i, end - i).Count('\n');
                i = end;
            }
            else if (c is '"' or '\'')
            {
                var triple = i + 2 < text.Length && text[i + 1] == c && text[i + 2] == c;
                var quote = triple ? new string(c, 3) : c.ToString();
                var start = i + quote.Length;
                var end = start;
                while (end < text.Length && !text.AsSpan(end).StartsWith(quote) && (triple || text[end] != '\n'))
                {
                    end += text[end] == '\\' ? 2 : 1;
                }

                end = Math.Min(end, text.Length);
                tokens.Add(new Token(TokenKind.String, text[start..end], line));
                line += text.AsSpan(start, end - start).Count('\n');
                i = Math.Min(text.Length, end + quote.Length);
            }
            else if (char.IsLetter(c) || c is '_' or '$')
            {
                var start = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] is '_' or '$'))
                {
                    i++;
                }

                tokens.Add(new Token(TokenKind.Name, text[start..i], line));
            }
            else if (char.IsDigit(c))
            {
                var start = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '.'))
                {
                    i++;
                }

                tokens.Add(new Token(TokenKind.Other, text[start..i], line));
            }
            else
            {
                tokens.Add(new Token(TokenKind.Punctuation, c.ToString(), line));
                i++;
            }
        }

        return tokens;
    }
}
