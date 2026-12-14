using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

namespace Intent.Modules.Common.DriftEngine.Stacks.Nuxt;

/// <summary>
/// A Nuxt app as Nuxt lays it out, found by its <c>nuxt.config</c> file: its root, its source folder (Nuxt 4's <c>app/</c>, else
/// the root, or the <c>srcDir</c> its config writes), its <c>server/</c> and <c>shared/</c> folders. Nuxt's build writes its
/// path aliases and the imports its auto-imports make to a generated <c>.nuxt</c> folder, which isn't committed, so nothing
/// in the code states them: the TypeScript reader takes both from here, as Nuxt's documented defaults and the folders the
/// config adds under <c>imports.dirs</c>. A Nitro app (a <c>nitro.config</c> file) is one with a server folder only.
/// </summary>
public sealed class NuxtProject : IAutoImports
{
    private static readonly string[] NuxtConfigs = ["nuxt.config.ts", "nuxt.config.js", "nuxt.config.mjs", "nuxt.config.mts"];
    private static readonly string[] NitroConfigs = ["nitro.config.ts", "nitro.config.js", "nitro.config.mjs", "nitro.config.mts"];
    private static readonly string[] Extensions = [".ts", ".js", ".mjs", ".mts", ".tsx", ".jsx", ".vue"];

    private readonly IReadOnlyList<string> _globs;

    private NuxtProject(string root, string source, string server, bool nuxt, IReadOnlyList<string> importDirs, IReadOnlyDictionary<string, string> presets)
    {
        Root = root;
        Source = source;
        Server = server;
        IsNuxt = nuxt;
        ImportDirs = importDirs.Where(x => !x.Contains('*')).ToList();
        _globs = importDirs.Where(x => x.Contains('*')).ToList();
        Presets = presets;
    }

    /// <summary>The folder its config is in, relative to the output folder: empty for the output folder itself.</summary>
    public string Root { get; }

    /// <summary>Its source folder, where its pages, layouts, components, composables and utils are.</summary>
    public string Source { get; }

    /// <summary>Its server's folder: <c>server/</c> under a Nuxt app's root, a Nitro app's <c>srcDir</c>.</summary>
    public string Server { get; }

    /// <summary>It is a Nuxt app, with a front end; a Nitro app is a server only.</summary>
    public bool IsNuxt { get; }

    /// <summary>The <c>shared/</c> folder Nuxt 4 auto-imports into both sides.</summary>
    public string Shared => Join(Root, "shared");

    /// <summary>The folders and files <c>imports.dirs</c> adds to the app's auto-imports, relative to the output folder.</summary>
    public IReadOnlyList<string> ImportDirs { get; }

    /// <summary>What <c>imports.imports</c> adds by name: each name and the file it is imported from.</summary>
    public IReadOnlyDictionary<string, string> Presets { get; }

    /// <summary>A Nuxt app's templates see its auto-imports.</summary>
    public bool InTemplates => true;

    /// <summary>The file is the app's: under its root.</summary>
    public bool Holds(string file) => Root.Length == 0 || file.StartsWith(Root + "/", StringComparison.Ordinal);

    /// <summary>The file is its server's code.</summary>
    public bool IsServer(string file) => file.StartsWith(Server + "/", StringComparison.Ordinal);

    /// <summary>
    /// Nuxt's aliases, each a prefix and the folder it stands for: <c>~</c> and <c>@</c> the source folder, <c>~~</c> and
    /// <c>@@</c> the root, <c>#shared</c> the shared folder and <c>#server</c> the server's.
    /// </summary>
    public IEnumerable<(string Prefix, string Folder)> Aliases =>
        IsNuxt
            ? [("~~/", Root), ("@@/", Root), ("~/", Source), ("@/", Source), ("#shared/", Shared), ("#server/", Server)]
            : [("~/", Server), ("#shared/", Shared)];

