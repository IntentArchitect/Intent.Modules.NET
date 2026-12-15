using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Intent.Modules.Common.DriftEngine.Code;
using Microsoft.AspNetCore.Razor.Language;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Intent.Modules.Common.DriftEngine.Stacks.CSharp;

/// <summary>
/// The C# reader (code-reader.md): parses each file with Roslyn, syntax only. It never builds, loads or runs the code
/// (decision 3), so names aren't resolved; types compare by name. A Razor component is the C# the Razor compiler generates
/// for it (<see cref="RazorFile"/>), one type with its code-behind.
/// </summary>
internal static class CSharpReader
{
    private static readonly HashSet<string> PredefinedValueTypes =
    [
        "bool", "byte", "sbyte", "char", "decimal", "double", "float", "int", "uint", "nint", "nuint", "long", "ulong", "short", "ushort"
    ];

    // Common value types of the base library. A type declared as a struct or enum in the code graph is known too.
    private static readonly HashSet<string> LibraryValueTypes =
    [
        "Guid", "DateTime", "DateTimeOffset", "DateOnly", "TimeOnly", "TimeSpan", "Decimal", "Int16", "Int32", "Int64", "Boolean", "Byte", "Double", "Single", "Char"
    ];

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    /// <param name="root">The output folder.</param>
    /// <param name="files">In-scope paths relative to <paramref name="root"/>, with <c>/</c> separators.</param>
    /// <param name="graph">The graph it adds the files, types and members to, and its <see cref="CSharpSyntax"/>.</param>
    /// <param name="cancellationToken">Checked file by file, and body by body.</param>
    public static void Read(string root, IReadOnlyList<string> files, CodeGraph graph, CancellationToken cancellationToken)
    {
        var syntax = new CSharpSyntax(graph);
        graph.Set(syntax);
        var projects = new Dictionary<string, Project>(StringComparer.Ordinal);
        foreach (var project in files.Where(x => x.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)).Concat(ProjectsOnDisk(root, files)))
        {
            bool? nullable = null;
            string? rootNamespace = null;
            var addsImports = true;
            IReadOnlyList<string> references = [];
            IReadOnlyList<string> buildImports = [];
            try
            {
                (nullable, rootNamespace, addsImports, references, buildImports) = ProjectSettings(root, project);
            }
            catch (System.Xml.XmlException e)
            {
                graph.Failures.Add((project, e.Message));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                graph.Failed(project, e);
            }

            projects[Path.GetDirectoryName(project)!.Replace('\\', '/')] = new Project(project, nullable, rootNamespace, addsImports, buildImports);
            graph.ProjectReferences[project] = references;
        }

        var parts = new Dictionary<string, TypeNode>(StringComparer.Ordinal);
        var extensionParts = new Dictionary<TypeNode, int?>();
        var referenceTypesNullable = new List<(TypeRefNode Ref, bool Context)>();
        var bodies = new List<(MemberNode Member, SyntaxNode Body, TypeNode Owner, string File)>();
        var topLevel = new List<(FileNode Node, IReadOnlyList<SyntaxNode> Statements, string File)>();
        var razorEngines = new Dictionary<string, RazorProjectEngine>(StringComparer.Ordinal);

