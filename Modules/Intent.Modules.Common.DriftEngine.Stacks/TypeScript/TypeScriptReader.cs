using Intent.Modules.Common.DriftEngine.Stacks.Vite;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.Nuxt;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// The TypeScript reader (code-reader.md, The TypeScript reader): TypeScript's own parser, syntax only. It never builds,
/// type-checks or runs the code. A module (a file) is a namespace named by its path without its extension; its classes,
/// interfaces, type aliases and enums are types; what it declares outside them, its functions and variables, are the members
/// of a <c>module</c> type named for the file (<c>client.ts</c>). A Vue single-file component is a <c>component</c> type
/// named for its file, whose members are its scripts' functions and variables, its props and its emits. A React component, a
/// capitalised function returning JSX or a class extending <c>Component</c>, is a <c>component</c> type of its name, and JSX
/// is its file's markup. JavaScript is read as TypeScript without its types.
/// </summary>
internal static class TypeScriptReader
{
    /// <summary>What one file declares, for its imports and bodies, which are read once every file's declarations are.</summary>
    internal sealed class Module
    {
        public required TypeScriptFile File { get; init; }

        public required string Namespace { get; init; }

        public required bool? Strict { get; init; }

        public required TsConfig? Config { get; init; }

        /// <summary>The <c>module</c> type, or a <c>.vue</c> file's component; null for a module that declares no functions or variables and runs nothing.</summary>
        public TypeNode? Owner { get; set; }

        /// <summary>The types it declares, by name.</summary>
        public Dictionary<string, TypeNode> Types { get; } = new(StringComparer.Ordinal);

        /// <summary>What its default export is, by name: a type's or a member's.</summary>
        public string? Default { get; set; }

        public List<(MemberNode Member, TypeScriptNode Function, TypeNode Owner)> Bodies { get; } = [];

        /// <summary>Each field's, property's and module variable's initializer, read again as a value with the bodies.</summary>
        public Dictionary<MemberNode, TypeScriptNode> Initializers { get; } = [];

        /// <summary>The statements that run when the module loads (a <c>&lt;script setup&gt;</c>'s, when its component is set up).</summary>
        public List<TypeScriptNode> TopLevel { get; } = [];

        /// <summary>What each local name it imports is: the import that binds it.</summary>
        public Dictionary<string, ImportNode> Bindings { get; } = new(StringComparer.Ordinal);

        /// <summary>The markup its JSX writes, in the order it is written: read with the code, after the file's node is made.</summary>
        public List<MarkupNode> Markup { get; } = [];

        public FileNode Node { get; set; } = null!;

        /// <summary>The Nuxt or Nitro app it is in, whose aliases and auto-imports it sees; null outside one.</summary>
        public NuxtProject? Nuxt { get; set; }

        /// <summary>The workspace packages its imports of a package's name resolve into; null with none in scope.</summary>
        public WorkspacePackages? Packages { get; set; }

        /// <summary>
        /// It is a Vue single-file component: a <c>.vue</c> file, or Markdown a Vite project compiles into one
        /// (<see cref="VueMarkdownLanguage"/>). Its scripts are its code, its template its markup, and it is one component.
        /// </summary>
        public bool Vue { get; init; }

        /// <summary>The framework whose auto-imports it sees (a Nuxt app, or a Vite project's <c>unplugin-auto-import</c>); null for none.</summary>
        public IAutoImports? AutoImporter { get; set; }

        /// <summary>Each name its code and template read, where first: what an auto-import can bind.</summary>
        public Dictionary<string, Span> Referenced { get; } = new(StringComparer.Ordinal);
    }

    /// <param name="root">The output folder.</param>
    /// <param name="files">In-scope paths relative to <paramref name="root"/>, with <c>/</c> separators.</param>
    /// <param name="graph">The graph it adds the files, types and members to, and its <see cref="TypeScriptSyntax"/>.</param>
    /// <param name="cancellationToken">
    /// Checked file by file and module by module; Node.js parses every file in one call, which runs to its end.
    /// </param>
    public static void Read(string root, IReadOnlyList<string> files, CodeGraph graph, INodeRunner node, CancellationToken cancellationToken) =>
        new Program(root, graph, node).Read(files, markdown: false, cancellationToken);

    /// <summary>
    /// Reads Markdown files a Vite project compiles into Vue components (<see cref="VueMarkdownLanguage"/>), once the TypeScript
    /// files are read: each is a component whose <c>&lt;script&gt;</c> blocks are its code and whose Markdown, HTML in it
    /// included, is its template. Their imports resolve against every module read before them.
    /// </summary>
    public static void ReadMarkdown(string root, IReadOnlyList<string> files, CodeGraph graph, INodeRunner node, CancellationToken cancellationToken) =>
        (graph.Get<Program>() ?? new Program(root, graph, node)).Read(files, markdown: true, cancellationToken);

    /// <summary>
    /// The Vite projects the files are in: the ones the TypeScript files' read found, else, where no TypeScript file is in
    /// scope to find them by, the configs at or above <paramref name="files"/>, parsed now and kept on the graph.
    /// </summary>
    internal static ViteProjects? ViteProjectsOf(string root, IReadOnlyList<string> files, CodeGraph graph, INodeRunner node)
    {
        if (ViteProjects.Of(graph) is { } known)
        {
            return known;
        }

        var configs = ViteProject.Find(root, files);
        if (configs.Count == 0)
        {
            return null;
        }

        var (parsed, failure) = TypeScriptWorker.Parse(configs.Select(x => (x, File.ReadAllText(Path.Combine(root, x)), ScriptKind(x))).ToList(), node, ParsedFiles.For(root, "vite"));
        if (failure is not null)
        {
            return null;
        }

        var projects = new ViteProjects(parsed.Where(x => x.Root is not null).OrderBy(x => x.Path, StringComparer.Ordinal).Select(ViteProject.Read).ToList());
        graph.Set(projects);
        return projects;
    }

    /// <summary>
    /// One run's TypeScript: every module read so far, kept on the graph so Markdown components claimed after the TypeScript
    /// files are read (<see cref="ReadMarkdown"/>) join the same modules, and resolve their imports and auto-imports alike.
    /// </summary>
    private sealed class Program
    {
        private readonly string _root;
        private readonly CodeGraph _graph;
        private readonly INodeRunner _node;
        private readonly Dictionary<string, object?> _configs = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Module> _modules = new(StringComparer.Ordinal);
        private readonly Dictionary<Module, IReadOnlyList<(string Name, bool TypeOnly, Module From)>> _exports = [];
        private TypeScriptSyntax? _syntax;
        private NuxtProjects? _nuxt;
        private ViteProjects? _vite;
        private WorkspacePackages? _packages;
        private bool _packagesFound;

        public Program(string root, CodeGraph graph, INodeRunner node)
        {
            _root = root;
            _graph = graph;
            _node = node;
            graph.Set(this);
        }

        public void Read(IReadOnlyList<string> files, bool markdown, CancellationToken cancellationToken)
        {
            // A Vue component's template is markup, read from the file as written; a Markdown component's is its Markdown.
            var templates = new Dictionary<string, IReadOnlyList<MarkupNode>>(StringComparer.Ordinal);
            var blocks = new Dictionary<string, IReadOnlyList<VueFile.Block>>(StringComparer.Ordinal);
            var vue = new HashSet<string>(StringComparer.Ordinal);
            // A file the reader throws on, in any of its parts, is that file's failure, and the rest are still read.
            var scripts = new List<(string Path, string Text, string Kind)>();
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _graph.ReadFile(file, () => scripts.Add(Script(file)));
            }

            (string Path, string Text, string Kind) Script(string file)
            {
                var text = File.ReadAllText(Path.Combine(_root, file));
                if (markdown)
                {
                    vue.Add(file);
                    var (code, template) = MarkdownFile.Parts(text);
                    templates[file] = VueTemplate.ReadFragment(file, template);
                    var (script, kind, _) = VueFile.Scripts(code);
                    return (file, script, kind);
                }

                if (file.EndsWith(".vue", StringComparison.OrdinalIgnoreCase))
                {
                    vue.Add(file);
                    templates[file] = VueTemplate.Read(file, text);
                    if (VueFile.CustomBlocks(text) is { Count: > 0 } custom)
                    {
                        blocks[file] = custom;
                    }

                    var (script, kind, _) = VueFile.Scripts(text);
                    return (file, script, kind);
                }

                return (file, text, ScriptKind(file));
            }

            // A Vite project's config says what its plugins make of the code, so it is parsed with the code, in scope or not.
            var viteConfigs = markdown ? [] : ViteProject.Find(_root, files);
            var inScope = files.ToHashSet(StringComparer.Ordinal);
            scripts.AddRange(viteConfigs.Where(x => !inScope.Contains(x)).Select(x => (x, File.ReadAllText(Path.Combine(_root, x)), ScriptKind(x))));

            var (parsed, failure) = TypeScriptWorker.Parse(scripts, _node, ParsedFiles.For(_root, markdown ? "markdown" : "code"));
            if (failure is not null)
            {
                foreach (var file in files)
                {
                    _graph.Failures.Add((file, failure));
                }

                return;
            }

            if (_syntax is null)
            {
                _graph.Set(_syntax = new TypeScriptSyntax());
                _syntax.Resolver = (from, specifier) => _modules.TryGetValue(from, out var importing) ? Resolve(importing, specifier, _modules).File : null;
            }

            if (blocks.Count > 0)
            {
                if (_graph.Get<VueBlocks>() is not { } kept)
                {
                    _graph.Set(kept = new VueBlocks());
                }

                foreach (var (file, custom) in blocks)
                {
                    kept.ByFile[file] = custom;
                }
            }

            var configTrees = new List<TypeScriptFile>();
            var added = new List<Module>();
            foreach (var file in parsed)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (viteConfigs.Contains(file.Path) && file.Root is not null)
                {
                    configTrees.Add(file);
                }

                if (!inScope.Contains(file.Path))
                {
                    continue;
                }

                if (file.Errors.Count > 0)
                {
                    _graph.Failures.Add((file.Path, string.Join("; ", file.Errors)));
                }

                if (file.Root is null)
                {
                    continue;
                }

                _syntax.Trees[file.Path] = file;
                _graph.ReadFile(file.Path, () =>
                {
                    var config = TsConfig.For(_root, file.Path, _configs);
                    var module = new Module { File = file, Namespace = ModuleName(file.Path), Strict = config?.Strict, Config = config, Vue = vue.Contains(file.Path) };
                    _modules[file.Path] = module;
                    added.Add(module);
                    new Declarations(module, _graph).Read();
                });
            }

            if (markdown)
            {
                // Markdown is claimed by its Vite project, found by the TypeScript files' read or by the claim itself.
                _vite ??= ViteProjects.Of(_graph);
                _nuxt ??= NuxtProjects.Of(_graph);
            }
            else
            {
                // A Nuxt or Nitro app's aliases and auto-imports are its framework's, stated by no file in scope; a Vite project's
                // auto-imports are its config's.
                if (NuxtProject.Find(_root, _modules.Keys) is { Count: > 0 } apps)
                {
                    _graph.Set(_nuxt = new NuxtProjects(apps));
                }

                if (configTrees.Count > 0)
                {
                    _graph.Set(_vite = new ViteProjects(configTrees.OrderBy(x => x.Path, StringComparer.Ordinal).Select(ViteProject.Read).ToList()));
                    foreach (var project in _vite.All)
                    {
                        if (project.AutoImport is { Named.Count: > 0 } autoImport)
                        {
                            autoImport.Presets = Presets(project, autoImport);
                        }
                    }
                }
            }

            if (!_packagesFound)
            {
                _packagesFound = true;
                _packages = WorkspacePackages.Find(_root, _modules.Keys);
            }

            foreach (var module in added)
            {
                module.Packages = _packages;
                module.Nuxt = _nuxt?.For(module.File.Path);
                _graph.ReadFile(module.File.Path, () =>
                {
                    new Declarations(module, _graph).Adapter(_modules);
                    if (IsBarrel(module))
                    {
                        _graph.NothingToState[module.File.Path] = "it only re-exports what other files declare, which the model describes where it is declared";
                    }
                    module.AutoImporter = module.Nuxt is { } app ? app
                        : _vite?.For(module.File.Path)?.AutoImport is { } autoImport && autoImport.Includes(module.File.Path) ? autoImport
                        : null;
                    if (module.AutoImporter is { } importer)
                    {
                        Referenced(module, importer.InTemplates ? templates.GetValueOrDefault(module.File.Path) : null);
                    }
                });
            }