    /// <summary>
    /// Whether what <paramref name="module"/> exports is in scope in <paramref name="user"/> with no import: on the server's
    /// side, <c>server/utils</c>; on the app's, its <c>composables</c> and <c>utils</c> and the folders <c>imports.dirs</c> adds;
    /// on both, <c>shared/utils</c> and <c>shared/types</c>. A folder's top-level files and its subfolders' <c>index</c> files
    /// are scanned, as Nuxt scans them.
    /// </summary>
    public bool AutoImports(string module, string user)
    {
        if (module == user || !Holds(module) || !Holds(user))
        {
            return false;
        }

        // Only what the app builds sees them: its source folder, its server and shared/, never a service worker beside them.
        var app = IsNuxt && (Source.Length == 0 || user.StartsWith(Source + "/", StringComparison.Ordinal));
        var shared = user.StartsWith(Shared + "/", StringComparison.Ordinal);
        if (!app && !shared && !IsServer(user))
        {
            return false;
        }

        if (TopLevel(module, Join(Shared, "utils")) || TopLevel(module, Join(Shared, "types")))
        {
            return true;
        }

        if (IsServer(user))
        {
            return TopLevel(module, Join(Server, "utils"));
        }

        return app && (TopLevel(module, Join(Source, "composables")) || TopLevel(module, Join(Source, "utils"))
                          || ImportDirs.Any(x => module == x || !HasExtension(x) && TopLevel(module, x))
                          || _globs.Any(x => CodeScope.GlobMatches(x, module))
                          || Presets.Values.Contains(module));
    }

    /// <summary>The Nuxt or Nitro apps the files are in, each found by the config file in a folder at or above one of them.</summary>
    internal static IReadOnlyList<NuxtProject> Find(string root, IEnumerable<string> files)
    {
        var folders = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            for (var folder = Folder(file); folder is not null && folders.Add(folder); folder = folder.Length == 0 ? null : Folder(folder))
            {
            }
        }

        var projects = new List<NuxtProject>();
        foreach (var folder in folders.OrderBy(x => x.Length))
        {
            var full = Path.Combine(root, folder);
            if (NuxtConfigs.Select(x => Path.Combine(full, x)).FirstOrDefault(File.Exists) is { } nuxt)
            {
                projects.Add(Read(root, folder, nuxt, isNuxt: true));
            }
            else if (NitroConfigs.Select(x => Path.Combine(full, x)).FirstOrDefault(File.Exists) is { } nitro)
            {
                projects.Add(Read(root, folder, nitro, isNuxt: false));
            }
        }

