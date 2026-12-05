using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;

/// <summary>
/// Python's package files (PyPI's), each requirement where it is written:
/// <list type="bullet">
/// <item>A requirements file (<c>requirements.txt</c>, <c>requirements-dev.txt</c>, <c>dev-requirements.txt</c>, any
/// <c>.txt</c> in a <c>requirements</c> folder), and any other a <c>-r</c> line includes.</item>
/// <item><c>pyproject.toml</c>: <c>[project]</c>'s <c>dependencies</c> and <c>optional-dependencies</c>,
/// <c>[dependency-groups]</c>, and Poetry's, uv's and PDM's dependency tables.</item>
/// <item><c>Pipfile</c>: <c>[packages]</c> and <c>[dev-packages]</c>.</item>
/// <item><c>setup.cfg</c>: <c>install_requires</c> and <c>extras_require</c>.</item>
/// </list>
/// A requirement is a project where it names a local path (<c>-e ../core</c>, <c>{ path = "../core" }</c>, a uv workspace
/// member). <c>[build-system] requires</c> lists tools, a constraints file only versions, and a lock file lists what no one
/// wrote, so none is read. <c>setup.py</c> is code, not read.
/// </summary>
public sealed partial class PythonPackages : IPackageFiles
{
    private static readonly string[] ProjectFiles = ["pyproject.toml", "setup.cfg", "setup.py"];

    public string Name => "PyPI";

    public bool Reads(string path)
    {
        var name = Path.GetFileName(path);
        return name.Equals("pyproject.toml", StringComparison.OrdinalIgnoreCase) || name.Equals("Pipfile", StringComparison.Ordinal)
               || name.Equals("setup.cfg", StringComparison.OrdinalIgnoreCase) || IsRequirements(path);
    }

    private static bool IsRequirements(string path) =>
        path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
        && (Path.GetFileName(path).Contains("requirements", StringComparison.OrdinalIgnoreCase)
            || Path.GetFileName(PackageFile.FolderOf(path)).Equals("requirements", StringComparison.OrdinalIgnoreCase));