            // An import names what another module declares, so imports are read once every module's declarations are.
            foreach (var module in added)
            {
                _graph.ReadFile(module.File.Path, () => module.Node = new FileNode
                {
                    Path = module.File.Path,
                    Language = TypeScriptLanguage.LanguageName,
                    Namespaces = [module.Namespace],
                    Imports = [.. Imports(module, _modules), .. AutoImports(module, _modules, _exports)],
                    ReferencesOf = () => TypeScriptReferences.Of(module.File.Root),
                    CommentsOf = () => module.File.Comments,
                    CatchesOf = () => module.File.Catches(),
                    SuppressionsOf = () => CodeComments.Suppressions(module.File.Comments, []),
                    // A Vue template's markup is read from its file; JSX's with the code, once every module is.
                    Markup = templates.GetValueOrDefault(module.File.Path) ?? module.Markup
                });
                if (module.Node is not null)
                {
                    _graph.Files.Add(module.Node);
                }
            }

            // An initializer's names can be another module's, so initializers are read again once every module is, before the
            // bodies, whose values can be the fields they give. JSX is markup read with the code it is written in, so its values
            // are that code's.
            var built = new Dictionary<Module, HashSet<TypeScriptNode>>();
            // Each file's types in the graph's order, found once rather than with a pass over every type for each module.
            var typesByFile = new Dictionary<string, List<TypeNode>>(StringComparer.Ordinal);
            foreach (var type in _graph.Types)
            {
                foreach (var file in type.Files.Distinct(StringComparer.Ordinal))
                {
                    if (!typesByFile.TryGetValue(file, out var types))
                    {
                        typesByFile[file] = types = [];
                    }

                    types.Add(type);
                }
            }

            foreach (var module in added)
            {
                built[module] = [];
                foreach (var owner in typesByFile.GetValueOrDefault(module.File.Path) ?? [])
                {
                    foreach (var member in owner.Members)
                    {
                        if (module.Initializers.TryGetValue(member, out var initializer))
                        {
                            _graph.ReadFile(module.File.Path, () =>
                            {
                                var body = new TypeScriptBody(module, owner, _modules, _graph);
                                member.Value = body.Initializer(initializer);
                                module.Markup.AddRange(body.Markup(initializer, built[module]));
                            });
                        }
                    }
                }
            }

            // What a body's calls reach, and what their arguments are, can depend on any module, so bodies are read last.
            foreach (var module in added)
            {
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var (member, function, owner) in module.Bodies)
                {
                    _graph.ReadFile(module.File.Path, () =>
                    {
                        var body = new TypeScriptBody(module, owner, _modules, _graph);
                        member.Body = body.Function(function, member.Parameters);
                        module.Markup.AddRange(body.Markup(function, built[module]));
                    });
                }

                if (module is { TopLevel.Count: > 0, Owner: { } top, Node: not null })
                {
                    _graph.ReadFile(module.File.Path, () =>
                    {
                        var body = new TypeScriptBody(module, top, _modules, _graph);
                        module.Node.TopLevel = body.TopLevel(module.TopLevel);
                        foreach (var statement in module.TopLevel)
                        {
                            module.Markup.AddRange(body.Markup(statement, built[module]));
                        }
                    });
                }

