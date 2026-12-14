using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Nuxt;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

namespace Intent.Modules.Common.DriftEngine.Stacks.Vite;

/// <summary>
/// A Vite project as its <c>vite.config</c> lays it out, found by that file in a folder at or above the code. The plugins a
/// Vite app registers state what a plain app writes in code: vue-router's file-based routing (<c>vue-router/vite</c>, or
/// <c>unplugin-vue-router/vite</c> before vue-router 5) makes each page file a route, <c>unplugin-auto-import</c> makes the
/// exports of the folders it scans global, <c>unplugin-vue-components</c> registers the components in its folders, and
/// <c>unplugin-vue-markdown</c> compiles Markdown into Vue components. The config is read from TypeScript's tree of it for the
/// values it writes (a plugin's options as literals, a path built from the config's own folder), never run. It is read whether
/// or not the Drift Scope puts it in scope, as <c>tsconfig.json</c> and <c>nuxt.config</c> are: it is configuration.
/// </summary>
public sealed class ViteProject
{
    internal static readonly string[] ConfigNames = ["vite.config.ts", "vite.config.mts", "vite.config.cts", "vite.config.js", "vite.config.mjs", "vite.config.cjs"];

    private ViteProject(string root, string config, VueFileRouting? routing, ViteAutoImport? autoImport, ViteComponents? components, bool markdown)
    {
        Root = root;
        Config = config;
        Routing = routing;
        AutoImport = autoImport;
        Components = components;
        Markdown = markdown;
    }

    /// <summary>The folder its config is in, relative to the output folder: empty for the output folder itself.</summary>
    public string Root { get; }

    /// <summary>Its config file, relative to the output folder.</summary>
    public string Config { get; }

    /// <summary>vue-router's file-based routing, when the config registers it.</summary>
    public VueFileRouting? Routing { get; }

    /// <summary><c>unplugin-auto-import</c>'s scanned folders, when the config registers it.</summary>
    public ViteAutoImport? AutoImport { get; }

    /// <summary><c>unplugin-vue-components</c>' component folders, when the config registers it.</summary>
    public ViteComponents? Components { get; }

    /// <summary><c>unplugin-vue-markdown</c> compiles Markdown files into Vue components.</summary>
    public bool Markdown { get; }

    /// <summary>The file is the project's: under its root.</summary>
    public bool Holds(string file) => Root.Length == 0 || file.StartsWith(Root + "/", StringComparison.Ordinal);

    /// <summary>
    /// The Markdown files the project compiles into Vue components, as folders: the routes folders when the router's
    /// <c>extensions</c> name <c>.md</c>, and <c>unplugin-vue-components</c>' folders when its <c>extensions</c> name <c>md</c>,
    /// each with why. None without <c>unplugin-vue-markdown</c>, which is what compiles them.
    /// </summary>
    public IEnumerable<(string Folder, string Why)> MarkdownFolders()
    {
        if (!Markdown)
        {
            yield break;
        }

        if (Routing is { } routing && routing.Extensions.Contains(".md", StringComparer.OrdinalIgnoreCase))
        {
            foreach (var folder in routing.Folders)
            {
                yield return (folder.Folder, $"{Config}: vue-router's file-based routing routes the .md pages in {folder.Folder} (extensions '.md'), which unplugin-vue-markdown compiles");
            }
        }

        if (Components is { } components && components.Extensions.Contains("md", StringComparer.OrdinalIgnoreCase))
        {
            foreach (var folder in components.Folders)
            {
                yield return (folder, $"{Config}: unplugin-vue-components registers the .md components in {folder} (extensions 'md'), which unplugin-vue-markdown compiles");
            }
        }
    }

    /// <summary>The Vite configs in the folders at or above any of the files, each the nearest folder's first config name.</summary>
    internal static IReadOnlyList<string> Find(string root, IEnumerable<string> files)
    {
        var folders = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            for (var folder = Folder(file); folder is not null && folders.Add(folder); folder = folder.Length == 0 ? null : Folder(folder))
            {
            }
        }

        var configs = new List<string>();
        foreach (var folder in folders.OrderBy(x => x, StringComparer.Ordinal))
        {
            if (ConfigNames.Select(x => folder.Length == 0 ? x : $"{folder}/{x}").FirstOrDefault(x => File.Exists(Path.Combine(root, x))) is { } config)
            {
                configs.Add(config);
            }
        }