        return projects;
    }

    /// <summary>
    /// The app its config describes. The config is read for the literal values it writes (<c>srcDir</c>, <c>serverDir</c>,
    /// <c>imports.dirs</c>, <c>imports.imports</c>' names), not run.
    /// </summary>
    private static NuxtProject Read(string root, string folder, string config, bool isNuxt)
    {
        var text = File.ReadAllText(config);
        var full = Path.Combine(root, folder);
        var srcDir = Literal(text, "srcDir");
        string source;
        if (!isNuxt)
        {
            source = Join(folder, srcDir ?? "");
        }
        else if (srcDir is not null)
        {
            source = Join(folder, srcDir);
        }
        else
        {
            // Nuxt 4 puts the app in app/; a project laid out as Nuxt 3 did, with pages or app.vue at its root, keeps the root.
            var legacy = File.Exists(Path.Combine(full, "app.vue")) || Directory.Exists(Path.Combine(full, "pages"));
            source = !legacy && Directory.Exists(Path.Combine(full, "app")) ? Join(folder, "app") : folder;
        }

        var server = isNuxt ? Join(folder, Literal(text, "serverDir") ?? "server") : source;
        var dirs = new List<string>();
        var presets = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Block(text, "imports") is { } imports)
        {
            if (Regex.Match(imports, @"\bdirs\s*:\s*\[(?<items>[^\]]*)\]") is { Success: true } listed)
            {
                foreach (Match item in Strings.Matches(listed.Groups["items"].Value))
                {
                    dirs.Add(Join(source, item.Groups["text"].Value));
                }
            }

            foreach (Match preset in Regex.Matches(imports, @"\bname\s*:\s*(['""`])(?<name>[^'""`]+)\1\s*,\s*from\s*:\s*(['""`])(?<from>[^'""`]+)\3"))
            {
                var from = preset.Groups["from"].Value;
                var resolved = from.StartsWith("~/", StringComparison.Ordinal) || from.StartsWith("@/", StringComparison.Ordinal) ? Join(source, from[2..])
                    : from.StartsWith("./", StringComparison.Ordinal) || from.StartsWith("../", StringComparison.Ordinal) ? Join(source, from)
                    : null;
                if (resolved is not null && Extensions.Select(x => resolved + x).Prepend(resolved).FirstOrDefault(x => File.Exists(Path.Combine(root, x))) is { } file)
                {
                    presets[preset.Groups["name"].Value] = file.Replace('\\', '/');
                }
            }
        }

        return new NuxtProject(folder, source, server, isNuxt, dirs, presets);
    }

    private static readonly Regex Strings = new(@"(['""`])(?<text>[^'""`]*)\1");

    /// <summary>The string a property of the config's is set to, where it is written as a literal: <c>srcDir: 'src'</c>.</summary>
    private static string? Literal(string text, string property) =>
        Regex.Match(text, $@"\b{property}\s*:\s*(['""`])(?<value>[^'""`]*)\1") is { Success: true } match ? match.Groups["value"].Value : null;

    /// <summary>The object a property of the config is set to, as written between its braces: <c>imports: { ... }</c>.</summary>
    private static string? Block(string text, string property)
    {
        var match = Regex.Match(text, $@"\b{property}\s*:\s*\{{");
        if (!match.Success)
        {
            return null;
        }

        var depth = 0;
        for (var i = match.Index + match.Length - 1; i < text.Length; i++)
        {
            depth += text[i] switch { '{' => 1, '}' => -1, _ => 0 };
            if (depth == 0)
            {
                return text[(match.Index + match.Length)..i];
            }
        }

        return null;
    }

    /// <summary>A file in the folder, or a subfolder's <c>index</c>: what Nuxt's auto-imports scan.</summary>
    private static bool TopLevel(string module, string folder)
    {
        var prefix = folder.Length == 0 ? "" : folder + "/";
        if (!module.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var parts = module[prefix.Length..].Split('/');
        return parts.Length == 1 || parts.Length == 2 && parts[1].StartsWith("index.", StringComparison.Ordinal);
    }

    private static bool HasExtension(string path) => Extensions.Any(x => path.EndsWith(x, StringComparison.OrdinalIgnoreCase));

    internal static string Join(string folder, string relative)
    {
        var parts = folder.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        foreach (var part in relative.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == "..")
            {
                if (parts.Count > 0)
                {
                    parts.RemoveAt(parts.Count - 1);
                }
            }
            else if (part != ".")
            {
                parts.Add(part);
            }
        }

        return string.Join("/", parts);
    }

    private static string? Folder(string path) => path.LastIndexOf('/') is var i and >= 0 ? path[..i] : path.Length == 0 ? null : "";
}

/// <summary>The Nuxt and Nitro apps in scope, kept on the graph by the TypeScript reader that found them.</summary>
public sealed class NuxtProjects(IReadOnlyList<NuxtProject> projects)
{
    public IReadOnlyList<NuxtProject> All { get; } = projects;

    /// <summary>The app a file is in: the one whose root is nearest above it.</summary>
    public NuxtProject? For(string file) => All.Where(x => x.Holds(file)).MaxBy(x => x.Root.Length);

    public static NuxtProjects? Of(CodeGraph graph) => graph.Get<NuxtProjects>();
}