                module.Markup.Sort((a, b) => (a.At.Line, a.At.Column ?? 0).CompareTo((b.At.Line, b.At.Column ?? 0)));
            }
        }

        /// <summary>
        /// The files a Vite project's <c>unplugin-auto-import</c> presets name by name, each specifier resolved from the config's
        /// folder as an import there would be: relative, or through the <c>tsconfig.json</c> paths that cover the config.
        /// </summary>
        private Dictionary<string, string> Presets(ViteProject project, ViteAutoImport autoImport)
        {
            var config = TsConfig.For(_root, project.Config, _configs);
            var presets = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (name, specifier) in autoImport.Named)
            {
                if (Resolve(project.Config, config, null, specifier, _modules).File is { } file)
                {
                    presets[name] = file;
                }
            }

            return presets;
        }
    }

    /// <summary>The custom blocks of the in-scope Vue components (vue-router's <c>&lt;route&gt;</c>), by file.</summary>
    internal sealed class VueBlocks
    {
        public Dictionary<string, IReadOnlyList<VueFile.Block>> ByFile { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>How TypeScript's parser reads a file: JSX in <c>.tsx</c> and <c>.jsx</c>, and JavaScript as JavaScript, which may also hold JSX.</summary>
    private static string ScriptKind(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".tsx" => "tsx",
        ".jsx" => "jsx",
        ".js" or ".mjs" or ".cjs" => "js",
        _ => "ts"
    };

    /// <summary>A module's name: its path without its extension (<c>src/api/client</c>; <c>.d.ts</c> as one extension).</summary>
    internal static string ModuleName(string path)
    {
        if (path.EndsWith(".d.ts", StringComparison.OrdinalIgnoreCase))
        {
            return path[..^5];
        }

        var dot = path.LastIndexOf('.');
        return dot > path.LastIndexOf('/') ? path[..dot] : path;
    }

    private static string FileName(string path) => path[(path.LastIndexOf('/') + 1)..];

    /// <summary>
    /// Each binding an import makes, as an import node: <c>import { A, B as C } from './m'</c> is two, <c>A</c> and <c>B</c>
    /// (as <c>C</c>), each <c>Target</c>ing the name in module <c>./m</c>'s namespace when it is in scope, else in the module
    /// as written. A default import names what the module's default export is; a namespace import (<c>* as m</c>) names the
    /// module, as a wildcard. A side-effect import (<c>import './styles.css'</c>) names the module. A name a module re-exports
    /// (a barrel's <c>export { A } from './a'</c>, <c>export * from './a'</c>, <c>export { default as A } from './a.vue'</c>, or an
    /// import it exports again) names what the module declaring it declares, under the name it is declared with.
    /// </summary>
    private static IReadOnlyList<ImportNode> Imports(Module module, IReadOnlyDictionary<string, Module> modules)
    {
        var imports = new List<ImportNode>();
        foreach (var statement in module.File.Root.List("statements"))
        {
            if (statement.Is("ImportEqualsDeclaration") && statement["moduleReference"] is { Kind: "ExternalModuleReference" } reference && reference["expression"]?.Value is { } required)
            {
                var (target, file) = Resolve(module, required, modules);
                Bind(new ImportNode
                {
                    Target = target?.Namespace ?? required, Alias = statement["name"]?.Value, Wildcard = true, Module = required, File = file,
                    TypeOnly = statement.Flags.Contains("isTypeOnly"), Text = statement.Canonical, At = statement.Span
                });
                continue;
            }

            if (!statement.Is("ImportDeclaration") || statement["moduleSpecifier"]?.Value is not { } specifier)
            {
                continue;
            }

            var (from, path) = Resolve(module, specifier, modules);
            var ns = from?.Namespace ?? specifier;
            var clause = statement["importClause"];
            var typeOnly = clause?.Flags.Contains("isTypeOnly") == true;
            ImportNode Import(string target, string? alias, bool wildcard, bool onlyTypes, string? file = null) => new()
            {
                Target = target, Alias = alias, Wildcard = wildcard, Module = specifier, File = file ?? path, TypeOnly = onlyTypes,
                Text = statement.Canonical, At = statement.Span
            };

            // What the module exports as a name, followed through its re-exports to the module that declares it.
            ImportNode Named(string exported, string local, bool onlyTypes)
            {
                if (from is not null && Declaring(from, exported, modules, 0) is { } declared && (declared.Module != from || declared.Name != exported))
                {
                    var name = declared.Name == "default" ? declared.Module.Default ?? "default" : declared.Name;
                    return Import($"{declared.Module.Namespace}.{name}", local == name ? null : local, false, onlyTypes, declared.Module.File.Path);
                }

                var own = exported == "default" ? from?.Default ?? "default" : exported;
                return Import($"{ns}.{own}", exported == "default" || own != local ? local : null, false, onlyTypes);
            }

            if (clause is null)
            {
                imports.Add(Import(ns, null, false, false));
                continue;
            }

            if (clause["name"]?.Value is { } local)
            {
                Bind(Named("default", local, typeOnly));
            }

            switch (clause["namedBindings"])
            {
                case { Kind: "NamespaceImport" } all when all["name"]?.Value is { } alias:
                    Bind(Import(ns, alias, true, typeOnly));
                    break;
                case { Kind: "NamedImports" } named:
                    foreach (var element in named.List("elements"))
                    {
                        var name = element["name"]!.Value!;
                        var imported = element["propertyName"]?.Value ?? name;
                        Bind(Named(imported, name, typeOnly || element.Flags.Contains("isTypeOnly")));
                    }

                    break;
            }
        }

        return imports;

        void Bind(ImportNode import)
        {
            imports.Add(import);
            module.Bindings[import.Alias ?? import.Target[(import.Target.LastIndexOf('.') + 1)..]] = import;
        }
    }

    /// <summary>
    /// The module that declares what <paramref name="module"/> exports as <paramref name="name"/>, and the name it declares it
    /// under, through its re-exports: <c>export { A } from './a'</c>, <c>export { B as A } from './b'</c>, <c>export * from './a'</c>
    /// (never its default), <c>export { default as A } from './a.vue'</c>, and <c>import { A } from './a'; export { A }</c>. The
    /// module itself when it declares the name; null when the name leaves the scope or isn't exported.
    /// </summary>
    private static (Module Module, string Name)? Declaring(Module module, string name, IReadOnlyDictionary<string, Module> modules, int depth)
    {
        if (depth > 16)
        {
            return null;
        }

        if (module.Vue)
        {
            return name == "default" ? (module, name) : null;
        }

        foreach (var statement in module.File.Root.List("statements"))
        {
            switch (statement.Kind)
            {
                case "ExportDeclaration":
                {
                    var specifier = statement["moduleSpecifier"]?.Value;
                    var from = specifier is null ? null : Resolve(module, specifier, modules).Module;
                    if (statement["exportClause"] is null)
                    {
                        if (from is not null && name != "default" && Declaring(from, name, modules, depth + 1) is { } all)
                        {
                            return all;
                        }

                        break;
                    }

                    if (statement["exportClause"] is not { Kind: "NamedExports" } named)
                    {
                        break;
                    }

                    foreach (var element in named.List("elements").Where(x => x["name"]?.Value == name))
                    {
                        var local = element["propertyName"]?.Value ?? name;
                        if (specifier is not null)
                        {
                            return from is null ? null : Declaring(from, local, modules, depth + 1) ?? (from, local);
                        }

                        // export { A }: what the module imports as A, else its own A.
                        return ImportedFrom(module, local, modules) is { } origin ? Declaring(origin.Module, origin.Name, modules, depth + 1) ?? origin : (module, local);
                    }

                    break;
                }
                case "ExportAssignment" when name == "default":
                    return (module, name);
                default:
                    if (statement.Has("ExportKeyword") && (name == "default" ? statement.Has("DefaultKeyword") : Declared(statement).Contains(name)))
                    {
                        return (module, name);
                    }

                    break;
            }
        }

        return null;
    }

    /// <summary>
    /// A barrel: a module that declares and runs nothing, only importing and exporting what other modules declare
    /// (<c>export * from './access'</c>, <c>export { default as A } from './a.vue'</c>, an import exported again). A module that
    /// re-exports a package's API as its own is an adapter (<see cref="Declarations.Adapter"/>), which has a type, so it isn't one.
    /// </summary>
    private static bool IsBarrel(Module module) =>
        module is { Owner: null, Vue: false, Types.Count: 0 }
        && module.File.Root.List("statements") is { Count: > 0 } statements
        && statements.Any(x => x.Is("ExportDeclaration"))
        && statements.All(x => x.Kind is "ImportDeclaration" or "ExportDeclaration" or "EmptyStatement");

    /// <summary>The names a declaration statement declares: a variable statement's variables, else its own name.</summary>
    private static IEnumerable<string> Declared(TypeScriptNode statement) =>
        statement.Is("VariableStatement")
            ? statement["declarationList"]?.List("declarations").Select(x => x["name"]).Where(x => x is { Kind: "Identifier" }).Select(x => x!.Value!) ?? []
            : statement["name"]?.Value is { } name ? [name] : [];

    /// <summary>The in-scope module, and the name in it, that a module's import declaration binds a local name to.</summary>
    private static (Module Module, string Name)? ImportedFrom(Module module, string local, IReadOnlyDictionary<string, Module> modules)
    {
        foreach (var statement in module.File.Root.List("statements").Where(x => x.Is("ImportDeclaration")))
        {
            if (statement["moduleSpecifier"]?.Value is not { } specifier || statement["importClause"] is not { } clause)
            {
                continue;
            }

            var imported = clause["name"]?.Value == local ? "default"
                : clause["namedBindings"] is { Kind: "NamedImports" } named && named.List("elements").FirstOrDefault(x => x["name"]?.Value == local) is { } element
                    ? element["propertyName"]?.Value ?? local
                    : null;
            if (imported is not null)
            {
                return Resolve(module, specifier, modules).Module is { } from ? (from, imported) : null;
            }
        }

        return null;
    }

    /// <summary>
    /// The imports a framework's auto-imports make for a module (<see cref="IAutoImports"/>: a Nuxt or Nitro app's, or a Vite
    /// project's <c>unplugin-auto-import</c>): each name it uses, in its code or, where the framework says, its template, that a
    /// module the framework scans exports, and that it neither declares nor imports itself, bound as an import of that export,
    /// from <c>#imports</c> as unimport (behind both) names it, at where it is first used.
    /// </summary>
    private static IEnumerable<ImportNode> AutoImports(Module module, IReadOnlyDictionary<string, Module> modules, Dictionary<Module, IReadOnlyList<(string Name, bool TypeOnly, Module From)>> exports)
    {
        if (module.AutoImporter is not { } app || module.Referenced.Count == 0)
        {
            yield break;
        }

        var presets = app.Presets.Where(x => modules.ContainsKey(x.Value)).ToDictionary(x => x.Key, x => modules[x.Value], StringComparer.Ordinal);
        foreach (var (path, other) in modules)
        {
            if (!app.AutoImports(path, module.File.Path))
            {
                continue;
            }

            foreach (var (name, typeOnly, from) in Exports(other, modules, exports, []))
            {
                if (presets.TryGetValue(name, out var preset) && preset != other
                    || module.Bindings.ContainsKey(name) || module.Types.ContainsKey(name) || module.Owner?.Members.Any(x => x.Name == name) == true
                    || !module.Referenced.TryGetValue(name, out var at))
                {
                    continue;
                }

                var import = new ImportNode
                {
                    Target = $"{from.Namespace}.{name}", Module = "#imports", File = from.File.Path, TypeOnly = typeOnly,
                    Text = $"#imports {{ {name} }}", At = at
                };
                module.Bindings[name] = import;
                yield return import;
            }
        }
    }

    /// <summary>
    /// What a module exports by name, and the module each comes from: its exported functions, variables, classes and enums,
    /// its exported interfaces and type aliases (types only), the names it re-exports, and all a module it re-exports whole
    /// (<c>export * from './storage'</c>) exports.
    /// </summary>
    private static IReadOnlyList<(string Name, bool TypeOnly, Module From)> Exports(Module module, IReadOnlyDictionary<string, Module> modules,
        Dictionary<Module, IReadOnlyList<(string Name, bool TypeOnly, Module From)>> known, HashSet<Module> seen)
    {
        if (known.TryGetValue(module, out var cached))
        {
            return cached;
        }

        if (!seen.Add(module) || module.Vue)
        {
            return [];
        }

        var exports = new List<(string Name, bool TypeOnly, Module From)>();
        foreach (var statement in module.File.Root.List("statements"))
        {
            switch (statement.Kind)
            {
                case "FunctionDeclaration" or "ClassDeclaration" or "EnumDeclaration" when statement.Has("ExportKeyword") && statement["name"]?.Value is { } name:
                    exports.Add((name, false, module));
                    break;
                case "InterfaceDeclaration" or "TypeAliasDeclaration" when statement.Has("ExportKeyword") && statement["name"]?.Value is { } name:
                    exports.Add((name, true, module));
                    break;
                case "VariableStatement" when statement.Has("ExportKeyword"):
                    exports.AddRange(statement["declarationList"]!.List("declarations").Select(x => x["name"]).Where(x => x is { Kind: "Identifier" }).Select(x => (x!.Value!, false, module)));
                    break;
                case "ExportDeclaration" when statement["moduleSpecifier"]?.Value is { } specifier && Resolve(module, specifier, modules).Module is { } from:
                    var all = Exports(from, modules, known, seen);
                    if (statement["exportClause"] is { Kind: "NamedExports" } named)
                    {
                        foreach (var element in named.List("elements"))
                        {
                            var original = element["propertyName"]?.Value ?? element["name"]!.Value!;
                            if (all.FirstOrDefault(x => x.Name == original) is { Name: not null } found && original == element["name"]!.Value)
                            {
                                exports.Add(found);
                            }
                        }
                    }
                    else if (statement["exportClause"] is null)
                    {
                        exports.AddRange(all);
                    }

                    break;
            }
        }

        return known[module] = exports;
    }

    /// <summary>The names a module's code reads, and its template's expressions, where each is first: what auto-imports bind.</summary>
    private static void Referenced(Module module, IReadOnlyList<MarkupNode>? template)
    {
        foreach (var node in module.File.Root.Descendants().Where(x => x.Is("Identifier") && x.Value is { Length: > 0 }))
        {
            var parent = node.Parent;
            var declares = parent is not null && ReferenceEquals(parent["name"], node)
                && parent.Kind is "PropertyAccessExpression" or "PropertyAssignment" or "PropertySignature" or "MethodDeclaration" or "PropertyDeclaration"
                    or "VariableDeclaration" or "FunctionDeclaration" or "Parameter" or "BindingElement" or "ImportSpecifier" or "InterfaceDeclaration"
                    or "TypeAliasDeclaration" or "ClassDeclaration" or "EnumDeclaration" or "EnumMember" or "MethodSignature";
            if (!declares)
            {
                module.Referenced.TryAdd(node.Value!, node.Span);
            }
        }

        // A template's expressions, read as expressions (VueExpressions): the names a v-for or a slot declares are the
        // template's own, so none of them is a global.
        var nodes = template?.SelectMany(x => x.DescendantsAndSelf()).ToList() ?? [];
        var local = new HashSet<string>(StringComparer.Ordinal);
        var expressions = new List<(string Text, Span At)>();
        foreach (var markup in nodes)
        {
            foreach (var attribute in markup.Attributes.Where(x => x.Directive is not null && x.Value is not null))
            {
                if (attribute.Directive == "slot")
                {
                    local.UnionWith(VueExpressions.FreeIdentifiers(attribute.Value!));
                }
                else if (attribute.Directive == "for")
                {
                    var (aliases, source) = VueExpressions.SplitFor(attribute.Value!);
                    local.UnionWith(aliases);
                    expressions.Add((source, markup.At));
                }
                else
                {
                    expressions.Add((attribute.Value!, markup.At));
                }
            }

            expressions.AddRange(markup.Values.Select(x => (x.Text, markup.At)));
        }

        foreach (var (text, at) in expressions)
        {
            foreach (var name in VueExpressions.FreeIdentifiers(text).Where(x => !local.Contains(x)))
            {
                module.Referenced.TryAdd(name, at);
            }
        }
    }

    /// <summary>
    /// The in-scope module an import's specifier names (code-reader.md, The TypeScript reader: resolution is declared): a
    /// relative path, or one <c>tsconfig.json</c>'s <c>paths</c> or <c>baseUrl</c> maps, with or without its extension, or a
    /// folder's <c>index</c>. A package's, or a file out of scope, is none.
    /// </summary>
    private static (Module? Module, string? File) Resolve(Module from, string specifier, IReadOnlyDictionary<string, Module> modules) =>
        Resolve(from.File.Path, from.Config, from.Nuxt, specifier, modules, from.Packages);

    /// <param name="from">The importing file's path.</param>
    /// <param name="config">The <c>tsconfig.json</c> that covers it.</param>
    /// <param name="nuxt">The Nuxt app it is in, whose aliases it sees.</param>
    /// <param name="packages">The workspace's packages, which a package's name resolves into when no <c>tsconfig.json</c> path maps it.</param>
    private static (Module? Module, string? File) Resolve(string from, TsConfig? config, NuxtProject? nuxt, string specifier, IReadOnlyDictionary<string, Module> modules, WorkspacePackages? packages = null)
    {
        var bases = new List<string>();
        if (specifier.StartsWith("./", StringComparison.Ordinal) || specifier.StartsWith("../", StringComparison.Ordinal) || specifier is "." or "..")
        {
            bases.Add(TsConfig.Normalize(TsConfig.Join(TsConfig.Folder(from), specifier)));
        }
        else if (config is not null)
        {
            foreach (var (pattern, targets) in config.Paths)
            {
                var star = pattern.IndexOf('*');
                if (star < 0 ? specifier == pattern : specifier.StartsWith(pattern[..star], StringComparison.Ordinal) && specifier.EndsWith(pattern[(star + 1)..], StringComparison.Ordinal) && specifier.Length >= pattern.Length - 1)
                {
                    var matched = star < 0 ? "" : specifier[star..(specifier.Length - (pattern.Length - star - 1))];
                    bases.AddRange(targets.Select(x => x.Replace("*", matched)));
                }
            }

            if (config.BaseUrl is { } baseUrl)
            {
                bases.Add(TsConfig.Normalize(TsConfig.Join(baseUrl, specifier)));
            }
        }

        // A Nuxt app's aliases (~/composables/x, #shared/types), which its generated tsconfig maps and no file in scope states.
        foreach (var (prefix, folder) in nuxt?.Aliases ?? [])
        {
            if (specifier.StartsWith(prefix, StringComparison.Ordinal))
            {
                bases.Add(NuxtProject.Join(folder, specifier[prefix.Length..]));
            }
        }

        // A workspace package's name (@acme/stores), as its package.json exports it.
        if (packages is not null && !specifier.StartsWith('.'))
        {
            bases.AddRange(packages.Targets(specifier));
        }

        foreach (var path in bases.SelectMany(Candidates))
        {
            if (modules.TryGetValue(path, out var module))
            {
                return (module, path);
            }
        }

        return (null, null);

        // As written; with each extension; an ESM import's .js written for its .ts; a folder's index.
        static IEnumerable<string> Candidates(string path)
        {
            yield return path;
            foreach (var extension in new[] { ".ts", ".tsx", ".d.ts", ".mts", ".cts", ".vue", ".js", ".jsx", ".mjs", ".cjs" })
            {
                yield return path + extension;
            }

            foreach (var (js, ts) in new[] { (".js", ".ts"), (".jsx", ".tsx"), (".mjs", ".mts"), (".cjs", ".cts") })
            {
                if (path.EndsWith(js, StringComparison.OrdinalIgnoreCase))
                {
                    yield return path[..^js.Length] + ts;
                }
            }

            foreach (var extension in new[] { ".ts", ".tsx", ".d.ts", ".js", ".jsx" })
            {
                yield return $"{path}/index{extension}";
            }
        }
    }

    /// <summary>A type as written (code-reader.md, Type references), its nullability as the file's <c>tsconfig.json</c> says.</summary>
    /// <param name="strict">Whether <c>strict</c> or <c>strictNullChecks</c> is on; null when the file has neither, so nullability is unknown.</param>
    internal static TypeRefNode TypeRef(TypeScriptNode type, bool? strict) => TypeRef(type, strict, null);

    /// <param name="type">The type as written.</param>
    /// <param name="strict">Whether <c>strict</c> or <c>strictNullChecks</c> is on.</param>
    /// <param name="defaults">
    /// Type parameters read as their defaults, as a call that fixes none of them gets them: <c>T</c> in
    /// <c>getOrders&lt;T = Order&gt;(page: number): Page&lt;T&gt;</c>, which <c>getOrders(1)</c> calls as <c>Page&lt;Order&gt;</c>.
    /// </param>
    private static TypeRefNode TypeRef(TypeScriptNode type, bool? strict, IReadOnlyDictionary<string, TypeScriptNode>? defaults)
    {
        var text = type.Canonical;
        var stated = strict is null ? "unknown" : "false";
        switch (type.Kind)
        {
            case "ParenthesizedType":
                return TypeRef(type["type"]!, strict, defaults);
            case "TypeOperator" when type.Operator == "ReadonlyKeyword":
                // readonly string[] is a string[] the code doesn't change.
                return TypeRef(type["type"]!, strict, defaults);
            case "ArrayType":
            {
                var item = TypeRef(type["elementType"]!, strict, defaults);
                return new TypeRefNode { Text = defaults is null ? text : $"{item.Text}[]", Name = item.Name, QualifiedName = item.QualifiedName, Arguments = [item], IsArray = true, Nullable = stated, Language = TypeScriptLanguage.LanguageName };
            }
            case "TypeReference" when defaults is not null && type.List("typeArguments").Count == 0 && type["typeName"] is { Kind: "Identifier", Value: { } parameter }
                                      && defaults.TryGetValue(parameter, out var given):
                return TypeRef(given, strict);
            case "TypeReference" or "ExpressionWithTypeArguments":
            {
                var name = type["typeName"] ?? type["expression"]!;
                var qualified = name.Canonical;
                var arguments = type.List("typeArguments").Select(x => TypeRef(x, strict, defaults)).ToList();
                return new TypeRefNode
                {
                    Text = defaults is null || arguments.Count == 0 ? text : $"{qualified}<{string.Join(",", arguments.Select(x => x.Text))}>",
                    Name = qualified[(qualified.LastIndexOf('.') + 1)..], QualifiedName = qualified,
                    Arguments = arguments, Nullable = stated, Language = TypeScriptLanguage.LanguageName
                };
            }
            case "UnionType":
            {
                var members = type.List("types").Select(x => TypeRef(x, strict, defaults)).ToList();
                text = defaults is null ? text : string.Join("|", members.Select(x => x.Text));
                return new TypeRefNode
                {
                    Text = text, Name = text, QualifiedName = text, Union = members,
                    Nullable = strict is null ? "unknown" : members.Any(x => x.Text is "null" or "undefined") ? "true" : "false",
                    Language = TypeScriptLanguage.LanguageName
                };
            }
            case "LiteralType":
                return new TypeRefNode { Text = text, Name = text, QualifiedName = text, Literal = TypeScriptBody.LiteralOf(type["literal"]!, null), Nullable = text == "null" ? "true" : stated, Language = TypeScriptLanguage.LanguageName };
            case "FunctionType":
                // As written, with what it takes: a callback prop's (file: Blob) => void hands its caller a Blob.
                return new TypeRefNode
                {
                    Text = text, Name = text, QualifiedName = text, Nullable = stated, Language = TypeScriptLanguage.LanguageName, IsFunction = true, Unnamed = true,
                    Parameters = type.List("parameters").Select(x => new TypeMemberNode(x["name"] is { } name ? NameOf(name) : "", x["type"] is { } typed ? TypeRef(typed, strict, defaults) : null)).ToList()
                };
            case "TypeOperator" when type.Operator == "KeyOfKeyword":
                // keyof T is the names of T's properties, strings, which a designer states as string; it keeps its text.
                return new TypeRefNode { Text = text, Name = "string", QualifiedName = "string", Nullable = stated, Language = TypeScriptLanguage.LanguageName };
            case "TypeLiteral" when type.List("members") is var members && members.Count > 0 && members.All(x => x.Is("PropertySignature")):
                // An object type written in place, { includeDeactivated: boolean }, is anonymous: the model's object, or a
                // modelled type of its shape, as C#'s new { ... } is.
                return new TypeRefNode
                {
                    Text = text, Name = text, QualifiedName = text, IsAnonymous = true, Nullable = stated, Language = TypeScriptLanguage.LanguageName,
                    Members = members.Select(x => new TypeMemberNode(NameOf(x["name"]!), x["type"] is { } typed ? TypeRef(typed, strict) : null)).ToList()
                };
            default:
                // A keyword (string, number, unknown, ...), or a type written in place: an object type, a function type, a
                // tuple, a mapped or conditional type. Each is as written; one written in place has no name a designer can give.
                return new TypeRefNode
                {
                    Text = text, Name = text, QualifiedName = text, Nullable = text == "undefined" ? "true" : stated, Language = TypeScriptLanguage.LanguageName,
                    // An object type written in place with methods or an index signature ({ close(): void }, { [key: string]: string })
                    // is no data shape, so no designer type either.
                    Unnamed = type.Kind is "TupleType" or "IntersectionType" or "TypeQuery" or "MappedType" or "ConditionalType" or "IndexedAccessType" or "ConstructorType"
                        or "TemplateLiteralType" or "TypeLiteral"
                };
        }
    }

    /// <summary>A name as written: an identifier's, a string or number's value, or a computed name's text (<c>[key]</c>).</summary>
    internal static string NameOf(TypeScriptNode name) => name.Kind is "Identifier" or "PrivateIdentifier" or "StringLiteral" or "NumericLiteral" or "NoSubstitutionTemplateLiteral" ? name.Value! : name.Canonical;

    /// <summary>A node with what TypeScript wraps around an expression without changing it unwrapped: parentheses, <c>!</c>, <c>satisfies</c>.</summary>
    internal static TypeScriptNode Unwrapped(TypeScriptNode expression) =>
        expression.Kind is "ParenthesizedExpression" or "NonNullExpression" or "SatisfiesExpression" ? Unwrapped(expression["expression"]!) : expression;

    /// <summary>What one module declares: its types, its module members or component, and what it runs.</summary>
    private sealed class Declarations(Module module, CodeGraph graph)
    {
        private readonly bool _vue = module.Vue;

        public void Read()
        {
            if (_vue)
            {
                var name = ModuleName(FileName(module.File.Path));
                var statements = module.File.Root.List("statements");
                Add(module.Owner = new TypeNode
                {
                    Name = name,
                    Namespace = module.Namespace,
                    Kind = "component",
                    At = statements.Count > 0 ? module.File.SpanOf(statements[0].Start, statements[^1].End) : module.File.SpanOf(0, 0),
                    TextOf = () => module.File.Root.Canonical
                });
                module.Default = name;
            }

            foreach (var statement in module.File.Root.List("statements"))
            {
                Statement(statement, module.Namespace);
            }

            // A declaration the module exports after it (export default OrderList, export { OrderList }) is as public as
            // one written with export.
            var exported = module.File.Root.List("statements")
                .Where(x => x.Is("ExportDeclaration") && x["moduleSpecifier"] is null && x["exportClause"] is { Kind: "NamedExports" })
                .SelectMany(x => x["exportClause"]!.List("elements").Select(e => e["propertyName"]?.Value ?? e["name"]?.Value))
                .Append(module.Default)
                .OfType<string>().ToHashSet(StringComparer.Ordinal);
            foreach (var type in _added.Where(x => x.Access != "public" && exported.Contains(x.Name) && x.Namespace == module.Namespace))
            {
                type.Access = "public";
            }
        }

        /// <summary>The types this module declares, as it adds them.</summary>
        private readonly List<TypeNode> _added = [];

        /// <summary>
        /// The module type of a module that declares nothing itself but re-exports a package's API as its own
        /// (<c>export { DialogPlugin as dialog } from 'tdesign-vue-next'</c>): an adapter, which a model describes as the module it is.
        /// A barrel, which re-exports only code in scope, stays no type: what it re-exports is described where it is declared.
        /// </summary>
        public void Adapter(IReadOnlyDictionary<string, Module> modules)
        {
            if (module.Owner is null && module.File.Root.List("statements").Any(x => x.Is("ExportDeclaration") && x["exportClause"] is { Kind: "NamedExports" } && x["moduleSpecifier"]?.Value is { } specifier
                    && Resolve(module, specifier, modules).Module is null))
            {
                Owner();
            }
        }

        private TypeNode Owner()
        {
            if (module.Owner is null)
            {
                var root = module.File.Root;
                // Named as the module is, without its file's extension: the model names it `board`, never `board.js`.
                Add(module.Owner = new TypeNode
                {
                    Name = ModuleName(FileName(module.File.Path)),
                    Namespace = module.Namespace,
                    Kind = "module",
                    At = module.File.SpanOf(root.Start, root.End),
                    TextOf = () => root.Canonical
                });
            }

            return module.Owner;
        }

        private void Add(TypeNode type)
        {
            type.Files.Add(module.File.Path);
            graph.Types.Add(type);
            _added.Add(type);
            if (type.Kind is not ("module" or "component"))
            {
                module.Types.TryAdd(type.Name, type);
            }
        }

        /// <param name="ns">The namespace it declares types in: the module's, or a <c>namespace</c> block's inside it.</param>
        private void Statement(TypeScriptNode statement, string ns)
        {
            switch (statement.Kind)
            {
                case "ImportDeclaration" or "ImportEqualsDeclaration" or "ExportDeclaration" or "EmptyStatement":
                    return;
                case "ClassDeclaration":
                    Class(statement, ns);
                    return;
                case "InterfaceDeclaration":
                    Interface(statement, ns);
                    return;
                case "TypeAliasDeclaration":
                    Alias(statement, ns);
                    return;
                case "EnumDeclaration":
                    Enum(statement, ns);
                    return;
                case "ModuleDeclaration" when statement["body"] is { Kind: "ModuleBlock" } block && statement["name"]?.Value is { } name:
                    foreach (var inner in block.List("statements"))
                    {
                        Statement(inner, statement.Declared == "global" ? ns : $"{ns}.{name}");
                    }

                    return;
                case "ModuleDeclaration" when statement["body"] is { Kind: "ModuleDeclaration" } nested && statement["name"]?.Value is { } outer:
                    // namespace App.Events { ... } is namespace Events in namespace App: TypeScript gives the first name, with
                    // the rest's declaration as its body.
                    Statement(nested, $"{ns}.{outer}");
                    return;
                case "FunctionDeclaration":
                    Function(statement);
                    return;
                case "VariableStatement":
                    Variables(statement);
                    return;
                case "ExportAssignment" when statement["expression"] is { Kind: "Identifier" } exported:
                    module.Default ??= exported.Value;
                    return;
                case "ExportAssignment" when Unwrapped(statement["expression"]!) is { Kind: "ObjectLiteralExpression" } api:
                    DefaultObject(api);
                    return;
                case "ExportAssignment" when Unwrapped(statement["expression"]!) is { Kind: "CallExpression" } wrapper:
                    // export default memo(Cart), connect(mapState)(Cart): what a wrapper is given, when it is a component's name.
                    if (wrapper.List("arguments").FirstOrDefault(x => x.Is("Identifier"))?.Value is { Length: > 0 } wrapped && char.IsUpper(wrapped[0]))
                    {
                        module.Default ??= wrapped;
                    }

                    // export default defineEventHandler(async (event) => { ... }): the function a framework's helper is given is
                    // what the module exports, its method `default`, as a server route's or a plugin's handler is.
                    else if (!_vue && wrapper.List("arguments").FirstOrDefault() is { } first && Unwrapped(first) is { Kind: "ArrowFunction" or "FunctionExpression" } handler && !ReturnsJsx(handler))
                    {
                        DefaultFunction(statement, handler);
                        return;
                    }

                    Owner();
                    module.TopLevel.Add(statement);
                    return;
                case "ExportAssignment" when !_vue && Unwrapped(statement["expression"]!) is { Kind: "ArrowFunction" or "FunctionExpression" } exportedFunction && !ReturnsJsx(exportedFunction):
                    DefaultFunction(statement, exportedFunction);
                    return;
                case "ExpressionStatement" when _vue && statement["expression"] is { Kind: "CallExpression" } call && Macro(call, null):
                    return;
                default:
                    Owner();
                    module.TopLevel.Add(statement);
                    return;
            }
        }

        /// <summary>A default-exported function, or the one a call is given there, as the module's method <c>default</c>.</summary>
        private void DefaultFunction(TypeScriptNode statement, TypeScriptNode function)
        {
            var owner = Owner();
            module.Default ??= "default";
            var member = Member(statement, "method", Returns(function), [], Parameters(function), TypeParameters(function), name: "default", access: "public", isStatic: true,
                extra: function.Has("AsyncKeyword") ? ["async"] : []);
            Body(member, function, owner);
        }

        private static string Access(TypeScriptNode declaration) => declaration.Has("ExportKeyword") ? "public" : "private";

        private TypeNode Declare(TypeScriptNode declaration, string ns, string kind, TypeRefNode? aliases = null)
        {
            var type = new TypeNode
            {
                Name = declaration["name"]?.Value ?? "default",
                Namespace = ns,
                Kind = kind,
                Aliases = aliases,
                At = declaration.Span,
                IsAbstract = declaration.Has("AbstractKeyword"),
                Access = Access(declaration),
                TypeParameters = TypeParameters(declaration),
                TextOf = () => declaration.Canonical
            };
            type.Attributes.AddRange(Decorators(declaration));
            if (declaration.Has("DefaultKeyword"))
            {
                module.Default ??= type.Name;
            }

            Add(type);
            return type;
        }

        private void Class(TypeScriptNode declaration, string ns)
        {
            // A React class component: one that extends Component or PureComponent, whose props are its first type argument's.
            var react = _vue ? null : declaration.List("heritageClauses").SelectMany(x => x.List("types"))
                .FirstOrDefault(x => x["expression"]?.Canonical is "Component" or "PureComponent" or "React.Component" or "React.PureComponent");
            // An Angular component: a class its @Component decorator declares one, with its selector and template.
            var angular = Decorators(declaration).Any(x => x.Name == "Component");
            var type = Declare(declaration, ns, react is null && !angular ? "class" : "component");
            foreach (var clause in declaration.List("heritageClauses"))
            {
                type.BaseTypes.AddRange(clause.List("types").Select(x => TypeRef(x, module.Strict)));
            }

            if (react?.List("typeArguments").FirstOrDefault() is { } props)
            {
                type.Members.AddRange(Signatures(props).Select(Prop));
            }

            foreach (var member in declaration.List("members"))
            {
                var initializer = member["initializer"] is { } value ? Unwrapped(value) : null;
                switch (member.Kind)
                {
                    case "PropertyDeclaration" when react is not null && !member.Has("StaticKeyword") && member["name"]?.Value == "state" && initializer is { Kind: "ObjectLiteralExpression" } state:
                        // state = { order: null }: each of its keys is the component's state, as useState's values are.
                        State(type, state);
                        break;
                    case "PropertyDeclaration" when initializer is { Kind: "ArrowFunction" or "FunctionExpression" } function:
                        // fetchOrder = (id) => { ... }: a field holding a function is a method, its body the class's code.
                        Body(Member(member, "method", Returns(function), member.List("modifiers"), Parameters(function), TypeParameters(function),
                            extra: function.Has("AsyncKeyword") ? ["async"] : []), function, type);
                        break;
                    case "PropertyDeclaration":
                        type.Members.Add(Member(member, "property", Typed(member["type"], member) ?? SignalValue(member["initializer"]), member.List("modifiers"), value: member["initializer"]));
                        break;
                    case "MethodDeclaration":
                        Body(Member(member, "method", Returns(member), member.List("modifiers"), Parameters(member), TypeParameters(member)), member, type);
                        break;
                    case "Constructor":
                        var parameters = Parameters(member);
                        Body(Member(member, "constructor", null, member.List("modifiers"), parameters, name: type.Name), member, type);

                        // A parameter with an access modifier or readonly is also a property (constructor(public readonly status: number)).
                        foreach (var (parameter, node) in parameters.Zip(member.List("parameters")))
                        {
                            if (node.List("modifiers").Any(x => x.Kind is "PublicKeyword" or "PrivateKeyword" or "ProtectedKeyword" or "ReadonlyKeyword"))
                            {
                                type.Members.Add(Member(node, "property", parameter.Type, node.List("modifiers")));
                            }
                        }

                        break;
                }
            }

            if (react is not null)
            {
                ClassComponent(type, declaration);
            }

            Accessors(type, declaration.List("members"));
        }

        /// <summary>
        /// A class component's props and state, which JavaScript states nowhere but in its code: each prop its
        /// <c>propTypes</c> or <c>defaultProps</c> declare (<c>static propTypes = { ... }</c>, or <c>Footer.propTypes = { ... }</c>
        /// in its file), and each it reads (<c>this.props.year</c>, <c>const { classes } = this.props</c>), as public properties;
        /// each key of the state its constructor sets (<c>this.state = { order: null }</c>), as state.
        /// </summary>
        private void ClassComponent(TypeNode type, TypeScriptNode declaration)
        {
            void AddProp(TypeScriptNode at, string name, TypeScriptNode? value = null)
            {
                if (type.Members.All(x => x.Name != name))
                {
                    type.Members.Add(Member(at, "property", null, [], name: name, value: value, access: "public"));
                }
            }

            // static propTypes = { ... }, or Footer.propTypes = { ... } after the class.
            var declared = declaration.List("members")
                .Where(x => x.Is("PropertyDeclaration") && x.Has("StaticKeyword") && x["name"]?.Value is "propTypes" or "defaultProps")
                .Select(x => x["initializer"])
                .Concat(module.File.Root.List("statements")
                    .Select(x => x.Is("ExpressionStatement") ? Unwrapped(x["expression"]!) : null)
                    .Where(x => x is { Kind: "BinaryExpression" } && x["operatorToken"]?.Kind == "EqualsToken" && x["left"] is { Kind: "PropertyAccessExpression" } left
                                && left["expression"]?.Value == type.Name && left["name"]?.Value is "propTypes" or "defaultProps")
                    .Select(x => x!["right"]));
            foreach (var property in declared.OfType<TypeScriptNode>().Select(Unwrapped).Where(x => x.Is("ObjectLiteralExpression")).SelectMany(x => x.List("properties")))
            {
                if (property["name"] is { } name)
                {
                    AddProp(property, NameOf(name));
                }
            }

            foreach (var node in declaration.Descendants())
            {
                // this.props.year, read anywhere in the class.
                if (node.Is("PropertyAccessExpression") && IsThisProps(node["expression"]) && node["name"]?.Value is { } read)
                {
                    AddProp(node, read);
                }

                // const { classes, year } = this.props.
                if (node.Is("VariableDeclaration") && node["name"] is { Kind: "ObjectBindingPattern" } pattern && node["initializer"] is { } from && IsThisProps(from))
                {
                    foreach (var element in pattern.List("elements").Where(x => x["dotDotDotToken"] is null))
                    {
                        if ((element["propertyName"] is { } renamed ? NameOf(renamed) : element["name"]?.Value) is { } prop)
                        {
                            AddProp(element, prop, element["initializer"]);
                        }
                    }
                }

                // this.state = { order: null }, in its constructor.
                if (node.Is("BinaryExpression") && node["operatorToken"]?.Kind == "EqualsToken" && node["left"] is { Kind: "PropertyAccessExpression" } target
                    && Unwrapped(target["expression"]!).Is("ThisKeyword") && target["name"]?.Value == "state" && node["right"] is { } right && Unwrapped(right) is { Kind: "ObjectLiteralExpression" } state
                    && node.Ancestors().Any(x => x.Is("Constructor")))
                {
                    State(type, state);
                }
            }

            static bool IsThisProps(TypeScriptNode? expression) =>
                expression is not null && Unwrapped(expression) is { Kind: "PropertyAccessExpression" } props && props["name"]?.Value == "props"
                && Unwrapped(props["expression"]!).Is("ThisKeyword");
        }

        /// <summary>
        /// A default export that is an object of the module's own functions, <c>export default { getOrders, getOrder }</c>: the
        /// module is what it exports, so a default import of it (<c>import ordersService from './ordersService'</c>) is the
        /// module and <c>ordersService.getOrder(id)</c> calls its <c>getOrder</c>. A function the object declares itself
        /// (<c>getOrders() { ... }</c>, <c>getOrder: (id) =&gt; ...</c>) is one of the module's, named by its key.
        /// </summary>
        private void DefaultObject(TypeScriptNode literal)
        {
            var owner = Owner();
            module.Default ??= owner.Name;
            foreach (var property in literal.List("properties"))
            {
                var value = property["initializer"] is { } initializer ? Unwrapped(initializer) : null;
                switch (property.Kind)
                {
                    case "MethodDeclaration":
                        Body(Member(property, "method", Returns(property), property.List("modifiers"), Parameters(property), TypeParameters(property), access: "public"), property, owner);
                        break;
                    case "PropertyAssignment" when value is { Kind: "ArrowFunction" or "FunctionExpression" } function:
                        Body(Member(property, "method", Returns(function), function.List("modifiers"), Parameters(function), TypeParameters(function), access: "public",
                            extra: function.Has("AsyncKeyword") ? ["async"] : []), function, owner);
                        break;
                }
            }
        }

        /// <summary>A class component's state, each key of the object it starts as: private, as a function component's <c>useState</c> values are.</summary>
        private void State(TypeNode type, TypeScriptNode literal)
        {
            foreach (var property in literal.List("properties").Where(x => x["name"] is not null))
            {
                var name = NameOf(property["name"]!);
                if (type.Members.All(x => x.Name != name))
                {
                    type.Members.Add(Member(property, "property", null, [], name: name, access: "private", extra: ["state"]));
                }
            }
        }

        private void Interface(TypeScriptNode declaration, string ns)
        {
            var type = Declare(declaration, ns, "interface");
            foreach (var clause in declaration.List("heritageClauses"))
            {
                type.BaseTypes.AddRange(clause.List("types").Select(x => TypeRef(x, module.Strict)));
            }

            Elements(type, declaration.List("members"));
        }

        /// <summary>
        /// A type alias, and the members its type states: an object type's, or each object type an intersection joins, whose
        /// named types are its bases (<c>type Paged&lt;T&gt; = Base &amp; { items: T[] }</c>).
        /// </summary>
        private void Alias(TypeScriptNode declaration, string ns)
        {
            var aliased = declaration["type"]!;
            var type = Declare(declaration, ns, "typeAlias", TypeRef(aliased, module.Strict));
            while (aliased.Is("ParenthesizedType"))
            {
                aliased = aliased["type"]!;
            }

            foreach (var part in aliased.Is("IntersectionType") ? aliased.List("types") : [aliased])
            {
                if (part.Is("TypeLiteral"))
                {
                    Elements(type, part.List("members"));
                }
                else if (aliased.Is("IntersectionType") && part.Is("TypeReference"))
                {
                    type.BaseTypes.Add(TypeRef(part, module.Strict));
                }
            }

            if (aliased.Is("UnionType") && aliased.List("types").Where(x => !IsNullish(x)).ToList() is { Count: > 1 } branches && branches.All(x => x.Is("TypeLiteral")))
            {
                UnionMembers(type, branches);
            }

            // A union of literals is an enum written as a type: each literal a member named by its value.
            foreach (var literal in LiteralsOf(aliased, 0) ?? [])
            {
                type.Members.Add(new MemberNode { Name = literal.Value!, Kind = "enumMember", At = literal.Span, TextOf = () => literal.Canonical });
            }
        }

        /// <summary>
        /// The string and number literals a type is a union of, each as written: <c>'light' | 'dark'</c>, or the values a
        /// constant of the module holds, <c>(typeof SORT_ORDERS)[number]['value']</c> over
        /// <c>const SORT_ORDERS = [{ value: 'name-asc', ... }] as const</c>. Null for any other type.
        /// </summary>
        private IReadOnlyList<TypeScriptNode>? LiteralsOf(TypeScriptNode type, int depth)
        {
            if (depth > 8)
            {
                return null;
            }

            switch (type.Kind)
            {
                case "ParenthesizedType":
                    return LiteralsOf(type["type"]!, depth + 1);
                case "LiteralType":
                    return type["literal"] is { Kind: "StringLiteral" or "NumericLiteral" or "NoSubstitutionTemplateLiteral" } literal ? [literal] : null;
                case "UnionType":
                {
                    // 'success' | 'error' | null is the enum's literals and nullable: null and undefined name no literal.
                    var literals = new List<TypeScriptNode>();
                    foreach (var part in type.List("types").Where(x => !IsNullish(x)))
                    {
                        if (LiteralsOf(part, depth + 1) is not { } found)
                        {
                            return null;
                        }

                        literals.AddRange(found);
                    }

                    return literals.Count > 0 ? literals : null;
                }
                case "IndexedAccessType":
                    return ValuesOf(type, depth + 1) is { Count: > 0 } values && values.All(x => x.Kind is "StringLiteral" or "NumericLiteral" or "NoSubstitutionTemplateLiteral") ? values : null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// The values a type query of a module constant, and indexes into it, stand for: <c>typeof X</c> is the constant's
        /// initializer, <c>[number]</c> an array's items and <c>['value']</c> each object's property of that name.
        /// </summary>
        private IReadOnlyList<TypeScriptNode>? ValuesOf(TypeScriptNode type, int depth)
        {
            if (depth > 8)
            {
                return null;
            }

            switch (type.Kind)
            {
                case "ParenthesizedType":
                    return ValuesOf(type["type"]!, depth + 1);
                case "TypeQuery" when type["exprName"] is { Kind: "Identifier", Value: { } name }:
                    return ConstantOf(name) is { } initializer ? [initializer] : null;
                case "IndexedAccessType":
                {
                    if (ValuesOf(type["objectType"]!, depth + 1) is not { } values)
                    {
                        return null;
                    }

                    var index = type["indexType"]!;
                    if (index.Is("NumberKeyword"))
                    {
                        return values.All(x => x.Is("ArrayLiteralExpression")) ? values.SelectMany(x => x.List("elements")).Select(Unconst).ToList() : null;
                    }

                    // (typeof ROLES)[keyof typeof ROLES] over const ROLES = { ADMIN: 'ADMIN', ... } as const: each property's value.
                    if (index is { Kind: "TypeOperator", Operator: "KeyOfKeyword" } && Queried(index["type"]) is { } keyed && keyed == Queried(type["objectType"]))
                    {
                        return values.All(x => x.Is("ObjectLiteralExpression") && x.List("properties").All(p => p.Is("PropertyAssignment")))
                            ? values.SelectMany(x => x.List("properties")).Select(x => Unconst(x["initializer"]!)).ToList()
                            : null;
                    }

                    if (index is { Kind: "LiteralType" } && index["literal"] is { Kind: "StringLiteral", Value: { } key })
                    {
                        var properties = values.Select(x => x.Is("ObjectLiteralExpression")
                            ? x.List("properties").FirstOrDefault(p => p.Is("PropertyAssignment") && p["name"] is { } named && NameOf(named) == key)?["initializer"]
                            : null).ToList();
                        return properties.All(x => x is not null) ? properties.Select(x => Unconst(x!)).ToList() : null;
                    }

                    return null;
                }
                default:
                    return null;
            }
        }

        /// <summary>
        /// The properties a union of object types has, as TypeScript gives the union them (a discriminated union,
        /// <c>{ valid: true; code: string } | { valid: false; message: string }</c>): each property of a branch, typed as the union
        /// of its branches' types (<c>true | false</c> is <c>boolean</c>), and optional where a branch lacks it or marks it so.
        /// </summary>
        private void UnionMembers(TypeNode type, IReadOnlyList<TypeScriptNode> branches)
        {
            var properties = branches.Select(x => x.List("members").Where(m => m.Is("PropertySignature")).ToList()).ToList();
            foreach (var name in properties.SelectMany(x => x).Select(x => NameOf(x["name"]!)).Distinct(StringComparer.Ordinal))
            {
                var found = properties.Select(x => x.FirstOrDefault(m => NameOf(m["name"]!) == name)).ToList();
                var present = found.OfType<TypeScriptNode>().ToList();
                var types = present.Select(x => x["type"]).OfType<TypeScriptNode>().Select(x => TypeRef(x, module.Strict)).GroupBy(x => x.Text).Select(x => x.First()).ToList();
                var optional = found.Any(x => x is null) || present.Any(x => x["questionToken"] is not null);
                var typed = types.Count switch
                {
                    0 => null,
                    1 => types[0],
                    _ when types.All(x => x.Text is "true" or "false") => new TypeRefNode { Text = "boolean", Name = "boolean", QualifiedName = "boolean", Language = TypeScriptLanguage.LanguageName },
                    _ => new TypeRefNode { Text = string.Join("|", types.Select(x => x.Text)), Name = string.Join("|", types.Select(x => x.Text)), QualifiedName = string.Join("|", types.Select(x => x.Text)), Union = types, Language = TypeScriptLanguage.LanguageName }
                };
                if (typed is not null)
                {
                    typed.Nullable = module.Strict is null ? "unknown" : optional ? "true" : "false";
                }

                type.Members.Add(Member(present[0], "property", typed, present[0].List("modifiers"), access: "public"));
            }
        }

        /// <summary>The constant a type query names, past parentheses: <c>ROLES</c> for <c>(typeof ROLES)</c>.</summary>
        private static string? Queried(TypeScriptNode? type) => type switch
        {
            { Kind: "ParenthesizedType" } => Queried(type["type"]),
            { Kind: "TypeQuery" } when type["exprName"] is { Kind: "Identifier", Value: { } name } => name,
            _ => null
        };

        /// <summary><c>null</c> or <c>undefined</c> in a type: what makes it nullable, never a value of its own.</summary>
        private static bool IsNullish(TypeScriptNode type) =>
            type.Is("UndefinedKeyword") || type.Is("NullKeyword") || type is { Kind: "LiteralType" } && type["literal"]?.Kind is "NullKeyword";

        /// <summary>The initializer of the module's <c>const</c> of this name, past <c>as const</c> and <c>satisfies</c>.</summary>
        private TypeScriptNode? ConstantOf(string name) =>
            module.File.Root.List("statements")
                .Where(x => x.Is("VariableStatement"))
                .Select(x => x["declarationList"])
                .Where(x => x?.Declared == "const")
                .SelectMany(x => x!.List("declarations"))
                .FirstOrDefault(x => x["name"] is { Kind: "Identifier" } named && named.Value == name)?["initializer"] is { } initializer
                ? Unconst(initializer)
                : null;

        private static TypeScriptNode Unconst(TypeScriptNode expression) =>
            Unwrapped(expression) is { Kind: "AsExpression" } cast ? Unconst(cast["expression"]!) : Unwrapped(expression);

        private void Enum(TypeScriptNode declaration, string ns)
        {
            var type = Declare(declaration, ns, "enum");
            foreach (var member in declaration.List("members"))
            {
                type.Members.Add(new MemberNode
                {
                    Name = NameOf(member["name"]!),
                    Kind = "enumMember",
                    Value = member["initializer"] is { } value ? TypeScriptBody.Constant(value, module.Strict) : null,
                    At = member.Span,
                    TextOf = () => member.Canonical
                });
            }
        }

        /// <summary>An interface's or object type's members: its properties, methods and accessors. Index and call signatures aren't members.</summary>
        private void Elements(TypeNode type, IReadOnlyList<TypeScriptNode> members)
        {
            foreach (var member in members)
            {
                switch (member.Kind)
                {
                    case "PropertySignature":
                        type.Members.Add(Member(member, "property", Typed(member["type"], member), member.List("modifiers"), access: "public"));
                        break;
                    case "MethodSignature":
                        type.Members.Add(Member(member, "method", Returns(member), member.List("modifiers"), Parameters(member), TypeParameters(member), access: "public"));
                        break;
                }
            }

            Accessors(type, members);
        }

        /// <summary>
        /// A get and set accessor of one name are one property, its type the getter's, else the setter's parameter's; its body
        /// the getter's, else the setter's.
        /// </summary>
        private void Accessors(TypeNode type, IReadOnlyList<TypeScriptNode> members)
        {
            foreach (var accessors in members.Where(x => x.Kind is "GetAccessor" or "SetAccessor").GroupBy(x => NameOf(x["name"]!)))
            {
                var getter = accessors.FirstOrDefault(x => x.Is("GetAccessor"));
                var setter = accessors.FirstOrDefault(x => x.Is("SetAccessor"));
                var first = accessors.First();
                var written = getter?["type"] ?? setter?.List("parameters").FirstOrDefault()?["type"];
                var property = Member(first, "property", Typed(written, null), first.List("modifiers"),
                    extra: accessors.Select(x => x.Is("GetAccessor") ? "get" : "set").Distinct().ToList());
                type.Members.Add(property);
                if (new[] { getter, setter }.FirstOrDefault(x => x?["body"] is not null) is { } bodied)
                {
                    module.Bodies.Add((property, bodied, type));
                }
            }
        }

        /// <summary>A member's type, nullable when it is optional (<c>name?: string</c>) and the file's tsconfig.json says types state it.</summary>
        private TypeRefNode? Typed(TypeScriptNode? type, TypeScriptNode? member)
        {
            if (type is null)
            {
                return null;
            }

            var written = TypeRef(type, module.Strict);
            if (member?["questionToken"] is not null && module.Strict is not null)
            {
                written.Nullable = "true";
            }

            return written;
        }

        /// <summary>
        /// The value a signal holds, for a property whose own type is left to inference and whose signal states its value's type as
        /// a type argument: Angular's <c>input&lt;string&gt;()</c>, <c>model&lt;T&gt;()</c>, their <c>required</c> forms,
        /// <c>signal&lt;User | null&gt;(null)</c> and <c>computed&lt;T&gt;(...)</c>, as <c>useState&lt;number&gt;(0)</c> types a React
        /// component's state. An optional input or model given no initial value is the type or <c>undefined</c>, as Angular declares
        /// it, so nullable where the file states nullability. With no type argument, TypeScript infers the type: none is read.
        /// </summary>
        private TypeRefNode? SignalValue(TypeScriptNode? initializer)
        {
            if (initializer is null || Unwrapped(initializer) is not { Kind: "CallExpression" } call || call.List("typeArguments").FirstOrDefault() is not { } argument)
            {
                return null;
            }

            var callee = Unwrapped(call["expression"]!);
            var (api, required) = callee.Is("Identifier")
                ? (callee.Value, false)
                : callee.Is("PropertyAccessExpression") && callee["name"]?.Value == "required" ? (callee["expression"]?.Value, true) : (null, false);
            if (api is not ("input" or "model" or "signal" or "computed"))
            {
                return null;
            }

            var value = TypeRef(argument, module.Strict);
            if (api is "input" or "model" && !required && call.List("arguments").Count == 0 && module.Strict is true)
            {
                value.Nullable = "true";
            }

            return value;
        }

        /// <summary>A function declared in the module: a method of the module, or of a component's script, or a React component.</summary>
        private void Function(TypeScriptNode declaration)
        {
            if (declaration["name"]?.Value is not { } name)
            {
                // export default function () { return <main />; } is a component named for its file.
                if (Component(ModuleName(FileName(module.File.Path)), declaration, declaration, "public", null))
                {
                    return;
                }

                // export default function () { }
                Owner();
                module.TopLevel.Add(declaration);
                return;
            }

            if (Component(name, declaration, declaration, Access(declaration), null))
            {
                return;
            }

            if (declaration.Has("DefaultKeyword"))
            {
                module.Default ??= name;
            }

            var owner = Owner();
            var member = Member(declaration, "method", Returns(declaration), declaration.List("modifiers"),
                Parameters(declaration), TypeParameters(declaration), access: Access(declaration), isStatic: true);
            Body(member, declaration, owner);
        }

        /// <summary>The function a variable holds that may render: an arrow function or function, also inside <c>memo(...)</c> or <c>forwardRef(...)</c>.</summary>
        private static TypeScriptNode? Rendering(TypeScriptNode? initializer) => initializer is null ? null : Unwrapped(initializer) switch
        {
            { Kind: "ArrowFunction" or "FunctionExpression" } function => function,
            { Kind: "CallExpression" } call when Unwrapped(call["expression"]!) is var callee
                                                 && (callee.Is("Identifier") ? callee.Value : callee["name"]?.Value) is "memo" or "forwardRef"
                => Rendering(call.List("arguments").FirstOrDefault()),
            _ => null
        };

        /// <summary>
        /// A React function component, when the function is one: named with a capital letter and returning JSX (React renders
        /// only a capitalised tag as a component). It is a <c>component</c> type of its name. Its members are its props (what its
        /// first parameter's type, or a <c>React.FC&lt;Props&gt;</c> variable's, states, the names it destructures from it, or
        /// those it reads from it), its state (each <c>useState</c> or <c>useReducer</c> value) and the functions it declares
        /// (also through <c>useCallback</c>), each private but its props. Its own body, which runs each time it renders, is a
        /// private constructor of its name, so its hooks, calls and JSX are its code. Not in a Vue component's script.
        /// </summary>
        /// <param name="declared">What declares it: the function, or the variable statement holding it.</param>
        /// <param name="variableType">A variable's type, which may give its props: <c>const Cart: React.FC&lt;CartProps&gt;</c>.</param>
        /// <returns>It is one.</returns>
        private bool Component(string name, TypeScriptNode function, TypeScriptNode declared, string access, TypeScriptNode? variableType)
        {
            if (_vue || name.Length == 0 || !char.IsUpper(name[0]) || !ReturnsJsx(function))
            {
                return false;
            }

            var type = new TypeNode { Name = name, Namespace = module.Namespace, Kind = "component", At = declared.Span, Access = access, TextOf = () => declared.Canonical };
            Add(type);
            if (declared.Has("DefaultKeyword"))
            {
                module.Default ??= name;
            }

            var props = function.List("parameters").FirstOrDefault();
            var stated = (props?["type"] ?? variableType?.List("typeArguments").FirstOrDefault()) is { } written ? Signatures(written).Select(Prop).ToList() : [];
            type.Members.AddRange(stated);

            // Its props type, an interface or alias of its file, is its code too, a part of it, whether or not it declares a prop of its
            // own: interface IProps extends FieldRenderProps<string, HTMLInputElement>, FormFieldProps {} for React.FC<IProps>.
            if ((props?["type"] ?? variableType?.List("typeArguments").FirstOrDefault()) is { Kind: "TypeReference" } propsReference && propsReference["typeName"]?.Value is { } propsName
                && module.File.Root.Descendants().FirstOrDefault(x => x.Kind is "InterfaceDeclaration" or "TypeAliasDeclaration" && x["name"]?.Value == propsName) is { } propsType)
            {
                type.Parts.Add(type.At);
                type.Parts.Add(propsType.Span);
            }
            if (props?["name"] is { Kind: "ObjectBindingPattern" } pattern)
            {
                // ({ title, onSave, compact = false }): each name it destructures is a prop, with its default.
                foreach (var element in pattern.List("elements").Where(x => x["dotDotDotToken"] is null))
                {
                    var prop = element["propertyName"] is { } renamed ? NameOf(renamed) : element["name"]?.Value;
                    if (prop is not null && type.Members.All(x => x.Name != prop))
                    {
                        type.Members.Add(Member(element, "property", null, [], name: prop, value: element["initializer"], access: "public"));
                    }
                }
            }
            else if (props?["name"] is { Kind: "Identifier" } named && stated.Count == 0)
            {
                // (props) => props.title, or const { title, navigation } = props: each name it reads from its props.
                foreach (var read in function.Descendants().Where(x => x.Is("PropertyAccessExpression") && x["expression"] is { Kind: "Identifier" } on && on.Value == named.Value)
                             .DistinctBy(x => x["name"]!.Value))
                {
                    type.Members.Add(Member(read, "property", null, [], name: read["name"]!.Value, access: "public"));
                }

                foreach (var element in function.Descendants()
                             .Where(x => x.Is("VariableDeclaration") && x["name"] is { Kind: "ObjectBindingPattern" } && x["initializer"] is { } from && Unwrapped(from) is { Kind: "Identifier" } given && given.Value == named.Value)
                             .SelectMany(x => x["name"]!.List("elements")).Where(x => x["dotDotDotToken"] is null))
                {
                    var prop = element["propertyName"] is { } renamed ? NameOf(renamed) : element["name"]?.Value;
                    if (prop is not null && type.Members.All(x => x.Name != prop))
                    {
                        type.Members.Add(Member(element, "property", null, [], name: prop, value: element["initializer"], access: "public"));
                    }
                }
            }

            var render = Member(declared, "constructor", null, [], Parameters(function), name: name, access: "private");
            type.Members.Add(render);
            if (function["body"] is not null)
            {
                module.Bodies.Add((render, function, type));
            }

            foreach (var statement in function["body"] is { Kind: "Block" } block ? block.List("statements") : [])
            {
                if (statement.Is("FunctionDeclaration") && statement["name"]?.Value is { } inner)
                {
                    Body(Member(statement, "method", Returns(statement), [], Parameters(statement), TypeParameters(statement), name: inner, access: "private"), statement, type);
                    continue;
                }

                foreach (var declaration in statement.Is("VariableStatement") ? statement["declarationList"]!.List("declarations") : [])
                {
                    var initializer = declaration["initializer"] is { } value ? Unwrapped(value) : null;
                    var hook = initializer is { Kind: "CallExpression" } call && Unwrapped(call["expression"]!) is var callee
                        ? (callee.Is("Identifier") ? callee.Value : callee["name"]?.Value)
                        : null;
                    if (declaration["name"] is { Kind: "ArrayBindingPattern" } state && hook is "useState" or "useReducer"
                        && state.List("elements").FirstOrDefault() is { Kind: "BindingElement" } first && first["name"] is { Kind: "Identifier" } held)
                    {
                        // const [count, setCount] = useState<number>(0): count is its state.
                        var stateType = initializer!.List("typeArguments").FirstOrDefault() is { } t && hook == "useState" ? TypeRef(t, module.Strict) : null;
                        type.Members.Add(Member(first, "property", stateType, [], name: held.Value, access: "private", at: declaration, extra: ["state"]));
                        continue;
                    }

                    var local = initializer is { Kind: "ArrowFunction" or "FunctionExpression" } ? initializer
                        : hook == "useCallback" ? initializer!.List("arguments").FirstOrDefault() is { } given ? Unwrapped(given) : null
                        : null;
                    if (declaration["name"] is { Kind: "Identifier" } functionName && local is { Kind: "ArrowFunction" or "FunctionExpression" })
                    {
                        Body(Member(declaration, "method", Returns(local), [], Parameters(local), TypeParameters(local), name: functionName.Value, access: "private",
                            extra: local.Has("AsyncKeyword") ? ["async"] : []), local, type);
                    }
                }
            }

            return true;
        }

        /// <summary>A function returns JSX: an arrow function's expression, or a <c>return</c> of its own, is an element, a fragment, or a condition giving one.</summary>
        private static bool ReturnsJsx(TypeScriptNode function)
        {
            return function["body"] switch
            {
                null => false,
                { Kind: "Block" } block => Returns(block).Any(x => x["expression"] is { } returned && IsJsx(returned)),
                var expression => IsJsx(expression)
            };

            static IEnumerable<TypeScriptNode> Returns(TypeScriptNode node) => node.Children
                .Where(x => x.Kind is not ("ArrowFunction" or "FunctionExpression" or "FunctionDeclaration" or "MethodDeclaration" or "ClassDeclaration" or "ClassExpression"))
                .SelectMany(x => x.Is("ReturnStatement") ? [x] : Returns(x));

            static bool IsJsx(TypeScriptNode expression)
            {
                expression = Unwrapped(expression);
                return expression.Kind switch
                {
                    "JsxElement" or "JsxSelfClosingElement" or "JsxFragment" => true,
                    "ConditionalExpression" => IsJsx(expression["whenTrue"]!) || IsJsx(expression["whenFalse"]!),
                    "BinaryExpression" when expression["operatorToken"]?.Kind is "AmpersandAmpersandToken" or "BarBarToken" or "QuestionQuestionToken"
                        => IsJsx(expression["left"]!) || IsJsx(expression["right"]!),
                    _ => false
                };
            }
        }

        /// <summary>
        /// The members a props type states: an object type's, an interface's or a type alias's the file declares by that name,
        /// or each part of an intersection's.
        /// </summary>
        private IEnumerable<TypeScriptNode> Signatures(TypeScriptNode type) => Stated(type).Where(x => x.Kind is "PropertySignature" or "MethodSignature");

        private IEnumerable<TypeScriptNode> Stated(TypeScriptNode type)
        {
            type = type.Is("ParenthesizedType") ? type["type"]! : type;
            switch (type.Kind)
            {
                case "TypeLiteral":
                    return type.List("members");
                case "IntersectionType":
                    return type.List("types").SelectMany(Stated);
                case "TypeReference" when type["typeName"]?.Value is { } name
                                          && module.File.Root.Descendants().FirstOrDefault(x => x.Kind is "InterfaceDeclaration" or "TypeAliasDeclaration" && x["name"]?.Value == name) is { } declared:
                    return declared.Is("InterfaceDeclaration") ? declared.List("members") : Stated(declared["type"]!);
                default:
                    return [];
            }
        }

        /// <summary>A prop its props type states, as a property: a callback prop (<c>onSave(): void</c>) too.</summary>
        private MemberNode Prop(TypeScriptNode signature) =>
            Member(signature, "property", signature.Is("PropertySignature") ? Typed(signature["type"], signature) : null, signature.List("modifiers"), access: "public");

        /// <summary>
        /// A module's variables: one holding an arrow function or function is a method; a <c>const</c> holding an object
        /// literal is an <c>object</c> type with its members, and a field; any other is a field, which runs when the module loads.
        /// In a component's script, Vue's compiler macros (<c>defineProps</c>, <c>defineEmits</c>, <c>defineModel</c>) give
        /// its props and emits instead.
        /// </summary>
        private void Variables(TypeScriptNode statement)
        {
            var list = statement["declarationList"]!;
            var runs = false;
            foreach (var declaration in list.List("declarations"))
            {
                var initializer = declaration["initializer"] is { } value ? Unwrapped(value) : null;

                // Vue 3.5's reactive props destructure (const { size = 'md' } = defineProps<Props>()) declares the props too.
                if (_vue && initializer is { Kind: "CallExpression" } call && Macro(call, declaration))
                {
                    continue;
                }

                if (declaration["name"] is not { Kind: "Identifier" } name)
                {
                    // const { a, b } = ...: a destructuring declares no member.
                    runs = true;
                    continue;
                }

                if (Rendering(initializer) is { } rendering && Component(name.Value!, rendering, statement, Access(statement), declaration["type"]))
                {
                    continue;
                }

                var owner = Owner();
                if (initializer is { Kind: "ArrowFunction" or "FunctionExpression" } function)
                {
                    var member = Member(declaration, "method", Returns(function), statement.List("modifiers"),
                        Parameters(function), TypeParameters(function), name: name.Value, access: Access(statement), isStatic: true, at: statement, extra: function.Has("AsyncKeyword") ? ["async"] : []);
                    Body(member, function, owner);
                    continue;
                }

                owner.Members.Add(Member(declaration, "field", Typed(declaration["type"], null), statement.List("modifiers"), value: declaration["initializer"], access: Access(statement), isStatic: true, at: statement,
                    extra: list.Declared == "const" ? ["const"] : []));
                if (list.Declared == "const" && initializer is { Kind: "ObjectLiteralExpression" } literal)
                {
                    ObjectType(name.Value!, literal, statement);
                    continue;
                }

                runs |= initializer is not null;
            }

            if (runs)
            {
                module.TopLevel.Add(statement);
            }
        }

        /// <summary>
        /// A <c>const</c> holding an object literal, as a type of its own (<c>export const api = { getProducts() { ... } }</c>):
        /// its methods, and its functions' and values' properties.
        /// </summary>
        private void ObjectType(string name, TypeScriptNode literal, TypeScriptNode statement)
        {
            var type = new TypeNode { Name = name, Namespace = module.Namespace, Kind = "object", At = statement.Span, Access = Access(statement), TextOf = () => statement.Canonical };
            Add(type);
            foreach (var property in literal.List("properties"))
            {
                var value = property["initializer"] is { } initializer ? Unwrapped(initializer) : null;
                switch (property.Kind)
                {
                    case "MethodDeclaration":
                        Body(Member(property, "method", Returns(property), property.List("modifiers"), Parameters(property), TypeParameters(property), access: "public"), property, type);
                        break;
                    case "PropertyAssignment" when value is { Kind: "ArrowFunction" or "FunctionExpression" } function:
                        Body(Member(property, "method", Returns(function), function.List("modifiers"), Parameters(function), TypeParameters(function), access: "public",
                            extra: function.Has("AsyncKeyword") ? ["async"] : []), function, type);
                        break;
                    case "PropertyAssignment":
                        type.Members.Add(Member(property, "property", null, [], value: property["initializer"], access: "public"));
                        break;
                    case "ShorthandPropertyAssignment":
                        type.Members.Add(Member(property, "property", null, [], value: property["name"], access: "public"));
                        break;
                }
            }

            Accessors(type, literal.List("properties"));
        }

        /// <summary>
        /// The type a runtime prop declaration gives: a constructor is the type its values are (<c>Number</c> is <c>number</c>,
        /// <c>Array</c> <c>unknown[]</c>, a class itself), <c>Array as PropType&lt;Item[]&gt;</c> the type it is given, and several
        /// constructors (<c>[String, Number]</c>) their union.
        /// </summary>
        private TypeRefNode? RuntimeType(TypeScriptNode type)
        {
            type = Unwrapped(type);
            if (type.Kind is "AsExpression" or "TypeAssertionExpression" && type["type"] is { } asserted)
            {
                return asserted is { Kind: "TypeReference" } reference && reference["typeName"]?.Canonical is "PropType" or "Vue.PropType" && reference.List("typeArguments") is [var given]
                    ? TypeRef(given, module.Strict)
                    : TypeRef(asserted, module.Strict);
            }

            if (type.Is("ArrayLiteralExpression"))
            {
                var members = type.List("elements").Select(RuntimeType).OfType<TypeRefNode>().ToList();
                return members.Count switch
                {
                    0 => null,
                    1 => members[0],
                    _ => new TypeRefNode
                    {
                        Text = string.Join(" | ", members.Select(x => x.Text)), Name = string.Join(" | ", members.Select(x => x.Text)),
                        QualifiedName = string.Join(" | ", members.Select(x => x.Text)), Union = members, Nullable = "false", Language = TypeScriptLanguage.LanguageName
                    }
                };
            }

            if (!type.Is("Identifier") || type.Value is not { } constructor)
            {
                return null;
            }

            var name = constructor switch
            {
                "String" => "string", "Number" => "number", "Boolean" => "boolean", "Object" => "object", "Symbol" => "symbol", "BigInt" => "bigint",
                "Array" => null, _ => constructor
            };
            if (name is null)
            {
                var item = new TypeRefNode { Text = "unknown", Name = "unknown", QualifiedName = "unknown", Language = TypeScriptLanguage.LanguageName };
                return new TypeRefNode { Text = "unknown[]", Name = "unknown", QualifiedName = "unknown", Arguments = [item], IsArray = true, Language = TypeScriptLanguage.LanguageName };
            }

            return new TypeRefNode { Text = name, Name = name, QualifiedName = name, Language = TypeScriptLanguage.LanguageName };
        }

        /// <summary>
        /// Vue's compiler macros in a component's script: <c>defineProps</c> (also inside <c>withDefaults</c>) gives its props,
        /// as properties; <c>defineEmits</c> its emits, as events; <c>defineModel</c> a two-way prop, and Vue Macros'
        /// <c>defineModels</c> one for each property of its type.
        /// </summary>
        /// <returns>The call is one.</returns>
        private bool Macro(TypeScriptNode call, TypeScriptNode? declaration)
        {
            var component = module.Owner!;
            var (macro, defaults) = call["expression"]?.Value == "withDefaults" && call.List("arguments") is [{ Kind: "CallExpression" } inner, ..] && inner["expression"]?.Value == "defineProps"
                ? (inner, call.List("arguments").ElementAtOrDefault(1))
                : (call, null);
            var given = (defaults?.List("properties") ?? []).Where(x => x.Is("PropertyAssignment")).DistinctBy(x => NameOf(x["name"]!)).ToDictionary(x => NameOf(x["name"]!), x => x["initializer"]);

            // A destructured prop's default is its binding's: const { size = 'md' } = defineProps<Props>().
            foreach (var element in declaration?["name"] is { Kind: "ObjectBindingPattern" } pattern ? pattern.List("elements") : [])
            {
                if ((element["propertyName"] ?? element["name"]) is { Kind: "Identifier" } prop && element["initializer"] is { } fallback)
                {
                    given.TryAdd(prop.Value!, fallback);
                }
            }
            switch (macro["expression"]?.Value)
            {
                case "defineProps":
                {
                    var props = new List<MemberNode>();
                    if (macro.List("typeArguments").FirstOrDefault() is { } declared)
                    {
                        var members = declared.Is("TypeLiteral") ? declared.List("members")
                            : declared.Is("TypeReference") && module.File.Root.List("statements").FirstOrDefault(x => x.Kind is "InterfaceDeclaration" or "TypeAliasDeclaration" && x["name"]?.Value == declared["typeName"]?.Value) is { } named
                                ? named.Is("InterfaceDeclaration") ? named.List("members") : named["type"]?.List("members") ?? []
                                : [];
                        props.AddRange(members.Where(x => x.Is("PropertySignature")).Select(x =>
                            Member(x, "property", Typed(x["type"], x), x.List("modifiers"), value: given.GetValueOrDefault(NameOf(x["name"]!)), access: "public")));
                    }
                    else if (macro.List("arguments").FirstOrDefault() is { } runtime)
                    {
                        // defineProps(['id']), or defineProps({ id: String, count: { type: Number, default: 1 } }).
                        props.AddRange(runtime.List("elements").Where(x => x.Is("StringLiteral")).Select(x => Member(x, "property", null, [], name: x.Value, access: "public")));
                        foreach (var prop in runtime.List("properties").Where(x => x.Is("PropertyAssignment")))
                        {
                            var options = prop["initializer"]!;
                            var type = options.Is("ObjectLiteralExpression") ? options.List("properties").FirstOrDefault(x => x["name"]?.Value == "type")?["initializer"] : options;
                            var value = options.Is("ObjectLiteralExpression") ? options.List("properties").FirstOrDefault(x => x["name"]?.Value == "default")?["initializer"] : null;
                            props.Add(Member(prop, "property", type is null ? null : RuntimeType(type), [], value: value, access: "public"));
                        }
                    }

                    component.Members.AddRange(props);
                    return true;
                }
                case "defineEmits":
                {
                    if (macro.List("typeArguments").FirstOrDefault() is { Kind: "TypeLiteral" } declared)
                    {
                        foreach (var member in declared.List("members"))
                        {
                            // (e: 'change', id: number): void, or change: [id: number].
                            if (member.Is("CallSignature") && member.List("parameters") is [var e, ..] && e["type"]?["literal"]?.Value is { } name)
                            {
                                component.Members.Add(Member(member, "event", null, [], ParametersOf(member.List("parameters").Skip(1)), name: name, access: "public"));
                            }
                            else if (member.Is("PropertySignature") && member["type"] is { Kind: "TupleType" } tuple)
                            {
                                var parameters = tuple.List("elements").Select((x, i) => new ParameterNode
                                {
                                    Name = x["name"]?.Value ?? $"arg{i}", Type = x["type"] is { } t ? TypeRef(t, module.Strict) : TypeRef(x, module.Strict), At = x.Span, TextOf = () => x.Canonical
                                }).ToList();
                                component.Members.Add(Member(member, "event", null, [], parameters, access: "public"));
                            }
                        }
                    }
                    else if (macro.List("arguments").FirstOrDefault() is { } runtime)
                    {
                        component.Members.AddRange(runtime.List("elements").Where(x => x.Is("StringLiteral")).Select(x => Member(x, "event", null, [], name: x.Value, access: "public")));
                        component.Members.AddRange(runtime.List("properties").Where(x => x.Kind is "PropertyAssignment" or "MethodDeclaration").Select(x => Member(x, "event", null, [], access: "public")));
                    }

                    return true;
                }
                case "defineModel":
                {
                    var name = macro.List("arguments").FirstOrDefault() is { Kind: "StringLiteral" } named ? named.Value! : "modelValue";
                    var type = macro.List("typeArguments").FirstOrDefault() is { } t ? TypeRef(t, module.Strict) : null;
                    component.Members.Add(Member(declaration ?? macro, "property", type, [], name: name, access: "public", extra: ["model"]));
                    return true;
                }
                case "defineModels":
                {
                    // Vue Macros' defineModels<{ modelValue: string }>(): a two-way prop for each property of its type, as
                    // defineModel gives one; one marked optional (modelValue?: string) may be given none.
                    var declared = macro.List("typeArguments").FirstOrDefault() is { } typed && typed.Is("TypeReference")
                        && module.File.Root.List("statements").FirstOrDefault(x => x.Kind is "InterfaceDeclaration" or "TypeAliasDeclaration" && x["name"]?.Value == typed["typeName"]?.Value) is { } named
                            ? named.Is("InterfaceDeclaration") ? named.List("members") : named["type"]?.List("members") ?? []
                            : macro.List("typeArguments").FirstOrDefault()?.List("members") ?? [];
                    component.Members.AddRange(declared.Where(x => x.Is("PropertySignature")).Select(x =>
                        Member(x, "property", Typed(x["type"], x), x.List("modifiers"), access: "public", extra: ["model"])));
                    return true;
                }
                case "defineExpose" or "defineOptions" or "defineSlots":
                    return true;
                default:
                    return false;
            }
        }

        private void Body(MemberNode member, TypeScriptNode function, TypeNode owner)
        {
            owner.Members.Add(member);
            if (function["body"] is not null)
            {
                module.Bodies.Add((member, function, owner));
            }
        }

        /// <param name="value">Its initializer, read as a value once every module is (see <see cref="TypeScriptBody.Constant"/>).</param>
        /// <param name="access">Its access when no modifier says: a class member's is <c>public</c>.</param>
        /// <param name="at">The node it is declared by, when it isn't <paramref name="declaration"/>: a variable's statement.</param>
        /// <param name="extra">Modifiers TypeScript doesn't write as one: <c>const</c>, <c>async</c> on an arrow function, <c>get</c> and <c>set</c>.</param>
        private MemberNode Member(TypeScriptNode declaration, string kind, TypeRefNode? type, IReadOnlyList<TypeScriptNode> modifiers, IReadOnlyList<ParameterNode>? parameters = null,
            IReadOnlyList<string>? typeParameters = null, TypeScriptNode? value = null, string? name = null, string access = "public", bool isStatic = false, TypeScriptNode? at = null, IReadOnlyList<string>? extra = null)
        {
            var written = modifiers.Where(x => !x.Is("Decorator")).Select(x => x.Source).ToList();
            var declared = at ?? declaration;
            var memberName = name ?? NameOf(declaration["name"]!);
            var member = new MemberNode
            {
                Name = memberName,
                Kind = kind,
                Type = type,
                IsStatic = isStatic || written.Contains("static"),
                Parameters = parameters ?? [],
                Attributes = Decorators(declaration),
                Access = memberName.StartsWith('#') ? "private" : written.FirstOrDefault(x => x is "public" or "private" or "protected") ?? access,
                Modifiers = written.Where(x => x is not ("public" or "private" or "protected" or "static" or "export" or "default")).Concat(extra ?? []).ToList(),
                Value = value is null ? null : TypeScriptBody.Constant(value, module.Strict),
                TypeParameters = typeParameters ?? [],
                At = declared.Span,
                TextOf = () => declared.Canonical
            };
            if (value is not null && kind is "field" or "property")
            {
                module.Initializers[member] = value;
            }

            return member;
        }

        /// <summary>
        /// A function's return type as written, as a call that passes no type arguments gets it: a type parameter with a default
        /// that none of its parameters is typed by is its default (<c>getOrders&lt;T = Order&gt;(page: number): Page&lt;T&gt;</c>
        /// returns <c>Page&lt;Order&gt;</c>), as no argument can fix it. Null when it leaves TypeScript to infer it.
        /// </summary>
        private TypeRefNode? Returns(TypeScriptNode function)
        {
            if (function["type"] is not { } type)
            {
                return null;
            }

            var typed = function.List("parameters").Select(x => x["type"]).OfType<TypeScriptNode>()
                .SelectMany(x => x.Descendants().Prepend(x))
                .Where(x => x.Is("TypeReference") && x["typeName"] is { Kind: "Identifier" })
                .Select(x => x["typeName"]!.Value)
                .ToHashSet(StringComparer.Ordinal);
            var defaults = function.List("typeParameters")
                .Where(x => x["name"]?.Value is { } name && x["default"] is not null && !typed.Contains(name))
                .ToDictionary(x => x["name"]!.Value!, x => x["default"]!, StringComparer.Ordinal);
            return TypeRef(type, module.Strict, defaults.Count > 0 ? defaults : null);
        }

        private IReadOnlyList<ParameterNode> Parameters(TypeScriptNode function) => ParametersOf(function.List("parameters"));

        private IReadOnlyList<ParameterNode> ParametersOf(IEnumerable<TypeScriptNode> parameters) => parameters.Select(x => Parameter(x, module.Strict)).ToList();

        private static IReadOnlyList<string> TypeParameters(TypeScriptNode declaration) => declaration.List("typeParameters").Select(x => x["name"]!.Value!).ToList();

        private static IReadOnlyList<AttributeNode> Decorators(TypeScriptNode declaration) =>
            declaration.List("modifiers").Where(x => x.Is("Decorator")).Select(Decorator).ToList();
    }

    /// <summary>A parameter: its name (a destructuring pattern's as written, and unnamed), type, default and decorators.</summary>
    internal static ParameterNode Parameter(TypeScriptNode parameter, bool? strict)
    {
        var type = parameter["type"] is { } written ? TypeRef(written, strict) : null;
        if (type is not null && parameter["questionToken"] is not null && strict is not null)
        {
            type.Nullable = "true";
        }

        // ...items: T[] takes any number.
        return new ParameterNode
        {
            Name = parameter["name"] is { Kind: "Identifier" } name ? name.Value! : parameter["name"]!.Canonical,
            Type = type,
            Attributes = parameter.List("modifiers").Where(x => x.Is("Decorator")).Select(Decorator).ToList(),
            Default = parameter["initializer"]?.Canonical,
            IsOptional = parameter["questionToken"] is not null || parameter["dotDotDotToken"] is not null,
            Unnamed = parameter["name"]?.Kind is "ObjectBindingPattern" or "ArrayBindingPattern",
            At = parameter.Span,
            TextOf = () => parameter.Canonical
        };
    }

    /// <summary>
    /// A decorator as an attribute: <c>@Input()</c> is <c>Input</c>; <c>@Component({ selector: 'app-cart' })</c> is
    /// <c>Component</c>, an object literal's properties its named arguments.
    /// </summary>
    internal static AttributeNode Decorator(TypeScriptNode decorator)
    {
        var expression = decorator["expression"]!;
        var (callee, arguments) = expression.Is("CallExpression") ? (expression["expression"]!, expression.List("arguments")) : (expression, []);
        var values = new List<AttributeValueNode>();
        var named = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var argument in arguments)
        {
            if (argument.Is("ObjectLiteralExpression"))
            {
                foreach (var property in argument.List("properties").Where(x => x.Is("PropertyAssignment")))
                {
                    var value = AttributeValue(property["initializer"]!, NameOf(property["name"]!));
                    named[value.Name!] = value.Literal ?? value.Text;
                    values.Add(value);
                }
            }
            else
            {
                values.Add(AttributeValue(argument, null));
            }
        }

        return new AttributeNode
        {
            Name = callee.Is("PropertyAccessExpression") ? callee["name"]!.Value! : callee.Value ?? callee.Canonical,
            Arguments = values.Where(x => x.Name is null).Select(x => x.Literal ?? x.Text).ToList(),
            Named = named,
            Values = values,
            At = decorator.Span
        };
    }

    private static AttributeValueNode AttributeValue(TypeScriptNode value, string? name) => new()
    {
        Name = name,
        Text = value.Canonical,
        Literal = TypeScriptBody.LiteralOf(value, null)?.Value,
        Items = value.Is("ArrayLiteralExpression") ? value.List("elements").Select(x => AttributeValue(x, null)).ToList() : [],
        At = value.Span
    };
}