        return configs;
    }

    /// <summary>The project its config's tree describes.</summary>
    internal static ViteProject Read(TypeScriptFile config)
    {
        var root = Folder(config.Path) ?? "";
        var plugins = new Plugins(config, root);
        var routing = plugins.Call("vue-router/vite", "unplugin-vue-router/vite") is { } router ? VueFileRouting.Read(router, plugins) : null;
        var autoImport = plugins.Call("unplugin-auto-import/vite") is { } imports ? ViteAutoImport.Read(imports, plugins, root) : null;
        var components = plugins.Call("unplugin-vue-components/vite") is { } registered ? ViteComponents.Read(registered, plugins) : null;
        return new ViteProject(root, config.Path, routing, autoImport, components, plugins.Call("unplugin-vue-markdown/vite") is not null);
    }

    private static string? Folder(string path) => path.LastIndexOf('/') is var i and >= 0 ? path[..i] : path.Length == 0 ? null : "";
}

/// <summary>The Vite projects in scope, kept on the graph by the TypeScript reader that found them.</summary>
public sealed class ViteProjects(IReadOnlyList<ViteProject> projects)
{
    public IReadOnlyList<ViteProject> All { get; } = projects;

    /// <summary>The project a file is in: the one whose root is nearest above it.</summary>
    public ViteProject? For(string file) => All.Where(x => x.Holds(file)).MaxBy(x => x.Root.Length);

    public static ViteProjects? Of(CodeGraph graph) => graph.Get<ViteProjects>();
}

/// <summary>
/// vue-router's file-based routing as a Vite config sets it up: the folders whose files are pages (<c>routesFolder</c>, by
/// default <c>src/pages</c>; an object's <c>src</c>, with the <c>path</c> its routes are prefixed with), the extensions a page
/// file has (<c>extensions</c>, by default <c>.vue</c>), and the globs it leaves out (<c>exclude</c>).
/// </summary>
public sealed class VueFileRouting
{
    private VueFileRouting(IReadOnlyList<(string Folder, string Prefix)> folders, IReadOnlyList<string> extensions, IReadOnlyList<string> exclude)
    {
        Folders = folders;
        Extensions = extensions;
        Exclude = exclude;
    }

    /// <summary>Each routes folder, relative to the output folder, and the path its routes start with (empty for none).</summary>
    public IReadOnlyList<(string Folder, string Prefix)> Folders { get; }

    /// <summary>The extensions a page file has, with their dot.</summary>
    public IReadOnlyList<string> Extensions { get; }

    /// <summary>The globs of files in a routes folder that aren't pages, relative to the folder.</summary>
    public IReadOnlyList<string> Exclude { get; }

    /// <summary>
    /// The routes folder a file is a page of and its path in that folder without its extension (<c>hi/[name]</c>), or null when
    /// it isn't a page: outside every routes folder, of another extension, or excluded.
    /// </summary>
    public (string Folder, string Prefix, string Relative)? PageOf(string file)
    {
        foreach (var (folder, prefix) in Folders.OrderByDescending(x => x.Folder.Length))
        {
            var start = folder.Length == 0 ? "" : folder + "/";
            if (!file.StartsWith(start, StringComparison.Ordinal))
            {
                continue;
            }

            var relative = file[start.Length..];
            if (Extensions.FirstOrDefault(x => relative.EndsWith(x, StringComparison.OrdinalIgnoreCase)) is not { } extension
                || Exclude.Any(x => CodeScope.GlobMatches(x, relative) || CodeScope.GlobMatches(x, file)))
            {
                return null;
            }

            return (folder, prefix, relative[..^extension.Length]);
        }

        return null;
    }

    internal static VueFileRouting Read(PluginCall router, Plugins plugins)
    {
        var folders = new List<(string, string)>();
        var option = router.Option("routesFolder");
        foreach (var item in option is null ? [] : option.Is("ArrayLiteralExpression") ? option.List("elements") : [option])
        {
            if (plugins.PathOf(item) is { } path)
            {
                folders.Add((path, ""));
            }
            else if (item.Is("ObjectLiteralExpression") && plugins.PathOf(PluginCall.Property(item, "src")) is { } src)
            {
                folders.Add((src, plugins.StringOf(PluginCall.Property(item, "path")) ?? ""));
            }
        }

        if (option is null)
        {
            folders.Add((plugins.Resolve("src/pages"), ""));
        }

        var extensions = plugins.Strings(router.Option("extensions")) ?? [".vue"];
        return new VueFileRouting(folders, extensions.Select(x => x.StartsWith('.') ? x : "." + x).ToList(), plugins.Strings(router.Option("exclude")) ?? []);
    }
}