        // Razor components first, so a component's code-behind (X.razor.cs) is a part of the component; MVC views and Razor
        // Pages (.cshtml) are Razor too. _ViewImports.cshtml holds no view and nothing the graph keeps, so it isn't read.
        var razorFiles = files.Where(x => x.EndsWith(".razor", StringComparison.OrdinalIgnoreCase))
            .Concat(files.Where(x => RazorFile.IsCshtml(x) && !Path.GetFileName(x).Equals("_ViewImports.cshtml", StringComparison.OrdinalIgnoreCase)));
        foreach (var file in razorFiles.Concat(files.Where(x => x.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))))
        {
            cancellationToken.ThrowIfCancellationRequested();
            graph.ReadFile(file, () => Declare(file));
        }

        // One file's parse and declarations: a file the reader throws on is that file's failure, and the rest are still read.
        void Declare(string file)
        {
            var parse = Stopwatch.GetTimestamp();
            var governing = Governing(file, projects);
            if (governing is { Nullable: null })
            {
                graph.UngovernedFiles[file] = governing.Path;
            }

            RazorFile? razor = null;
            SyntaxTree tree;
            if (file.EndsWith(".razor", StringComparison.OrdinalIgnoreCase) || RazorFile.IsCshtml(file))
            {
                try
                {
                    var rootNamespace = governing is null ? null : governing.RootNamespace ?? Path.GetFileNameWithoutExtension(governing.Path).Replace(' ', '_');
                    var views = RazorFile.IsCshtml(file);
                    var key = (views ? "cshtml:" : "") + (rootNamespace ?? "");
                    if (!razorEngines.TryGetValue(key, out var engine))
                    {
                        razorEngines[key] = engine = RazorFile.Engine(root, rootNamespace, views);
                    }

                    razor = RazorFile.Generate(root, file, governing is null ? null : Path.GetDirectoryName(governing.Path)!.Replace('\\', '/'), engine);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
                {
                    graph.Failures.Add((file, e.Message));
                    return;
                }

                tree = razor.Tree;

                // _ViewStart.cshtml configures the views of its folder (their layout) and is no view itself: its code is kept for
                // the extensions that read views, with no file or type of its own, as no designer has a construct for it.
                if (RazorFile.IsViewConfiguration(file))
                {
                    syntax.Trees[file] = tree;
                    graph.Timed("parse", parse);
                    return;
                }
            }
            else
            {
                tree = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, file)), path: file);
            }

            graph.Timed("parse", parse);
            var declarations = Stopwatch.GetTimestamp();
            var nullableContext = tree.GetText().ToString().Contains("#nullable enable", StringComparison.Ordinal) || governing?.Nullable == true;
            if (nullableContext)
            {
                syntax.NullableContexts.Add(file);
            }

            syntax.Trees[file] = tree;
            var fileNode = FileOf(tree.GetRoot(), file, governing, razor);
            graph.Files.Add(fileNode);

            // A file of only using directives and assembly attributes (GlobalUsings.cs, GlobalSuppressions.cs), or an
            // _Imports.razor of only @using lines, declares nothing a designer could state, so unmodelled.file doesn't ask for it.
            if (razor is null ? tree.GetRoot() is CompilationUnitSyntax compiled && DeclaresNothing(compiled.Members) : razor.OnlyNames)
            {
                graph.NothingToState[file] = razor is null
                    ? "it declares nothing: only using directives and assembly attributes"
                    : "it only brings names into scope with @using and @namespace";
            }
            if (tree.GetRoot() is CompilationUnitSyntax unit && unit.Members.OfType<GlobalStatementSyntax>().ToList() is { Count: > 0 } statements)
            {
                topLevel.Add((fileNode, statements, file));
            }

            // A component's generated code declares its class, and the types its @code declares; an _Imports.razor's none.
            foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>()
                         .Where(x => razor is null || x == razor.Component || !razor.IsImports && razor.IsWritten(x)))
            {
                var component = razor is not null && declaration == razor.Component;
                var kind = component ? "component" : Kind(declaration);
                var ns = Namespace(declaration);
                var name = declaration.Identifier.Text;

                // A nested type is named in its containing types, as C# names it: Create.Command is
                // Application.Activities.Create.Command, so the Command of each request class is a type of its own (its
                // containers read as namespace segments, as a folder per request class models them). A Razor component's
                // generated class contains what its @code declares, but no one writes it, so those are its namespace's.
                if (declaration.Ancestors().OfType<BaseTypeDeclarationSyntax>().Where(x => razor is null || x != razor.Component).Reverse().Select(x => x.Identifier.Text).ToList()
                    is { Count: > 0 } containers)
                {
                    ns = string.Join(".", ns.Length == 0 ? containers : containers.Prepend(ns));
                }

                // With neither a project's root namespace nor an @namespace, Razor names a component by its checksum
                // (__GeneratedComponent.AspNetCore_<sha>); it is still the component its file names, in no known namespace.
                if (component && ns == "__GeneratedComponent")
                {
                    (ns, name) = ("", Path.GetFileNameWithoutExtension(file));
                }

                // A generic type is another type than the one of its name without type parameters: Result<T> : Result isn't
                // a part of Result.
                var arity = declaration is TypeDeclarationSyntax { TypeParameterList.Parameters.Count: > 0 and var count } ? count : 0;
                var key = arity > 0 ? $"{ns}.{name}`{arity}" : $"{ns}.{name}";
                if (!parts.TryGetValue(key, out var type))
                {
                    type = new TypeNode
                    {
                        Name = name,
                        Namespace = ns,
                        Kind = kind,
                        At = SpanOf(declaration, file),
                        TextOf = component ? () => razor!.Canonical : () => Canonical(declaration)
                    };
                    parts.Add(key, type);
                    graph.Types.Add(type);
                }

                type.Files.Add(file);
                type.Parts.Add(SpanOf(declaration, file));
                type.IsAbstract |= declaration.Modifiers.Any(SyntaxKind.AbstractKeyword);
                type.IsStatic |= declaration.Modifiers.Any(SyntaxKind.StaticKeyword);
                type.IsPartial |= declaration.Modifiers.Any(SyntaxKind.PartialKeyword);
                // A Razor component or view is the framework's to render, whatever access the class Razor generates for it has.
                if (component)
                {
                    type.Access = "public";
                }
                else if (AccessWritten(declaration.Modifiers) is { } access)
                {
                    type.Access = access;
                }
                else if (type.Files.Count == 1)
                {
                    type.Access = declaration.Parent is BaseTypeDeclarationSyntax ? "private" : "internal";
                }

                if (declaration is TypeDeclarationSyntax { TypeParameterList: { } typeParameters })
                {
                    type.TypeParameters = typeParameters.Parameters.Select(x => x.Identifier.Text).ToList();
                }

                type.Attributes.AddRange(AttributesOf(declaration.AttributeLists, file));
                var bases = (declaration.BaseList?.Types ?? []).Select(x => TypeRef(x.Type)).ToList();
                type.BaseTypes.AddRange(bases);

                // A base's type arguments bind its members' types (ValueChangedMessage<int>'s T Value is an int), so they state nullability too.
                foreach (var typeRef in bases.SelectMany(x => x.Arguments).SelectMany(WithArguments))
                {
                    referenceTypesNullable.Add((typeRef, nullableContext));
                }

                foreach (var (member, body) in Members(declaration, file, razor))
                {
                    type.Members.Add(member);

                    // An extension method adds to another type: no designer states it on the class that holds it, and what it
                    // does is stated where the code calling it is described.
                    if (body is MethodDeclarationSyntax { ParameterList.Parameters: [var first, ..] } && first.Modifiers.Any(SyntaxKind.ThisKeyword))
                    {
                        graph.Unmodellable[member] = "it is an extension method, which adds to another type: the model states what it does where the code calling it is described";
                    }
                    if (body is not null)
                    {
                        bodies.Add((member, body, type, file));
                    }

                    // Type arguments too: Task<Buyer?> returns a nullable Buyer.
                    foreach (var typeRef in member.Parameters.Select(x => x.Type).Prepend(member.Type).OfType<TypeRefNode>().SelectMany(WithArguments))
                    {
                        referenceTypesNullable.Add((typeRef, nullableContext));
                    }
                }

                if (!component)
                {
                    extensionParts[type] = extensionParts.TryGetValue(type, out var sofar)
                        ? Combine(sofar, ExtensionMethods(declaration))
                        : ExtensionMethods(declaration);
                }
            }

            // A delegate is a function type the code names (delegate Task SubscribeCallback<in T>(T payload)), as a TypeScript
            // alias of a function type is: what it aliases is a function, so no member is typed by it where none takes a Func.
            foreach (var declaration in razor is null ? tree.GetRoot().DescendantNodes().OfType<DelegateDeclarationSyntax>() : [])
            {
                var containers = declaration.Ancestors().OfType<BaseTypeDeclarationSyntax>().Reverse().Select(x => x.Identifier.Text).ToList();
                var ns = Namespace(declaration);
                graph.Types.Add(new TypeNode
                {
                    Name = declaration.Identifier.Text,
                    Namespace = containers.Count == 0 ? ns : string.Join(".", ns.Length == 0 ? containers : containers.Prepend(ns)),
                    Kind = "delegate",
                    Aliases = new TypeRefNode { Text = Canonical(declaration), Name = declaration.Identifier.Text, QualifiedName = declaration.Identifier.Text, IsFunction = true, Unnamed = true, Language = CSharpLanguage.LanguageName },
                    TypeParameters = declaration.TypeParameterList?.Parameters.Select(x => x.Identifier.Text).ToList() ?? [],
                    Access = AccessWritten(declaration.Modifiers) ?? (declaration.Parent is BaseTypeDeclarationSyntax ? "private" : "internal"),
                    At = SpanOf(declaration, file),
                    TextOf = () => Canonical(declaration)
                });
            }

            graph.Timed("declarations", declarations);
        }

        BindNestedUsings(graph, syntax);

        // A static class that only adds extension methods to other types is no type a designer describes: what its methods do
        // is stated where the code calling them is described (a handler mapping with ToOrderItemsDTO()).
        foreach (var (type, methods) in extensionParts)
        {
            if (type.IsStatic && methods > 0)
            {
                graph.StatedByOwner[type] = "it only adds extension methods to other types, which the model states where the code calling them is described";
            }
        }

        // What a body's calls are made on, and what their arguments are, can depend on any type, so bodies are read last, and
        // so are initializers, whose names can be another type's constants.
        var started = Stopwatch.GetTimestamp();
        foreach (var (member, body, owner, file) in bodies)
        {
            cancellationToken.ThrowIfCancellationRequested();
            graph.ReadFile(file, () =>
            {
                if (body is EqualsValueClauseSyntax initializer)
                {
                    member.Value = new CSharpBody([initializer], owner, file, graph).Initializer(initializer.Value);
                }
                else
                {
                    member.Body = new CSharpBody([body], owner, file, graph).Member((BaseMethodDeclarationSyntax)body, member.Parameters);
                }
            });
        }

        graph.Timed("bodies", started);

        // Top-level statements are the global namespace's Program's, which a partial Program class can add members to.
        started = Stopwatch.GetTimestamp();
        foreach (var (node, statements, file) in topLevel)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var program = parts.GetValueOrDefault(".Program") ?? new TypeNode { Name = "Program", Namespace = "", Kind = "class", At = SpanOf(statements[0], file) };
            graph.ReadFile(file, () => node.TopLevel = new CSharpBody(statements, program, file, graph).TopLevel());
        }

        graph.Timed("top-level", started);

        // Nullability needs to know which names are value types, which the whole graph tells.
        started = Stopwatch.GetTimestamp();
        var valueTypes = ValueTypes(graph);
        foreach (var (typeRef, context) in referenceTypesNullable)
        {
            typeRef.Nullable = Nullability(typeRef, context, valueTypes);
        }

        graph.Timed("nullability", started);
    }

    internal static TypeRefNode TypeOf(TypeSyntax syntax, string file, CSharpSyntax csharp, CodeGraph graph)
    {
        var type = TypeRef(syntax);
        type.Nullable = Nullability(type, csharp.NullableContexts.Contains(file), ValueTypes(graph));
        return type;
    }

    private static HashSet<string> ValueTypes(CodeGraph graph) => graph.Types.Where(x => x.Kind is "struct" or "enum").Select(x => x.Name).ToHashSet(StringComparer.Ordinal);

    private static IEnumerable<TypeRefNode> WithArguments(TypeRefNode type) => type.Arguments.SelectMany(WithArguments).Prepend(type);

    private static string Nullability(TypeRefNode type, bool context, HashSet<string> valueTypes) =>
        type.NullableMarked || type.Name == "Nullable"
            ? "true"
            : !type.IsArray && (type.IsPredefinedValueType || LibraryValueTypes.Contains(type.Name) || valueTypes.Contains(type.Name))
                ? "false"
                : context ? "false" : "unknown";

    /// <summary>
    /// A file's declared namespaces and its <c>using</c> directives. A fully qualified name used inline isn't an import,
    /// so it isn't seen. A Razor file's are its own <c>@using</c>s; its <c>_Imports.razor</c> files' are theirs, which it
    /// has imports from. Its imports are all known (<see cref="FileNode.ImportsKnown"/>) when a project governs it that adds
    /// none of its own, unless it is Razor's, whose compiler adds its own and whose <c>_Imports.razor</c> may be out of scope.
    /// </summary>
    private static FileNode FileOf(SyntaxNode root, string file, Project? project, RazorFile? razor) => new()
    {
        Path = file,
        Language = CSharpLanguage.LanguageName,
        Project = project?.Path,
        ImportsKnown = project is { AddsImports: false } && razor is null,
        BuildImports = project?.BuildImports ?? [],
        ReferencesOf = () => References(root, file, razor),
        CommentsOf = () => Comments(root, file, razor),
        CatchesOf = () => Catches(root, file, razor),
        SuppressionsOf = () => Suppressions(root, file, razor),
        Namespaces = razor is { IsImports: true } ? [] : root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().Select(x => Namespace(x.Name)).Distinct().ToList(),
        ImportsFrom = razor?.ImportsFrom ?? [],
        Markup = razor?.Markup ?? [],
        // A Razor component's C# is generated, so its diagnostics don't say where the component's own markup is broken.
        Errors = razor is not null ? [] : root.SyntaxTree.GetDiagnostics().Where(x => x.Severity == DiagnosticSeverity.Error)
            .Select(x => (Diagnostic: x, Lines: x.Location.GetLineSpan()))
            .Select(x => new SyntaxError(new Span(file, x.Lines.StartLinePosition.Line + 1, x.Lines.StartLinePosition.Character + 1, x.Lines.EndLinePosition.Line + 1, x.Lines.EndLinePosition.Character + 1),
                $"{x.Diagnostic.Id}: {x.Diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture)}"))
            .ToList(),
        Imports = root.DescendantNodes().OfType<UsingDirectiveSyntax>()
            .Where(x => x.NamespaceOrType is not null && (razor is null || razor.IsOwn(x)))
            .Select(x => new ImportNode
            {
                Target = Whitespace.Replace(x.NamespaceOrType!.ToString(), "").Replace("global::", ""),
                Text = razor is null ? Whitespace.Replace(x.ToString(), " ").Trim() : "@" + Whitespace.Replace(x.ToString(), " ").Trim().TrimEnd(';'),
                Alias = x.Alias?.Name.Identifier.Text,
                Static = x.StaticKeyword.IsKind(SyntaxKind.StaticKeyword),
                Wildcard = x.Alias is null && !x.StaticKeyword.IsKind(SyntaxKind.StaticKeyword),
                Global = x.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword),
                At = SpanOf(x, file)
            })
            .ToList()
    };

    /// <summary>
    /// A <c>using</c> written inside a namespace names what C# finds from that namespace outwards, the innermost first:
    /// <c>namespace Domain; using Credits;</c> imports <c>Domain.Credits</c> when the code declares it, as
    /// <c>namespace Application.UseCases.Deposit; using Services;</c> imports <c>Application.Services</c>. Each is bound once
    /// every file's namespaces and types are known; one that names none of the code's is a library's, as written.
    /// </summary>
    private static void BindNestedUsings(CodeGraph graph, CSharpSyntax syntax)
    {
        var namespaces = graph.Files.Where(x => x.Language == CSharpLanguage.LanguageName).SelectMany(x => x.Namespaces)
            .SelectMany(x => x.Split('.').Select((_, i) => string.Join(".", x.Split('.').Take(i + 1))))
            .ToHashSet(StringComparer.Ordinal);
        var types = graph.Types.Select(x => x.Namespace.Length == 0 ? x.Name : $"{x.Namespace}.{x.Name}").ToHashSet(StringComparer.Ordinal);
        foreach (var file in graph.Files.Where(x => x.Path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            if (!syntax.Trees.TryGetValue(file.Path, out var tree) || file.Imports is not List<ImportNode> imports)
            {
                continue;
            }

            var usings = tree.GetRoot().DescendantNodes().OfType<UsingDirectiveSyntax>().Where(x => x.NamespaceOrType is not null).ToList();
            for (var i = 0; i < imports.Count && usings.Count == imports.Count; i++)
            {
                if (usings[i].Parent is not BaseNamespaceDeclarationSyntax declaration || usings[i].NamespaceOrType is AliasQualifiedNameSyntax)
                {
                    continue;
                }

                var import = imports[i];
                var enclosing = Namespace(declaration.Name).Split('.');
                var bound = Enumerable.Range(1, enclosing.Length).Reverse()
                    .Select(n => $"{string.Join(".", enclosing.Take(n))}.{import.Target}")
                    .FirstOrDefault(x => import.Wildcard ? namespaces.Contains(x) : types.Contains(x) || namespaces.Contains(x));
                if (bound is not null)
                {
                    imports[i] = new ImportNode
                    {
                        Target = bound, Text = import.Text, Alias = import.Alias, Static = import.Static, Wildcard = import.Wildcard, Global = import.Global, At = import.At
                    };
                }
            }
        }
    }

    /// <summary>A namespace declaration's qualified name, including the namespaces it is nested in.</summary>
    private static string Namespace(NameSyntax name) =>
        string.Join(".", name.AncestorsAndSelf().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(x => x.Name.ToString()));

    /// <summary>
    /// The members a type declares, each with its declaration when it has a body to read. A Razor component's are those
    /// written in its file: its <c>@code</c>'s and its <c>@inject</c>s', not what the compiler writes from its markup.
    /// </summary>
    /// <returns>Each member, with what its body pass reads: a method's or constructor's declaration, or a field's or property's initializer.</returns>
    private static IEnumerable<(MemberNode Member, SyntaxNode? Body)> Members(BaseTypeDeclarationSyntax declaration, string file, RazorFile? razor)
    {
        if (declaration is EnumDeclarationSyntax @enum)
        {
            foreach (var member in @enum.Members)
            {
                yield return (new MemberNode { Name = member.Identifier.Text, Kind = "enumMember", Value = ValueOf(member.EqualsValue, file), At = SpanOf(member, file), TextOf = () => Canonical(member) }, null);
            }

            yield break;
        }

        var type = (TypeDeclarationSyntax)declaration;

        // A primary constructor; a positional record's parameters are also its properties.
        if (type.ParameterList is { } primary)
        {
            if (type is RecordDeclarationSyntax)
            {
                foreach (var parameter in primary.Parameters)
                {
                    yield return (new MemberNode { Name = parameter.Identifier.Text, Kind = "property", Type = parameter.Type is null ? null : TypeRef(parameter.Type), Attributes = AttributesOf(parameter.AttributeLists, file), At = SpanOf(parameter, file), TextOf = () => Canonical(parameter) }, null);
                }
            }

            yield return (new MemberNode { Name = type.Identifier.Text, Kind = "constructor", IsPrimary = true, Parameters = ParametersOf(primary, file), Access = type.Modifiers.Any(SyntaxKind.AbstractKeyword) ? "protected" : "public", At = SpanOf(primary, file), TextOf = () => Canonical(primary) }, null);
        }

        foreach (var member in type.Members.Where(x => razor is null || razor.IsWritten(x)))
        {
            switch (member)
            {
                case PropertyDeclarationSyntax property:
                    yield return (new MemberNode { Name = property.Identifier.Text, Kind = "property", Type = TypeRef(property.Type), IsStatic = property.Modifiers.Any(SyntaxKind.StaticKeyword), Attributes = AttributesOf(property.AttributeLists, file), Access = AccessOf(property.Modifiers, type), Modifiers = ModifiersOf(property.Modifiers), Value = ValueOf(property.Initializer, file), At = SpanOf(property, file), TextOf = () => razor?.TextOf(property) ?? Canonical(property) }, property.Initializer);
                    break;
                case FieldDeclarationSyntax field:
                    foreach (var variable in field.Declaration.Variables)
                    {
                        // A constant is a static member, though C# forbids writing static on it.
                        yield return (new MemberNode { Name = variable.Identifier.Text, Kind = "field", Type = TypeRef(field.Declaration.Type), IsStatic = field.Modifiers.Any(SyntaxKind.StaticKeyword) || field.Modifiers.Any(SyntaxKind.ConstKeyword), Attributes = AttributesOf(field.AttributeLists, file), Access = AccessOf(field.Modifiers, type), Modifiers = ModifiersOf(field.Modifiers), Value = ValueOf(variable.Initializer, file), At = SpanOf(field, file), TextOf = () => Canonical(field) }, variable.Initializer);
                    }

                    break;
                case MethodDeclarationSyntax method:
                    yield return (new MemberNode { Name = method.Identifier.Text, Kind = "method", Type = TypeRef(method.ReturnType), IsStatic = method.Modifiers.Any(SyntaxKind.StaticKeyword), Parameters = ParametersOf(method.ParameterList, file), Attributes = AttributesOf(method.AttributeLists, file), Access = AccessOf(method.Modifiers, type), Modifiers = ModifiersOf(method.Modifiers), TypeParameters = method.TypeParameterList?.Parameters.Select(x => x.Identifier.Text).ToList() ?? [], Implements = method.ExplicitInterfaceSpecifier is { } explicitly ? TypeRef(explicitly.Name) : null, At = SpanOf(method, file), TextOf = () => Canonical(method) }, method);
                    break;
                case ConstructorDeclarationSyntax constructor:
                    yield return (new MemberNode { Name = constructor.Identifier.Text, Kind = "constructor", IsStatic = constructor.Modifiers.Any(SyntaxKind.StaticKeyword), Parameters = ParametersOf(constructor.ParameterList, file), Access = AccessOf(constructor.Modifiers, type), Modifiers = ModifiersOf(constructor.Modifiers), At = SpanOf(constructor, file), TextOf = () => Canonical(constructor) }, constructor);
                    break;
            }
        }
    }

    /// <summary>The access modifiers as written; without any, an interface member is public and any other private.</summary>
    private static string AccessOf(SyntaxTokenList modifiers, TypeDeclarationSyntax type) =>
        AccessWritten(modifiers) ?? (type is InterfaceDeclarationSyntax ? "public" : "private");

    private static string? AccessWritten(SyntaxTokenList modifiers)
    {
        var written = modifiers.Where(IsAccess).Select(x => x.Text).ToList();
        return written.Count > 0 ? string.Join(" ", written) : null;
    }

    private static bool IsAccess(SyntaxToken token) => token.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword or SyntaxKind.PrivateKeyword or SyntaxKind.FileKeyword;

    /// <summary>The modifiers besides access and <c>static</c>, which have their own facts.</summary>
    private static IReadOnlyList<string> ModifiersOf(SyntaxTokenList modifiers) =>
        modifiers.Where(x => !IsAccess(x) && !x.IsKind(SyntaxKind.StaticKeyword)).Select(x => x.Text).ToList();

    private static ValueNode? ValueOf(EqualsValueClauseSyntax? clause, string file) => clause is null ? null : ValueOf(clause.Value, file);

    /// <summary><c>new X(...)</c>; a target-typed <c>new(...)</c> names no type, so it isn't one.</summary>
    internal static IReadOnlyList<AttributeNode> AttributesOf(SyntaxList<AttributeListSyntax> lists, string file) =>
        lists.SelectMany(x => x.Attributes).Select(attribute =>
        {
            var simple = attribute.Name switch
            {
                QualifiedNameSyntax qualified => qualified.Right,
                AliasQualifiedNameSyntax alias => alias.Name,
                SimpleNameSyntax own => own,
                _ => null
            };
            var name = simple?.Identifier.Text ?? attribute.Name.ToString();
            string Value(AttributeArgumentSyntax argument) => LiteralOf(argument.Expression, file, x => ValueOf(x, file))?.Value ?? argument.Expression.ToString();

            var all = attribute.ArgumentList?.Arguments ?? default;
            return new AttributeNode
            {
                Name = name.EndsWith("Attribute", StringComparison.Ordinal) ? name[..^"Attribute".Length] : name,
                TypeArguments = simple is GenericNameSyntax generic ? generic.TypeArgumentList.Arguments.Select(TypeRef).ToList() : [],
                Arguments = all.Where(x => x.NameEquals is null && x.NameColon is null).Select(Value).ToList(),
                Named = all.Where(x => x.NameEquals is not null).ToDictionary(x => x.NameEquals!.Name.Identifier.Text, Value),
                Values = all.OrderBy(x => x.NameEquals is not null || x.NameColon is not null)
                    .Select(x => AttributeValue(x.Expression, file, x.NameEquals?.Name.Identifier.Text ?? x.NameColon?.Name.Identifier.Text))
                    .ToList(),
                At = SpanOf(attribute, file)
            };
        }).ToList();

    /// <summary>A value written in a declaration, such as an initializer: as written, with the literal it is.</summary>
    internal static ValueNode ValueOf(ExpressionSyntax expression, string file) =>
        new() { Text = Whitespace.Replace(expression.ToString(), " ").Trim(), Literal = LiteralOf(expression, file, x => ValueOf(x, file)), At = SpanOf(expression, file) };

    /// <summary>
    /// The literal an expression is (<see cref="LiteralNode"/>), or null. An interpolated string's holes are valued by
    /// <paramref name="hole"/>: a body's with the types the code says they are, a declaration's as written.
    /// </summary>
    /// <param name="formatted">
    /// A hole written with a format or an alignment (<c>{total:F2}</c>, <c>{name,10}</c>), whose text isn't its value's; the
    /// other holes' by default.
    /// </param>
    internal static LiteralNode? LiteralOf(ExpressionSyntax expression, string file, Func<ExpressionSyntax, ValueNode> hole, Func<ExpressionSyntax, ValueNode>? formatted = null)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return LiteralOf(parenthesized.Expression, file, hole, formatted);
            case MemberAccessExpressionSyntax { Expression: PredefinedTypeSyntax { Keyword.Text: "string" } or IdentifierNameSyntax { Identifier.Text: "String" }, Name.Identifier.Text: "Empty" }:
                return new LiteralNode { Kind = "string", Value = "" };
            case LiteralExpressionSyntax literal:
                return literal.Kind() switch
                {
                    SyntaxKind.StringLiteralExpression or SyntaxKind.Utf8StringLiteralExpression => new LiteralNode { Kind = "string", Value = literal.Token.ValueText },
                    SyntaxKind.CharacterLiteralExpression => new LiteralNode { Kind = "char", Value = literal.Token.ValueText },
                    SyntaxKind.NumericLiteralExpression => new LiteralNode { Kind = "number", Value = literal.Token.Text },
                    SyntaxKind.TrueLiteralExpression or SyntaxKind.FalseLiteralExpression => new LiteralNode { Kind = "boolean", Value = literal.Token.Text },
                    SyntaxKind.NullLiteralExpression => new LiteralNode { Kind = "null" },
                    _ => null
                };
            case PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax number } signed
                when number.IsKind(SyntaxKind.NumericLiteralExpression) && (signed.IsKind(SyntaxKind.UnaryMinusExpression) || signed.IsKind(SyntaxKind.UnaryPlusExpression)):
                return new LiteralNode { Kind = "number", Value = (signed.IsKind(SyntaxKind.UnaryMinusExpression) ? "-" : "") + number.Token.Text };
            case InterpolatedStringExpressionSyntax interpolated:
                return new LiteralNode
                {
                    Kind = "interpolated",
                    Parts = interpolated.Contents
                        .Select(x => x is InterpolationSyntax interpolation
                            ? (interpolation.AlignmentClause is null && interpolation.FormatClause is null ? hole : formatted ?? hole)(interpolation.Expression)
                            : TextPart((InterpolatedStringTextSyntax)x, file))
                        .ToList()
                };
            case TypeOfExpressionSyntax typeOf:
                return new LiteralNode { Kind = "type", Type = TypeRef(typeOf.Type) };
            case InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" }, ArgumentList.Arguments: [{ Expression: var named }] }:
                return new LiteralNode
                {
                    Kind = "string",
                    Value = named switch
                    {
                        MemberAccessExpressionSyntax access => access.Name.Identifier.Text,
                        QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
                        SimpleNameSyntax simple => simple.Identifier.Text,
                        _ => named.ToString()
                    }
                };
            default:
                return null;
        }
    }

    private static ValueNode TextPart(InterpolatedStringTextSyntax text, string file) => new()
    {
        Text = Whitespace.Replace(text.ToString(), " ").Trim(),
        Literal = new LiteralNode { Kind = "string", Value = text.TextToken.ValueText },
        At = SpanOf(text, file)
    };

    private static AttributeValueNode AttributeValue(ExpressionSyntax expression, string file, string? name = null)
    {
        IEnumerable<ExpressionSyntax> items = expression switch
        {
            ArrayCreationExpressionSyntax { Initializer: { } initializer } => initializer.Expressions,
            ImplicitArrayCreationExpressionSyntax array => array.Initializer.Expressions,
            CollectionExpressionSyntax collection => collection.Elements.OfType<ExpressionElementSyntax>().Select(x => x.Expression),
            _ => []
        };
        var literal = LiteralOf(expression, file, x => ValueOf(x, file));
        return new AttributeValueNode
        {
            Name = name,
            Text = Whitespace.Replace(expression.ToString(), " ").Trim(),
            Literal = literal?.Value,
            Parts = literal is { Kind: "interpolated" } ? literal.Parts : [],
            Items = items.Select(x => AttributeValue(x, file)).ToList()
        };
    }

    private static IReadOnlyList<ParameterNode> ParametersOf(ParameterListSyntax list, string file) => ParametersOf(list.Parameters, file);

    /// <summary>Parameters as written: a lambda's untyped ones have no type.</summary>
    internal static IReadOnlyList<ParameterNode> ParametersOf(IEnumerable<ParameterSyntax> parameters, string file) =>
        parameters.Select(x => new ParameterNode
        {
            Name = x.Identifier.Text,
            Type = x.Type is null ? null : TypeRef(x.Type),
            Attributes = AttributesOf(x.AttributeLists, file),
            Default = x.Default is { } value ? Whitespace.Replace(value.Value.ToString(), " ").Trim() : null,
            At = SpanOf(x, file),
            TextOf = () => Canonical(x)
        }).ToList();

    internal static TypeRefNode TypeRef(TypeSyntax syntax)
    {
        var text = Whitespace.Replace(syntax.ToString(), " ").Replace(" <", "<").Replace("< ", "<").Replace(" >", ">");
        switch (syntax)
        {
            case NullableTypeSyntax nullable:
            {
                var inner = TypeRef(nullable.ElementType);
                return new TypeRefNode { Text = text, Name = inner.Name, QualifiedName = inner.QualifiedName, Arguments = inner.Arguments, IsArray = inner.IsArray, NullableMarked = true, IsPredefinedValueType = inner.IsPredefinedValueType, Language = CSharpLanguage.LanguageName };
            }
            case ArrayTypeSyntax array:
            {
                // Only the outermost rank, the first written: a jagged T[][] is an array of T[], as the Java and TypeScript readers nest them.
                var element = TypeRef(array.RankSpecifiers.Count > 1 ? SyntaxFactory.ArrayType(array.ElementType, SyntaxFactory.List(array.RankSpecifiers.Skip(1))) : array.ElementType);
                return new TypeRefNode { Text = text, Name = element.Name, QualifiedName = element.QualifiedName, Arguments = [element], IsArray = true, Language = CSharpLanguage.LanguageName };
            }
            case PredefinedTypeSyntax predefined:
                return new TypeRefNode { Text = text, Name = predefined.Keyword.Text, QualifiedName = predefined.Keyword.Text, IsPredefinedValueType = PredefinedValueTypes.Contains(predefined.Keyword.Text), Language = CSharpLanguage.LanguageName };
            case QualifiedNameSyntax qualified:
            {
                var right = TypeRef(qualified.Right);
                // The name its parts make, each without its type arguments: List<T>.Enumerator is List.Enumerator, as a nested
                // type is named in the type that contains it. global:: names the global namespace, so global::Shop.IOrders is
                // Shop.IOrders, as a using's target is.
                var qualifiedName = $"{TypeRef(qualified.Left).QualifiedName}.{right.Name}";
                qualifiedName = qualifiedName.StartsWith("global::", StringComparison.Ordinal) ? qualifiedName["global::".Length..] : qualifiedName;
                return new TypeRefNode { Text = text, Name = right.Name, QualifiedName = qualifiedName, Arguments = right.Arguments, Language = CSharpLanguage.LanguageName };
            }
            case AliasQualifiedNameSyntax alias:
                return TypeRef(alias.Name);
            case GenericNameSyntax generic:
                return new TypeRefNode { Text = text, Name = generic.Identifier.Text, QualifiedName = generic.Identifier.Text, Arguments = generic.TypeArgumentList.Arguments.Select(TypeRef).ToList(), Language = CSharpLanguage.LanguageName };
            case IdentifierNameSyntax identifier:
                return new TypeRefNode { Text = text, Name = identifier.Identifier.Text, QualifiedName = identifier.Identifier.Text, Language = CSharpLanguage.LanguageName };
            case TupleTypeSyntax tuple:
                // A tuple is System.ValueTuple of its items, as the compiler makes it: (string Name, int Count) is
                // ValueTuple<string, int>, which a model typing the member ValueTuple compares with. It stays unnamed, as no name
                // is written for it, so a member typed by one isn't asked for where the model can't type it (unmodelled.member).
                return new TypeRefNode
                {
                    Text = text, Name = "ValueTuple", QualifiedName = "System.ValueTuple", Arguments = tuple.Elements.Select(x => TypeRef(x.Type)).ToList(),
                    Unnamed = true, Language = CSharpLanguage.LanguageName
                };
            default:
                return new TypeRefNode { Text = text, Name = text, QualifiedName = text, Language = CSharpLanguage.LanguageName };
        }
    }

    /// <summary>
    /// A file's members declare nothing: no type, delegate or top-level statement, only namespaces holding none. Its using
    /// directives and assembly attributes aren't members.
    /// </summary>
    private static bool DeclaresNothing(SyntaxList<MemberDeclarationSyntax> members) =>
        members.All(x => x is BaseNamespaceDeclarationSyntax ns && DeclaresNothing(ns.Members));

    private static string Kind(BaseTypeDeclarationSyntax declaration) => declaration switch
    {
        RecordDeclarationSyntax record => record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "struct" : "record",
        ClassDeclarationSyntax => "class",
        StructDeclarationSyntax => "struct",
        InterfaceDeclarationSyntax => "interface",
        EnumDeclarationSyntax => "enum",
        _ => "class"
    };

    private static string Namespace(SyntaxNode node)
    {
        var names = node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Select(x => x.Name.ToString()).Reverse();
        return string.Join(".", names);
    }

    /// <summary>A node's span starts at its first attribute (code-reader.md, Locations).</summary>
    /// <summary>
    /// A node's canonical text, exactly as Common.Drift reads it (code-reader.md, Canonical text): an interpolated string's
    /// parts keep their text as written, so <c>$"orders/{id}"</c> reads as it is.
    /// </summary>
    internal static string Canonical(SyntaxNode node)
    {
        SyntaxToken previous = default;
        var tokens = new List<(string, bool)>();
        foreach (var token in node.DescendantTokens().Where(x => !x.IsKind(SyntaxKind.EndOfFileToken) && x.Span.Length > 0))
        {
            var joined = previous.Kind() is SyntaxKind.InterpolatedStringStartToken or SyntaxKind.InterpolatedVerbatimStringStartToken
                             or SyntaxKind.InterpolatedSingleLineRawStringStartToken or SyntaxKind.InterpolatedMultiLineRawStringStartToken
                             or SyntaxKind.InterpolatedStringTextToken ||
                         token.Kind() is SyntaxKind.InterpolatedStringTextToken or SyntaxKind.InterpolatedStringEndToken or SyntaxKind.InterpolatedRawStringEndToken;
            tokens.Add((token.Text, joined));
            previous = token;
        }

        return CanonicalText.Of(tokens);
    }

    /// <summary>C#'s keywords for the base library's types, as a member access through one names them: <c>string.Join</c>.</summary>
    private static readonly Dictionary<string, string> KeywordTypes = new(StringComparer.Ordinal)
    {
        ["string"] = "System.String", ["object"] = "System.Object", ["bool"] = "System.Boolean", ["byte"] = "System.Byte", ["sbyte"] = "System.SByte",
        ["char"] = "System.Char", ["decimal"] = "System.Decimal", ["double"] = "System.Double", ["float"] = "System.Single", ["int"] = "System.Int32",
        ["uint"] = "System.UInt32", ["long"] = "System.Int64", ["ulong"] = "System.UInt64", ["short"] = "System.Int16", ["ushort"] = "System.UInt16"
    };

    /// <summary>
    /// The names a file's code refers to (<see cref="FileNode.References"/>): each outermost name written where only a type can
    /// be, its type arguments' names each a reference of their own, each outermost chain of names a member access writes,
    /// up to a call or anything that isn't a name (<c>DateTime.Now.AddDays</c> in <c>DateTime.Now.AddDays(1).Year</c>), and
    /// a method called by its bare name (<c>WriteLine("x")</c> under <c>using static System.Console</c>). Its
    /// usings are imports and its namespace declarations declarations, so neither refers to anything; nor does what
    /// <c>nameof</c> names, or <c>var</c>. A Razor component's are only those written in its file, not the code its compiler adds.
    /// </summary>
    /// <summary>Its comments, documentation comments included (<see cref="FileNode.Comments"/>); a Razor file's are its own code's.</summary>
    private static IReadOnlyList<CommentNode> Comments(SyntaxNode root, string file, RazorFile? razor) =>
        root.DescendantTrivia(descendIntoTrivia: true)
            .Where(IsComment)
            .Select(x => TriviaSpan(x, file, razor) is { } at ? new CommentNode(CodeComments.TextOf(x.ToFullString()), at) : null)
            .OfType<CommentNode>()
            .ToList();

    private static bool IsComment(SyntaxTrivia trivia) => trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
        or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia;

    /// <summary>Where trivia is written; in a Razor file, null unless its own code holds it.</summary>
    private static Span? TriviaSpan(SyntaxTrivia trivia, string file, RazorFile? razor)
    {
        var lines = razor is null ? trivia.GetLocation().GetLineSpan() : trivia.GetLocation().GetMappedLineSpan();
        if (razor is not null && (!lines.HasMappedPath || lines.Path != file))
        {
            return null;
        }

        // A documentation comment's trivia ends after its last line break.
        var end = trivia.ToFullString().EndsWith('\n') && lines.EndLinePosition.Character == 0 && lines.EndLinePosition.Line > lines.StartLinePosition.Line
            ? (Line: lines.EndLinePosition.Line, Column: 0)
            : (Line: lines.EndLinePosition.Line + 1, Column: lines.EndLinePosition.Character + 1);
        return new Span(file, lines.StartLinePosition.Line + 1, lines.StartLinePosition.Character + 1, end.Line, end.Column);
    }

    /// <summary>Its <c>catch</c> clauses (<see cref="FileNode.Catches"/>): empty when the block has no statement and no comment.</summary>
    private static IReadOnlyList<CatchNode> Catches(SyntaxNode root, string file, RazorFile? razor) =>
        root.DescendantNodes().OfType<CatchClauseSyntax>()
            .Where(x => razor is null || razor.IsWritten(x))
            .Select(x => new CatchNode(SpanOf(x, file), x.Declaration?.Type.ToString(),
                x.Block.Statements.Count == 0 && !x.Block.DescendantTrivia(descendIntoTrivia: true).Any(IsComment)))
            .ToList();

    /// <summary>
    /// What turns a check off in it (<see cref="FileNode.Suppressions"/>): each <c>#pragma warning disable</c>, each
    /// <c>[SuppressMessage]</c> or <c>[UnconditionalSuppressMessage]</c> with its <c>Justification</c> as its reason, and the
    /// comments a tool reads as one (<c>ReSharper disable</c>, <c>NOSONAR</c>).
    /// </summary>
    private static IReadOnlyList<SuppressionNode> Suppressions(SyntaxNode root, string file, RazorFile? razor)
    {
        var own = new List<SuppressionNode>();
        foreach (var pragma in root.DescendantTrivia(descendIntoTrivia: true).Select(x => x.GetStructure()).OfType<PragmaWarningDirectiveTriviaSyntax>())
        {
            if (pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword) && (razor is null || razor.IsWritten(pragma)))
            {
                var codes = string.Join(", ", pragma.ErrorCodes.Select(x => x.ToString().Trim()));
                own.Add(new SuppressionNode(SpanOf(pragma, file), $"#pragma warning disable{(codes.Length == 0 ? "" : " " + codes)}", null));
            }
        }

        foreach (var attribute in root.DescendantNodes().OfType<AttributeSyntax>())
        {
            var written = Whitespace.Replace(attribute.Name.ToString(), "");
            var name = written[(Math.Max(written.LastIndexOf('.'), written.LastIndexOf(':')) + 1)..];
            if (name is not ("SuppressMessage" or "SuppressMessageAttribute" or "UnconditionalSuppressMessage" or "UnconditionalSuppressMessageAttribute")
                || razor is not null && !razor.IsWritten(attribute))
            {
                continue;
            }

            var arguments = attribute.ArgumentList?.Arguments ?? [];
            var justification = arguments.FirstOrDefault(x => x.NameEquals?.Name.Identifier.Text == "Justification")?.Expression is LiteralExpressionSyntax literal
                ? literal.Token.ValueText.Trim()
                : null;
            var positional = string.Join(", ", arguments.Where(x => x.NameEquals is null && x.NameColon is null).Select(x => x.ToString()));
            own.Add(new SuppressionNode(SpanOf(attribute, file), $"[{name.Replace("Attribute", "")}({positional})]",
                justification is null or "" or "<Pending>" ? null : justification));
        }

        return CodeComments.Suppressions(Comments(root, file, razor), own);
    }

    private static IReadOnlyList<NameRefNode> References(SyntaxNode root, string file, RazorFile? razor)
    {
        var references = new List<NameRefNode>();
        foreach (var node in root.DescendantNodes(x => x is not UsingDirectiveSyntax and not ExternAliasDirectiveSyntax))
        {
            if (razor is not null && !razor.IsWritten(node) || node.Ancestors().Any(x => x is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" } }))
            {
                continue;
            }

            switch (node)
            {
                case NameSyntax name when name.Parent is not (QualifiedNameSyntax or AliasQualifiedNameSyntax or BaseNamespaceDeclarationSyntax)
                                          && name is not IdentifierNameSyntax { IsVar: true } && SyntaxFacts.IsInTypeOnlyContext(name) && NameText(name) is { } type:
                    references.Add(new NameRefNode(type, true, SpanOf(name, file)) { IsAttribute = name.Parent is AttributeSyntax attribute && attribute.Name == name });
                    break;
                case MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access
                    when access.Parent is not MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } outer || outer.Expression != access:
                    if (NameText(access) is { } chain)
                    {
                        references.Add(new NameRefNode(chain, false, SpanOf(access, file)));
                    }

                    break;
                case InvocationExpressionSyntax { Expression: IdentifierNameSyntax or GenericNameSyntax } invocation when NameText(invocation.Expression) is { } called and not "nameof":
                    // A method called by its bare name: the type's own, or a static import's (WriteLine through using static System.Console).
                    references.Add(new NameRefNode(called, false, SpanOf(invocation.Expression, file)));
                    break;
            }
        }

        return references;

        // A name, or a chain of names a member access writes, as written without generic arguments or global::; null for anything else.
        static string? NameText(ExpressionSyntax expression) => expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.Text,
            GenericNameSyntax generic => generic.Identifier.Text,
            QualifiedNameSyntax qualified => NameText(qualified.Left) is { } left && NameText(qualified.Right) is { } right ? $"{left}.{right}" : null,
            AliasQualifiedNameSyntax alias => NameText(alias.Name),
            MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access => NameText(access.Expression) is { } left ? $"{left}.{access.Name.Identifier.Text}" : null,
            PredefinedTypeSyntax predefined => KeywordTypes.GetValueOrDefault(predefined.Keyword.Text),
            _ => null
        };
    }

    internal static Span SpanOf(SyntaxNode node, string file)
    {
        if (RazorFile.Of(node.SyntaxTree) is { } razor)
        {
            return razor.SpanOf(node);
        }

        var lines = node.GetLocation().GetLineSpan();
        return new Span(file, lines.StartLinePosition.Line + 1, lines.StartLinePosition.Character + 1, lines.EndLinePosition.Line + 1, lines.EndLinePosition.Character + 1);
    }

    /// <summary>
    /// A project file, with its nullable context and root namespace, both null when it doesn't say or won't parse, and whether
    /// it may add imports the graph doesn't hold: true when it won't parse.
    /// </summary>
    /// <param name="BuildImports">The namespaces its build imports into every file of it (<see cref="FileNode.BuildImports"/>).</param>
    private sealed record Project(string Path, bool? Nullable, string? RootNamespace, bool AddsImports, IReadOnlyList<string> BuildImports);

    /// <summary>
    /// How many extension methods a part of a static class declares when they are all its non-private members (private
    /// helpers aside); null when it declares anything else a caller sees, or isn't a static class's part.
    /// </summary>
    private static int? ExtensionMethods(BaseTypeDeclarationSyntax declaration)
    {
        if (declaration is not ClassDeclarationSyntax type || !type.Modifiers.Any(SyntaxKind.StaticKeyword))
        {
            return null;
        }

        var count = 0;
        foreach (var member in type.Members.Where(x => x is not BaseTypeDeclarationSyntax && !IsPrivate(x.Modifiers)))
        {
            if (member is not MethodDeclarationSyntax method || method.ParameterList.Parameters.FirstOrDefault()?.Modifiers.Any(SyntaxKind.ThisKeyword) != true)
            {
                return null;
            }

            count++;
        }

        return count;

        static bool IsPrivate(SyntaxTokenList modifiers) =>
            !modifiers.Any(x => x.IsKind(SyntaxKind.PublicKeyword) || x.IsKind(SyntaxKind.InternalKeyword) || x.IsKind(SyntaxKind.ProtectedKeyword));
    }

    private static int? Combine(int? a, int? b) => a is null || b is null ? null : a + b;

    /// <summary>
    /// The project files governing the C# files, as MSBuild finds them (the first <c>.csproj</c> in a file's folder or the
    /// nearest above it, up to the output folder), that the files given don't hold: a Drift Scope that leaves project files out
    /// (they are mirrored in the Codebase Structure designer) doesn't change what a file's names mean, and its project's
    /// global usings, root namespace, nullable context and references decide that. A project read this way is never checked
    /// or reported: only the files given are.
    /// </summary>
    private static IEnumerable<string> ProjectsOnDisk(string root, IReadOnlyList<string> files)
    {
        var given = new HashSet<string>(files.Where(x => x.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)), StringComparer.OrdinalIgnoreCase);
        var nearest = new Dictionary<string, string?>(StringComparer.Ordinal);
        var found = new List<string>();
        foreach (var folder in files.Where(IsSource).Select(x => Path.GetDirectoryName(x)?.Replace('\\', '/') ?? "").Distinct(StringComparer.Ordinal))
        {
            if (ProjectIn(root, folder, nearest) is { } project && given.Add(project))
            {
                found.Add(project);
            }
        }

        return found;

        static bool IsSource(string path) =>
            path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".razor", StringComparison.OrdinalIgnoreCase) || RazorFile.IsCshtml(path);
    }

    /// <summary>The project file in the folder or the nearest above it, relative to the output folder; each folder looked in once.</summary>
    private static string? ProjectIn(string root, string folder, Dictionary<string, string?> nearest)
    {
        if (nearest.TryGetValue(folder, out var known))
        {
            return known;
        }

        var full = Path.Combine(root, folder);
        var project = Directory.Exists(full) && Directory.EnumerateFiles(full, "*.csproj").Order(StringComparer.Ordinal).FirstOrDefault() is { } file
            ? (folder.Length == 0 ? "" : folder + "/") + Path.GetFileName(file)
            : folder.Length == 0 ? null : ProjectIn(root, Path.GetDirectoryName(folder)?.Replace('\\', '/') ?? "", nearest);
        nearest[folder] = project;
        return project;
    }

    /// <summary>The nearest project file in the file's folder or above governs it.</summary>
    private static Project? Governing(string file, IReadOnlyDictionary<string, Project> projects)
    {
        var folder = Path.GetDirectoryName(file)?.Replace('\\', '/') ?? "";
        while (true)
        {
            if (projects.TryGetValue(folder, out var project))
            {
                return project;
            }

            if (folder.Length == 0)
            {
                return null;
            }

            folder = Path.GetDirectoryName(folder)?.Replace('\\', '/') ?? "";
        }
    }

    /// <summary>
    /// Whether the project turns nullable reference types on, its root namespace when it sets one, whether it adds global
    /// imports of its own (a <c>&lt;Using&gt;</c> item in it, or in the Directory.Build.props or Directory.Build.targets
    /// MSBuild brings in, the nearest of each in its folder or above; the SDK's implicit usings are only its libraries'
    /// namespaces, so they make none of the code's types nameable), and the projects it references, relative to the output
    /// folder. Also what its build imports into every file (<see cref="BuildImportsOf"/>). The packages it declares are its
    /// package file's (<see cref="NuGetPackages"/>).
    /// </summary>
    private static (bool Nullable, string? RootNamespace, bool AddsImports, IReadOnlyList<string> References, IReadOnlyList<string> BuildImports)
        ProjectSettings(string root, string project)
    {
        var projectFile = Path.Combine(root, project);
        var document = XDocument.Load(projectFile, LoadOptions.SetLineInfo);
        var elements = document.Descendants().ToList();
        var nullable = elements.FirstOrDefault(x => x.Name.LocalName == "Nullable")?.Value.Trim();
        var rootNamespace = elements.FirstOrDefault(x => x.Name.LocalName == "RootNamespace")?.Value.Trim();
        var buildFiles = DirectoryBuildFiles(Path.GetDirectoryName(Path.GetFullPath(projectFile))).ToList();
        var addsImports = AddsImports(elements) || buildFiles.Any(AddsImports);
        var folder = Path.GetDirectoryName(Path.GetFullPath(projectFile))!;
        string ProjectPath(string include) =>
            Path.GetRelativePath(Path.GetFullPath(root), Path.GetFullPath(Path.Combine(folder, include.Replace('\\', Path.DirectorySeparatorChar)))).Replace('\\', '/');
        var references = elements.Where(x => x.Name.LocalName == "ProjectReference")
            .Select(x => x.Attribute("Include")?.Value.Trim())
            .Where(x => !string.IsNullOrEmpty(x))
            .Select(x => ProjectPath(x!))
            .ToList();
        return (string.Equals(nullable, "enable", StringComparison.OrdinalIgnoreCase), string.IsNullOrEmpty(rootNamespace) ? null : rootNamespace, addsImports, references,
            BuildImportsOf(document, buildFiles));
    }

    /// <summary>The namespaces every project's implicit usings import, when it turns them on (Microsoft.NET.Sdk's).</summary>
    private static readonly string[] ImplicitUsings = ["System", "System.Collections.Generic", "System.IO", "System.Linq", "System.Net.Http", "System.Threading", "System.Threading.Tasks"];

    /// <summary>What each SDK's implicit usings add to <see cref="ImplicitUsings"/>, as .NET documents them.</summary>
    private static readonly Dictionary<string, string[]> SdkImplicitUsings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Microsoft.NET.Sdk.Web"] =
        [
            "System.Net.Http.Json", "Microsoft.AspNetCore.Builder", "Microsoft.AspNetCore.Hosting", "Microsoft.AspNetCore.Http", "Microsoft.AspNetCore.Routing",
            "Microsoft.Extensions.Configuration", "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Hosting", "Microsoft.Extensions.Logging"
        ],
        ["Microsoft.NET.Sdk.Worker"] = ["Microsoft.Extensions.Configuration", "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Hosting", "Microsoft.Extensions.Logging"],
        ["Microsoft.NET.Sdk.BlazorWebAssembly"] =
        [
            "System.Net.Http.Json", "Microsoft.AspNetCore.Components.Forms", "Microsoft.AspNetCore.Components.Routing", "Microsoft.AspNetCore.Components.Web",
            "Microsoft.AspNetCore.Components.Web.Virtualization", "Microsoft.AspNetCore.Components.WebAssembly.Http", "Microsoft.Extensions.Configuration",
            "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Logging", "Microsoft.JSInterop"
        ]
    };

    /// <summary>
    /// What a project's build imports into every file of it: its SDK's implicit usings when <c>ImplicitUsings</c> turns them on,
    /// and the namespaces and types its <c>&lt;Using&gt;</c> items include and don't remove, in the Directory.Build files first,
    /// as MSBuild reads them, then the project. An aliased item is no namespace the code names through, so it is left out.
    /// </summary>
    private static IReadOnlyList<string> BuildImportsOf(XDocument project, IReadOnlyList<string> buildFiles)
    {
        var documents = new List<XDocument>();
        foreach (var file in buildFiles)
        {
            try
            {
                documents.Add(XDocument.Load(file));
            }
            catch (Exception e) when (e is System.Xml.XmlException or IOException or UnauthorizedAccessException)
            {
                // A Directory.Build file that won't parse adds nothing the reader can name.
            }
        }

        documents.Add(project);
        var elements = documents.SelectMany(x => x.Descendants()).ToList();
        var imports = new List<string>();
        if (elements.LastOrDefault(x => x.Name.LocalName == "ImplicitUsings")?.Value.Trim() is { } implicitUsings
            && (implicitUsings.Equals("enable", StringComparison.OrdinalIgnoreCase) || implicitUsings.Equals("true", StringComparison.OrdinalIgnoreCase)))
        {
            imports.AddRange(ImplicitUsings);
            var sdk = project.Root?.Attribute("Sdk")?.Value.Split(';', '/')[0].Trim() ?? "";
            imports.AddRange(SdkImplicitUsings.GetValueOrDefault(sdk) ?? []);
        }

        foreach (var item in elements.Where(x => x.Name.LocalName == "Using" && x.Attribute("Alias") is null))
        {
            if (item.Attribute("Include")?.Value.Trim() is { Length: > 0 } include)
            {
                imports.Add(include);
            }
            else if (item.Attribute("Remove")?.Value.Trim() is { Length: > 0 } remove)
            {
                imports.RemoveAll(x => x == remove);
            }
        }

        return imports.Distinct(StringComparer.Ordinal).ToList();
    }

    private static bool AddsImports(IEnumerable<XElement> elements) => elements.Any(x => x.Name.LocalName == "Using" && x.Attribute("Include") is not null);

    /// <summary>A Directory.Build file that won't parse may add imports, as far as the reader can tell.</summary>
    private static bool AddsImports(string file)
    {
        try
        {
            return AddsImports(XDocument.Load(file).Descendants());
        }
        catch (Exception e) when (e is System.Xml.XmlException or IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>The nearest Directory.Build.props and Directory.Build.targets in the folder or above it, as MSBuild finds them.</summary>
    private static IEnumerable<string> DirectoryBuildFiles(string? folder)
    {
        foreach (var name in new[] { "Directory.Build.props", "Directory.Build.targets" })
        {
            for (var current = folder; current is not null; current = Path.GetDirectoryName(current))
            {
                var file = Path.Combine(current, name);
                if (File.Exists(file))
                {
                    yield return file;
                    break;
                }
            }
        }
    }
}