    public void Read(string root, IReadOnlyList<string> files, CodeGraph graph)
    {
        var given = files.ToHashSet(StringComparer.Ordinal);
        var queue = new Queue<string>(files);
        var done = new HashSet<string>(StringComparer.Ordinal);
        while (queue.TryDequeue(out var file))
        {
            if (!done.Add(file))
            {
                continue;
            }

            try
            {
                var text = PackageFile.ReadText(root, file);
                var name = Path.GetFileName(file);
                var dependencies = new List<DependencyNode>();
                if (name.Equals("pyproject.toml", StringComparison.OrdinalIgnoreCase))
                {
                    PyProject(root, file, Toml.Parse(text), given, dependencies);
                }
                else if (name.Equals("Pipfile", StringComparison.Ordinal))
                {
                    var toml = Toml.Parse(text);
                    Table(root, file, toml["packages"], given, dependencies, []);
                    Table(root, file, toml["dev-packages"], given, dependencies, []);
                }
                else if (name.Equals("setup.cfg", StringComparison.OrdinalIgnoreCase))
                {
                    SetupCfg(root, file, text, given, dependencies);
                }
                else
                {
                    foreach (var included in Requirements(root, file, text, given, dependencies))
                    {
                        if (File.Exists(Path.Combine(root, included)))
                        {
                            queue.Enqueue(included);
                        }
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

    /// <summary>A requirements file's requirements; the files its <c>-r</c> lines include, to read too.</summary>
    private static List<string> Requirements(string root, string file, string text, IReadOnlySet<string> given, List<DependencyNode> dependencies)
    {
        var folder = PackageFile.FolderOf(file);
        var included = new List<string>();
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var number = i + 1;
            var line = lines[i].TrimEnd('\r');
            while (line.EndsWith('\\') && i + 1 < lines.Length)
            {
                line = line[..^1] + lines[++i].TrimEnd('\r');
            }

            line = Comment().Replace(line, "").Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (Option().Match(line) is { Success: true } option)
            {
                var value = option.Groups[2].Value.Trim();
                switch (option.Groups[1].Value)
                {
                    case "-r" or "--requirement":
                        included.Add(PackageFile.Resolve(root, folder, value));
                        break;
                    case "-e" or "--editable":
                        Add(root, file, folder, value, number, given, dependencies);
                        break;
                }

                continue;
            }

            if (!line.StartsWith('-'))
            {
                Add(root, file, folder, line, number, given, dependencies);
            }
        }

        return included;
    }

    /// <summary>One requirement as written: a local path, a VCS or URL requirement, or a name with its version.</summary>
    private static void Add(string root, string file, string folder, string requirement, int line, IReadOnlySet<string> given, List<DependencyNode> dependencies)
    {
        var at = new Span(file, line);
        requirement = Hash().Replace(requirement, "").Trim();
        if (requirement.Contains("#egg=", StringComparison.Ordinal))
        {
            dependencies.Add(new DependencyNode("package", requirement[(requirement.IndexOf("#egg=", StringComparison.Ordinal) + 5)..].Split('&', '[')[0], null, at));
            return;
        }

        if (requirement.StartsWith('.') || requirement.StartsWith('/') || requirement.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            var path = requirement.StartsWith("file:", StringComparison.OrdinalIgnoreCase) ? requirement[5..].TrimStart('/') : requirement;
            dependencies.Add(new DependencyNode("project", Project(root, folder, path.Split('[')[0], given), null, at));
            return;
        }

        // A URL with no #egg= names no package.
        if (UrlFirst().IsMatch(requirement) || Requirement().Match(requirement) is not { Success: true } match)
        {
            return;
        }

        var name = match.Groups["name"].Value;
        var rest = match.Groups["rest"].Value.Trim();
        if (rest.StartsWith('@'))
        {
            var url = rest[1..].Trim().Split(';')[0].Trim();
            dependencies.Add(url.StartsWith("file:", StringComparison.OrdinalIgnoreCase)
                ? new DependencyNode("project", Project(root, folder, url[5..].TrimStart('/'), given), null, at)
                : new DependencyNode("package", name, null, at));
            return;
        }

        var version = rest.Split(';')[0].Trim().Trim('(', ')').Trim();
        dependencies.Add(new DependencyNode("package", name, version.Length == 0 ? null : version, at));
    }

    /// <summary>A local path's project: its folder's <c>pyproject.toml</c>, <c>setup.cfg</c> or <c>setup.py</c>, else the folder.</summary>
    private static string Project(string root, string folder, string path, IReadOnlySet<string> given) =>
        PackageFile.ProjectIn(PackageFile.Resolve(root, folder, path), given, ProjectFiles);

    private static void PyProject(string root, string file, TomlValue toml, IReadOnlySet<string> given, List<DependencyNode> dependencies)
    {
        var folder = PackageFile.FolderOf(file);

        // uv's sources make a requirement a local project: a path, or a workspace member.
        var local = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, source) in toml["tool.uv.sources"]?.Table ?? [])
        {
            if (source["path"]?.String is { } path)
            {
                local[name] = Project(root, folder, path, given);
            }
            else if (source["workspace"]?.Raw == "true")
            {
                local[name] = null;
            }
        }

        void Strings(TomlValue? list)
        {
            foreach (var item in list?.Array ?? [])
            {
                if (item.String is not { } requirement)
                {
                    continue;
                }

                var count = dependencies.Count;
                Add(root, file, folder, requirement, item.Line, given, dependencies);
                if (dependencies.Count > count && dependencies[^1] is { Kind: "package" } added && local.TryGetValue(added.Name, out var project))
                {
                    dependencies[^1] = new DependencyNode("project", project ?? added.Name, null, added.At);
                }
            }
        }

        Strings(toml["project.dependencies"]);
        foreach (var (_, extra) in toml["project.optional-dependencies"]?.Table ?? [])
        {
            Strings(extra);
        }

        foreach (var (_, group) in toml["dependency-groups"]?.Table ?? [])
        {
            Strings(group);
        }

        Strings(toml["tool.uv.dev-dependencies"]);
        foreach (var (_, group) in toml["tool.pdm.dev-dependencies"]?.Table ?? [])
        {
            Strings(group);
        }

        Table(root, file, toml["tool.poetry.dependencies"], given, dependencies, ["python"]);
        Table(root, file, toml["tool.poetry.dev-dependencies"], given, dependencies, []);
        foreach (var (_, group) in toml["tool.poetry.group"]?.Table ?? [])
        {
            Table(root, file, group["dependencies"], given, dependencies, []);
        }
    }

    /// <summary>
    /// A table of requirements by name (Poetry's, a Pipfile's): each a version, or a table with a <c>version</c>, a
    /// <c>path</c> (a project) or a <c>git</c> URL; or an array of those, for several Python versions.
    /// </summary>
    private static void Table(string root, string file, TomlValue? table, IReadOnlySet<string> given, List<DependencyNode> dependencies, string[] skip)
    {
        foreach (var (name, value) in table?.Table ?? [])
        {
            if (skip.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var first = value.Array is { Count: > 0 } array ? array[0] : value;
            var at = new Span(file, value.Line);
            if (first["path"]?.String is { } path)
            {
                dependencies.Add(new DependencyNode("project", Project(root, PackageFile.FolderOf(file), path, given), null, at));
                continue;
            }

            var version = first.String ?? first["version"]?.String;
            dependencies.Add(new DependencyNode("package", name, version is null or "*" ? null : version, at));
        }
    }

    /// <summary>setup.cfg's <c>[options] install_requires</c> and <c>[options.extras_require]</c>: a requirement a line, below its key.</summary>
    private static void SetupCfg(string root, string file, string text, IReadOnlySet<string> given, List<DependencyNode> dependencies)
    {
        var folder = PackageFile.FolderOf(file);
        string? section = null;
        var reading = false;
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i].TrimEnd('\r');
            var line = raw.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
                reading = false;
                continue;
            }

            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
            {
                continue;
            }

            var continued = raw.Length > 0 && char.IsWhiteSpace(raw[0]);
            if (!continued)
            {
                var equals = line.IndexOfAny(['=', ':']);
                var key = equals < 0 ? line : line[..equals].Trim();
                reading = section == "options" && key == "install_requires" || section == "options.extras_require" && equals > 0;
                var value = equals < 0 ? "" : line[(equals + 1)..].Trim();
                if (!reading || value.Length == 0)
                {
                    continue;
                }

                line = value;
            }
            else if (!reading)
            {
                continue;
            }

            Add(root, file, folder, line, i + 1, given, dependencies);
        }
    }

    [GeneratedRegex(@"(^|\s)#.*$")]
    private static partial Regex Comment();

    [GeneratedRegex(@"^(-r|--requirement|-c|--constraint|-e|--editable|-[a-zA-Z]|--[a-z-]+)(?:\s*=?\s*)(.*)$")]
    private static partial Regex Option();

    [GeneratedRegex(@"\s--hash[=\s]\S+")]
    private static partial Regex Hash();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9+.-]*://")]
    private static partial Regex UrlFirst();

    /// <summary>A PEP 508 requirement: its name, extras, then its version or URL and markers.</summary>
    [GeneratedRegex(@"^(?<name>[A-Za-z0-9](?:[A-Za-z0-9._-]*[A-Za-z0-9])?)\s*(?:\[[^\]]*\])?\s*(?<rest>.*)$")]
    private static partial Regex Requirement();
}