/// <summary>
/// <c>unplugin-auto-import</c> as a Vite config sets it up: the exports of the folders its <c>dirs</c> scan are in scope with
/// no import in the files its <c>include</c> covers, and, with <c>vueTemplate: true</c>, in their Vue templates too. A folder
/// is scanned as unimport scans it: its own modules and its subfolders' <c>index</c> files; a glob (<c>src/composables/**</c>)
/// takes every module it matches. Its <c>imports</c> presets of the project's own modules (<c>{ './src/api': ['getUser'] }</c>)
/// add those names; presets of packages name nothing in scope.
/// </summary>
public sealed class ViteAutoImport : IAutoImports
{
    private static readonly string[] Extensions = [".ts", ".tsx", ".js", ".jsx", ".mjs", ".cjs", ".mts", ".cts"];

    /// <summary>The plugin's default <c>include</c>: JavaScript and TypeScript, Vue, Svelte and Astro files.</summary>
    private static readonly Regex[] DefaultInclude =
        [new(@"\.[jt]sx?$"), new(@"\.astro$"), new(@"\.vue$"), new(@"\.vue\?vue"), new(@"\.vue\.[tj]sx?\?vue"), new(@"\.svelte$")];

    private readonly string _root;
    private readonly IReadOnlyList<string> _dirs;
    private readonly IReadOnlyList<string> _globs;
    private readonly IReadOnlyList<Regex> _include;
    private readonly IReadOnlyList<string> _includeGlobs;

    private ViteAutoImport(string root, IReadOnlyList<string> dirs, bool inTemplates, IReadOnlyList<Regex> include, IReadOnlyList<string> includeGlobs, IReadOnlyDictionary<string, string> named)
    {
        _root = root;
        _dirs = dirs.Where(x => !x.Contains('*')).ToList();
        _globs = dirs.Where(x => x.Contains('*')).ToList();
        InTemplates = inTemplates;
        _include = include;
        _includeGlobs = includeGlobs;
        Named = named;
    }

    /// <summary>Whether Vue templates get the auto-imports too (<c>vueTemplate: true</c>).</summary>
    public bool InTemplates { get; }

    /// <summary>What its <c>imports</c> presets add by name from a module of the project's own, each name and the specifier as written.</summary>
    public IReadOnlyDictionary<string, string> Named { get; }

    /// <summary>The presets' names resolved to the in-scope files, set by the TypeScript reader that resolves their specifiers.</summary>
    public IReadOnlyDictionary<string, string> Presets { get; internal set; } = new Dictionary<string, string>();

    public bool AutoImports(string module, string user)
    {
        if (module == user || !Includes(user) || !Holds(module))
        {
            return false;
        }

        return _dirs.Any(x => TopLevel(module, x)) || _globs.Any(x => CodeScope.GlobMatches(x, module)) || Presets.Values.Contains(module);
    }

    /// <summary>The plugin transforms the file: under the project, and matched by its <c>include</c>.</summary>
    public bool Includes(string file)
    {
        if (!Holds(file))
        {
            return false;
        }

        var relative = _root.Length == 0 ? file : file[(_root.Length + 1)..];
        return _include.Any(x => x.IsMatch(file)) || _includeGlobs.Any(x => CodeScope.GlobMatches(x, relative) || CodeScope.GlobMatches(x, file));
    }

    private bool Holds(string file) => _root.Length == 0 || file.StartsWith(_root + "/", StringComparison.Ordinal);

    /// <summary>A module of the folder, or a subfolder's <c>index</c>: what unimport scans a folder for.</summary>
    private static bool TopLevel(string module, string folder)
    {
        var prefix = folder.Length == 0 ? "" : folder + "/";
        if (!module.StartsWith(prefix, StringComparison.Ordinal) || !Extensions.Any(x => module.EndsWith(x, StringComparison.OrdinalIgnoreCase)) || module.EndsWith(".d.ts", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var parts = module[prefix.Length..].Split('/');
        return parts.Length == 1 || parts.Length == 2 && parts[1].StartsWith("index.", StringComparison.Ordinal);
    }

    internal static ViteAutoImport Read(PluginCall plugin, Plugins plugins, string root)
    {
        var dirs = new List<string>();
        var option = plugin.Option("dirs");
        foreach (var item in option is null ? [] : option.Is("ArrayLiteralExpression") ? option.List("elements") : [option])
        {
            // A folder or glob, or { glob, types } in the plugin's newer form.
            var entry = item.Is("ObjectLiteralExpression") ? PluginCall.Property(item, "glob") : item;
            if (plugins.StringOf(entry) is { } dir)
            {
                dirs.Add(plugins.Resolve(dir));
            }
        }

        var include = new List<Regex>();
        var includeGlobs = new List<string>();
        var given = plugin.Option("include");
        if (given is null)
        {
            include.AddRange(DefaultInclude);
        }

        foreach (var item in given is null ? [] : given.Is("ArrayLiteralExpression") ? given.List("elements") : [given])
        {
            if (item.Is("RegularExpressionLiteral") && Plugins.RegexOf(item) is { } pattern)
            {
                include.Add(pattern);
            }
            else if (plugins.StringOf(item) is { } glob)
            {
                includeGlobs.Add(glob.StartsWith("./", StringComparison.Ordinal) ? glob[2..] : glob);
            }
        }

        // imports: ['vue', { './src/api': ['getUser'] }]: what a preset object names from a module of the project's own.
        var named = new Dictionary<string, string>(StringComparer.Ordinal);
        var imports = plugin.Option("imports");
        foreach (var preset in imports is null ? [] : imports.Is("ArrayLiteralExpression") ? imports.List("elements") : [imports])
        {
            foreach (var entry in preset.Is("ObjectLiteralExpression") ? preset.List("properties").Where(x => x.Is("PropertyAssignment")) : [])
            {
                var module = entry["name"] is { } key ? TypeScriptReader.NameOf(key) : null;
                if (module is null || entry["initializer"] is not { Kind: "ArrayLiteralExpression" } names)
                {
                    continue;
                }

                foreach (var name in names.List("elements").Select(plugins.StringOf).OfType<string>())
                {
                    named.TryAdd(name, module);
                }
            }
        }

        return new ViteAutoImport(root, dirs, plugin.Option("vueTemplate") is { Kind: "TrueKeyword" }, include, includeGlobs, named);
    }
}

/// <summary>
/// <c>unplugin-vue-components</c> as a Vite config sets it up: the folders whose components it registers (<c>dirs</c>, by
/// default <c>src/components</c>) and the extensions a component file has (<c>extensions</c>, by default <c>vue</c>).
/// </summary>
public sealed class ViteComponents
{
    private ViteComponents(IReadOnlyList<string> folders, IReadOnlyList<string> extensions)
    {
        Folders = folders;
        Extensions = extensions;
    }

    /// <summary>The component folders, relative to the output folder.</summary>
    public IReadOnlyList<string> Folders { get; }

    /// <summary>The extensions a component file has, without their dot.</summary>
    public IReadOnlyList<string> Extensions { get; }

    internal static ViteComponents Read(PluginCall plugin, Plugins plugins)
    {
        var dirs = plugin.Option("dirs");
        var folders = dirs is null
            ? [plugins.Resolve("src/components")]
            : (dirs.Is("ArrayLiteralExpression") ? dirs.List("elements") : [dirs]).Select(plugins.PathOf).OfType<string>().ToList();
        var extensions = plugins.Strings(plugin.Option("extensions")) ?? ["vue"];
        return new ViteComponents(folders, extensions.Select(x => x.TrimStart('.')).ToList());
    }
}

/// <summary>The plugins a Vite config registers: each one's default import, and the call of it the config makes.</summary>
internal sealed class Plugins(TypeScriptFile config, string root)
{
    /// <summary>
    /// The call of the plugin a module's default export is: <c>import VueRouter from 'vue-router/vite'</c> then
    /// <c>VueRouter({ ... })</c>, wherever the config makes it (in <c>plugins</c>, inside another plugin's options, or in a
    /// config function's result). Null when the config doesn't import or call it.
    /// </summary>
    public PluginCall? Call(params string[] modules)
    {
        var local = config.Root.List("statements")
            .Where(x => x.Is("ImportDeclaration") && modules.Contains(x["moduleSpecifier"]?.Value, StringComparer.Ordinal))
            .Select(x => x["importClause"]?["name"]?.Value)
            .FirstOrDefault(x => x is not null);
        if (local is null)
        {
            return null;
        }

        var call = config.Root.Descendants().FirstOrDefault(x => x.Is("CallExpression") && x["expression"] is { Kind: "Identifier" } callee && callee.Value == local);
        return call is null ? null : new PluginCall(call.List("arguments").FirstOrDefault(x => x.Is("ObjectLiteralExpression")), this);
    }

    /// <summary>A path the config gives relative to the project's root, as a path relative to the output folder.</summary>
    public string Resolve(string path) => NuxtProject.Join(root, path.Replace('\\', '/'));

    /// <summary>
    /// A path option's value, relative to the output folder: a string, or one built from the config's own folder
    /// (<c>path.resolve(__dirname, 'src/pages')</c>, <c>fileURLToPath(new URL('./src/pages', import.meta.url))</c>). Null when
    /// the config computes it otherwise.
    /// </summary>
    public string? PathOf(TypeScriptNode? value)
    {
        value = Constant(value);
        if (StringOf(value) is { } written)
        {
            return Resolve(written);
        }

        if (value is { Kind: "CallExpression" } call)
        {
            var callee = call["expression"]?.Canonical;
            var arguments = call.List("arguments");
            if (callee is "fileURLToPath" or "url.fileURLToPath" && arguments is [{ Kind: "NewExpression" } url] && url["expression"]?.Value == "URL"
                && url.List("arguments") is [var relative, var baseUrl] && baseUrl.Canonical == "import.meta.url" && StringOf(relative) is { } given)
            {
                return Resolve(given);
            }

            if (callee is "path.resolve" or "path.join" or "resolve" or "join" or "node:path.resolve" && arguments.Count > 0
                && arguments[0].Canonical is "__dirname" or "import.meta.dirname" or "process.cwd()"
                && arguments.Skip(1).Select(StringOf).ToList() is { } parts && parts.All(x => x is not null))
            {
                return Resolve(string.Join("/", parts));
            }
        }

        return null;
    }

    /// <summary>A string the config writes, directly or through a <c>const</c> of its own.</summary>
    public string? StringOf(TypeScriptNode? value) => Constant(value) is { Kind: "StringLiteral" or "NoSubstitutionTemplateLiteral" } literal ? literal.Value : null;

    /// <summary>An option's strings: one string, or an array of them; null when the option isn't given or isn't written as strings.</summary>
    public IReadOnlyList<string>? Strings(TypeScriptNode? value)
    {
        value = Constant(value);
        if (value is null)
        {
            return null;
        }

        if (StringOf(value) is { } one)
        {
            return [one];
        }

        return value.Is("ArrayLiteralExpression") ? value.List("elements").Select(StringOf).OfType<string>().ToList() : null;
    }

    /// <summary>A JavaScript regular expression literal as .NET's: its pattern and its <c>i</c> flag.</summary>
    public static Regex? RegexOf(TypeScriptNode literal)
    {
        var text = literal.Source;
        var end = text.LastIndexOf('/');
        if (!text.StartsWith('/') || end <= 0)
        {
            return null;
        }

        try
        {
            return new Regex(text[1..end], text[(end + 1)..].Contains('i') ? RegexOptions.IgnoreCase : RegexOptions.None);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>A name's value where the config declares it as a <c>const</c>; anything else as it is.</summary>
    private TypeScriptNode? Constant(TypeScriptNode? value)
    {
        if (value is not { Kind: "Identifier" } name)
        {
            return value;
        }

        return config.Root.Descendants().FirstOrDefault(x => x.Is("VariableDeclaration") && x["name"] is { Kind: "Identifier" } declared && declared.Value == name.Value)?["initializer"] ?? value;
    }
}

/// <summary>A plugin's call in a Vite config: its options object literal, when it has one.</summary>
internal sealed class PluginCall(TypeScriptNode? options, Plugins plugins)
{
    /// <summary>The value an option is given (<c>extensions: [...]</c>), or null when it isn't.</summary>
    public TypeScriptNode? Option(string name) => Property(options, name);

    /// <summary>The value an object literal gives a property, written <c>name: value</c> or as the shorthand <c>name</c>.</summary>
    public static TypeScriptNode? Property(TypeScriptNode? literal, string name)
    {
        var property = literal?.List("properties").FirstOrDefault(x => x["name"] is { } key && TypeScriptReader.NameOf(key) == name);
        return property?.Kind switch
        {
            "PropertyAssignment" => property["initializer"],
            "ShorthandPropertyAssignment" => property["name"],
            _ => null
        };
    }

    public Plugins Plugins => plugins;
}
