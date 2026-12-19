using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine.OptIn;

/// <summary>
/// <c>unmodelled.file</c>: an in-scope file in which no claim located anything (rules.md, Opt-in rules). A file whose every
/// type a scope row excludes by name is out of scope with them. A file a reader knows holds nothing to state (a barrel,
/// <see cref="CodeGraph.NothingToState"/>), or only types the model states through their owners
/// (<see cref="CodeGraph.StatedByOwner"/>), isn't reported.
/// </summary>
internal sealed class UnmodelledFile : IOptInRule
{
    public string Id => "unmodelled.file";

    public IEnumerable<UnmodelledCode> Find(RuleContext context)
    {
        var excluded = context.Engine.FilesOfExcludedTypes();
        return context.Code.Files
            .Where(x => context.Scope.Checks(x.Path) && !excluded.Contains(x.Path) && !context.IsLocated(x.Path) && !context.Code.NothingToState.ContainsKey(x.Path)
                        && !OnlyStatedByOwners(context.Code, x.Path))
            .Select(x => new UnmodelledCode(null, new Span(x.Path, 1), x.Path,
                $"Nothing in the model describes the code in `{x.Path}`. Model what it holds, or add an exception with a reason to its rule.")
            {
                // Its path says where it is; its name, what it is, so a moved file is still known.
                Key = Path.GetFileName(x.Path)
            });
    }

    private static bool OnlyStatedByOwners(CodeGraph code, string path) =>
        code.Types.Where(x => x.Files.Contains(path)).ToList() is { Count: > 0 } types && types.All(x => code.StatedByOwner.ContainsKey(x));
}

/// <summary>
/// <c>unmodelled.type</c>: an in-scope type that no claim located. The Must Be Modelled rule's folder and Filter say where it looks, so
/// the model alone sets it up (user decision, 2026-11-16). A module that wants more, such as only a base class's subclasses,
/// gives a convention a <c>find</c>: within its <c>files</c> only the types it finds are reported, as that element type.
/// A type nested in another is part of it, and what a file declares outside its types isn't a type.
/// </summary>
internal sealed class UnmodelledType : IOptInRule
{
    public string Id => "unmodelled.type";

    public IEnumerable<UnmodelledCode> Find(RuleContext context)
    {
        var types = context.Code.Types.Where(x => context.Scope.Checks(x.At.File) && x.Kind != "module").ToList();
        var patterns = context.Engine.TypeConventions()
            .Where(x => x.Convention["find"] is not null)
            .Select(x => new Pattern(x.Designer, x.ElementType, Globs(x.Convention["files"]),
                FindPath.Run(x.Convention["find"]!.GetValue<string>(), types, context.Code).Select(h => h.Type)
                    .Where(t => (x.Convention["typeKinds"] as JsonArray)?.Any(k => k!.GetValue<string>() == t.Kind) ?? true)
                    .ToHashSet()))
            .ToList();
        // Every part of a partial type encloses what is nested in it: a ClientB handler declares a nested enum in its
        // second part, which isn't where the type is said to be (2026-11-24).
        var byFile = context.Code.Types.SelectMany(x => x.Declarations.Select(at => (Type: x, At: at))).ToLookup(x => x.At.File, StringComparer.Ordinal);
        var designers = DesignersOf(context.Engine.LocatedTypes(), context.Code);
        foreach (var type in types)
        {
            // A type whose declaration is a part of another's is that one's code too: a React component's props interface. A
            // module spans its whole file, so it encloses nothing: an interface beside a file's functions is a type of its own.
            if (context.IsLocated(type) || context.Code.StatedByOwner.ContainsKey(type) || byFile[type.At.File].Any(x => x.Type != type && x.Type.Kind != "module" && (Encloses(x.At, type.At) || x.At == type.At)))
            {
                continue;
            }

            // An alias that declares no members only names other types (Record<string, Draft>, a union of contracts, a
            // generic utility, a template literal): no element describes it, and the model writes it as the types it names.
            if (type.Kind == "typeAlias" && type.Members.Count == 0)
            {
                continue;
            }

            var applying = patterns.Where(x => x.Files.Count == 0 || x.Files.Any(g => g.IsMatch(type.At.File))).ToList();
            if (applying.Count == 0)
            {
                // Nor is a type its own code alone can use (C#'s internal, Java's package-private, a TypeScript declaration its
                // module doesn't export, Python's _private): designers describe what other code reaches. A module's own find
                // says otherwise for the types it finds.
                if (type.Access != "public")
                {
                    continue;
                }

                // The nearby designer is named only when one of its element types can describe this kind of code. Where none
                // can (an interface with methods beside User Interface components, whose Contracts state only properties, or a
                // function alias), no construct states it, so it isn't asked for; a Razor view beside a Services designer's
                // controllers is a component, which the User Interface designer describes, so it is, with no designer named.
                var designer = DesignerNear(designers, type.At.File);
                var kinds = new[] { type.Kind }.Concat((context.Engine.ProfileOf(type)["kindOf"]?[type.Kind] as JsonArray)?.Select(x => x!.GetValue<string>()) ?? []).ToList();
                if (designer is not null && !context.Engine.TypeConventions().Any(x => x.Designer == designer && Describes(x.Convention, kinds)))
                {
                    if (!context.Engine.TypeConventions().Any(x => Describes(x.Convention, kinds)))
                    {
                        continue;
                    }

                    designer = null;
                }

                // A generic type is asked for only where the element type that would describe it can declare type parameters, as a
                // generic method is only where its member type allows them (genericMembers): a class of operations beside
                // Services is a Service, which can't. Its designer's element types decide, not another designer's that could be
                // generic (a Domain Class), as the kind already named the designer.
                if (type.TypeParameters.Count > 0 && !MayBeGeneric(context.Engine, designer, kinds, type))
                {
                    continue;
                }

                yield return new UnmodelledCode(designer, type.At, type.Name,
                    $"`{type.Name}` isn't in the model. Model it{(designer is null ? "" : $" in the {designer} designer")}, or add an exception with a reason to its rule.",
                    Type: type.Name);
            }
            else if (applying.FirstOrDefault(x => x.Found.Contains(type)) is { } pattern)
            {
                yield return new UnmodelledCode(pattern.Designer, type.At, type.Name,
                    $"`{type.Name}` isn't in the model: no {pattern.ElementType} in the {pattern.Designer} designer describes it. Model it, or add an exception with a reason to its rule.",
                    Type: type.Name);
            }
        }
    }

    private sealed record Pattern(string Designer, string ElementType, IReadOnlyList<GlobPattern> Files, HashSet<TypeNode> Found);

    /// <summary>An element type the convention is for can be code of one of the kinds (its <c>typeKinds</c>).</summary>
    private static bool Describes(JsonNode convention, IReadOnlyList<string> kinds) =>
        (convention["typeKinds"] as JsonArray)?.Any(k => kinds.Contains(k!.GetValue<string>())) == true;

    /// <summary>
    /// Whether an element type that would describe the generic type can declare its type parameters (its convention's
    /// <c>typeParameters</c>, as the designer's Allow Generic Types says). Of the designer's element types that take the type's
    /// kind (every designer's when none is named), the ones that would describe it are those stating the most of its public
    /// members, as their <c>states</c> and <c>statics</c> say: a class of operations is a Service, which declares none, and a
    /// class of properties with a helper method a DTO, which may. True when no element type takes the kind, so nothing is
    /// dropped that the rule asked for before.
    /// </summary>
    private static bool MayBeGeneric(DriftEngine engine, string? designer, IReadOnlyList<string> kinds, TypeNode type)
    {
        var describing = engine.TypeConventions()
            .Where(x => designer is null || x.Designer == designer)
            .Select(x => (x.Designer, x.ElementType))
            .Distinct()
            .Select(x => engine.Convention(x.Designer, x.ElementType))
            .OfType<JsonObject>()
            .Where(x => Describes(x, kinds))
            .Select(x => (Convention: x, Stated: Stated(x, type)))
            .ToList();
        if (describing.Count == 0)
        {
            return true;
        }

        var most = describing.Max(x => x.Stated);
        return describing.Where(x => x.Stated == most).Any(x => x.Convention["typeParameters"]?.GetValue<bool>() != false);
    }

    /// <summary>How many of the type's public members the element type can state: of a kind it states, and static only where it can be.</summary>
    private static int Stated(JsonNode convention, TypeNode type)
    {
        var states = (convention["states"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToHashSet(StringComparer.Ordinal) ?? [];
        var statics = (convention["statics"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
        return type.Members.Count(x => x.Access == "public" && states.Contains(x.Kind) && (!x.IsStatic || statics is null || statics.Contains(x.Kind)));
    }

    private static bool Encloses(Span outer, Span inner) =>
        outer.File == inner.File && (outer.Line < inner.Line || outer.Line == inner.Line && (outer.Column ?? 0) < (inner.Column ?? 0)) && inner.Line <= (outer.EndLine ?? outer.Line);

    /// <summary>
    /// Where a type's designer is looked for: by the folder of each located type, and by the project file of the build unit it
    /// belongs to (<see cref="FileNode.Project"/>), each the designer that describes most of them.
    /// </summary>
    private sealed record Designers(IReadOnlyDictionary<string, string> ByFolder, IReadOnlyDictionary<string, string> ByProject, IReadOnlyDictionary<string, string?> ProjectOf);

    private static Designers DesignersOf(IEnumerable<(Claim Claim, TypeNode Type)> located, CodeGraph code)
    {
        var projectOf = code.Files.ToDictionary(x => x.Path, x => x.Project, StringComparer.Ordinal);
        var list = located.ToList();
        return new Designers(Majority(list, x => Folder(x.Type.At.File)), Majority(list, x => projectOf.GetValueOrDefault(x.Type.At.File)), projectOf);

        static Dictionary<string, string> Majority(List<(Claim Claim, TypeNode Type)> types, Func<(Claim Claim, TypeNode Type), string?> key) =>
            types.Where(x => key(x) is not null)
                .GroupBy(x => key(x)!, StringComparer.Ordinal)
                .ToDictionary(x => x.Key, x => x.GroupBy(c => c.Claim.Designer).OrderByDescending(c => c.Count()).ThenBy(c => c.Key, StringComparer.Ordinal).First().Key, StringComparer.Ordinal);
    }

    /// <summary>
    /// The designer whose elements describe the types nearest the file, by the folders' located types: its folder's, else
    /// the closest folder's above it, else the one its build unit's located types share. A type of an entities folder is
    /// reported with the Domain designer's findings; so is one of a domain project's Events folder, beside its aggregates.
    /// </summary>
    private static string? DesignerNear(Designers designers, string file)
    {
        for (var folder = Folder(file); folder is not null; folder = folder.Length == 0 ? null : Folder(folder))
        {
            if (designers.ByFolder.TryGetValue(folder, out var designer))
            {
                return designer;
            }
        }

        return designers.ProjectOf.GetValueOrDefault(file) is { } project ? designers.ByProject.GetValueOrDefault(project) : null;
    }

    private static string? Folder(string path) => path.LastIndexOf('/') is var i and >= 0 ? path[..i] : path.Length == 0 ? null : "";

    internal static IReadOnlyList<GlobPattern> Globs(JsonNode? files) => files switch
    {
        JsonArray list => list.Select(x => new GlobPattern(x!.GetValue<string>())).ToList(),
        JsonValue value => [new GlobPattern(value.GetValue<string>())],
        _ => []
    };
}

/// <summary>
/// <c>unmodelled.member</c>: inside a type an element's <c>type.exists</c> claim located, a public member of a kind its
/// element type can state (its convention's <c>states</c>) that no claim located; and whatever a designer's <c>members</c>
/// conventions find inside located types. Overrides, the members every type has, and a record's primary constructor (its
/// declaration) are never reported; nor, where the language profile names <c>accessors</c>, a located field's accessors; nor
/// a member typed, or taking a parameter typed, by a type no name stands for, a tuple or a function type written in place
/// (<see cref="TypeRefNode.Unnamed"/>), which no designer can give it; nor
/// a member a framework reader knows no designer can state (<see cref="CodeGraph.Unmodellable"/>), or the element's type can't
/// (<see cref="CodeGraph.Unstatable"/>, a Proxy's method that sends no request), nor one a link states
/// (<see cref="CodeGraph.StatedByLink"/>, a Blazor component's injected service). Where the element type's convention says
/// its members are named uniquely (<c>uniqueNames</c>), only one of a type's overloads is asked for, and none when one is
/// located; where it says the element type declares no type parameters (<c>typeParameters</c>), no member typed by its
/// class's own is; and where it says which element types its members can be typed by (<c>memberTypes</c>), no member whose
/// type, a type argument of it or a parameter's is code the model describes with an element of another type (a View Model's
/// <c>IReadOnlyList&lt;BrandViewModel&gt; Brands</c>, as a Property can't be typed by a View Model).
/// </summary>
internal sealed class UnmodelledMember : IOptInRule
{
    private static readonly HashSet<string> EveryTypeHas = ["Equals", "GetHashCode", "ToString", "equals", "hashCode", "toString"];

    public string Id => "unmodelled.member";

    public IEnumerable<UnmodelledCode> Find(RuleContext context)
    {
        var engine = context.Engine;
        var reported = new HashSet<object>();
        // The element types another application's packages give each name, by designer: a member typed by one of them is typed
        // by that element, as by one of this application's. Only the elements that are types, in a package or its folders: an
        // operation or field of the name (a store's List) is no type a member can have.
        var referenced = new Dictionary<string, ILookup<string, string>>(StringComparer.Ordinal);
        ILookup<string, string> ReferencedKinds(string designer) => referenced.TryGetValue(designer, out var kinds)
            ? kinds
            : referenced[designer] = context.Model.ReferencedElements(designer)
                .Where(x => x.ParentElement is null || x.ParentElement.SpecializationType == "Folder")
                .ToLookup(x => x.Name, x => x.SpecializationType, StringComparer.Ordinal);
        foreach (var (claim, type) in engine.LocatedTypes())
        {
            var element = claim.Source;
            var states = engine.States(claim.Designer, element);
            if (states.Count == 0)
            {
                continue;
            }

            // A static member of a kind the element type can't state as static, such as a null object's static Instance on a
            // Domain Class, whose Attributes are never static, is no Attribute the designer could add.
            var statics = engine.Statics(claim.Designer, element);
            var accessors = (engine.ProfileOf(type)["accessors"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToList() ?? [];
            var fields = type.Members.Where(x => x.Kind is "field" or "property" && context.IsLocated(x)).Select(x => x.Name).ToList();
            var located = fields.SelectMany(field => accessors.Select(x => Naming.Fill(x, new Dictionary<string, string> { ["Name"] = field }))).ToHashSet(StringComparer.Ordinal);

            // An override of a modelled base type's member is that type's; one of a framework's base (a hosted service's
            // StopAsync, a gRPC service's methods) is the type's own operation.
            var modelledBase = type.BaseTypes.Any(b => context.Code.TypesNamed(b.Name).Any(x => context.ElementOf(x) is not null));
            // Where the designer names members uniquely, of a type's overloads only one can be stated: none when one is
            // located, else the first.
            var uniqueNames = engine.UniqueNames(claim.Designer, element);
            var named = new HashSet<string>(type.Members.Where(x => x.Kind == "method" && context.IsLocated(x)).Select(x => x.Name), StringComparer.Ordinal);
            // A member typed by the class's own type parameter (ValidatableObject<T>'s T Value) can't be stated on an element
            // type that declares none, as a View Model can't.
            var ownParameters = engine.DeclaresTypeParameters(claim.Designer, element) == false ? type.TypeParameters : [];
            // A member typed by code the model describes as an element its members can't take (a View Model's list of child
            // View Models) can't be stated on it.
            // A member giving itself type parameters (GetMetadata<T>) can be stated only where the designer's member type allows
            // generic types: a Services Operation does, a User Interface Proxy Operation doesn't.
            var genericMembers = engine.GenericMembers(claim.Designer, element);
            // Overloads whose signatures state the same to the model (one takes a CancellationToken or a callback more) are
            // one operation: located once, the others aren't asked for.
            var locatedMethods = type.Members.Where(x => x.Kind == "method" && context.IsLocated(x)).ToList();
            foreach (var member in type.Members)
            {
                var memberTypes = engine.MemberTypes(claim.Designer, element, member.Kind);
                var parameterTypes = engine.MemberTypes(claim.Designer, element, "parameter");
                var unstatable = engine.UnstatableTypes(claim.Designer, element, member.Kind);
                // A member with no name (a TypeScript literal union's "" member) can't be stated: no element has an empty name.
                if (member.Name.Length == 0 ||
                    !states.Contains(member.Kind) || member.Access != "public" || member.IsStatic && statics is not null && !statics.Contains(member.Kind) || context.Code.StatedByLink.ContainsKey(member) || modelledBase && member.Modifiers.Contains("override") || EveryTypeHas.Contains(member.Name) ||
                    ownParameters.Count > 0 && member.Parameters.Select(x => x.Type).Prepend(member.Type).Any(x => Mentions(x, ownParameters)) ||
                    member.TypeParameters.Count > 0 && genericMembers is not null && !genericMembers.Contains(member.Kind) ||
                    member.Parameters.Select(x => x.Type).Prepend(member.Type).Any(Unnamed) ||
                    memberTypes is not null && TypedByOther(context, member.Type, type, memberTypes, ReferencedKinds(claim.Designer)) ||
                    parameterTypes is not null && member.Parameters.Any(x => TypedByOther(context, x.Type, type, parameterTypes, ReferencedKinds(claim.Designer))) ||
                    unstatable is not null && member.Type is { } typed && Unstatable(typed, unstatable) ||
                    member.Type is { } held && engine.KeyedItem(member, held) is { } item && context.Code.TypeFor(item, type) is { } itemType && context.ElementOf(itemType) is not null ||
                    member.Kind == "method" && !context.IsLocated(member) && locatedMethods.Any(x => x.Name == member.Name && engine.StatedSignature(x, type) == engine.StatedSignature(member, type)) ||
                    member is { Kind: "constructor", IsPrimary: true } && type.Kind == "record" || member.Kind == "method" && located.Contains(member.Name) ||
                    context.IsLocated(member) || context.Code.Unmodellable.ContainsKey(member) ||
                    uniqueNames && member.Kind == "method" && !named.Add(member.Name) ||
                    context.Code.Unstatable.Any(x => x(element.SpecializationType, type, member) is not null) || !reported.Add(member))
                {
                    continue;
                }

                var what = member.Kind == "enumMember" ? "enum member" : member.Kind;
                yield return new UnmodelledCode(claim.Designer, member.At, $"{type.Name}.{member.Name}",
                    $"`{type.Name}.{member.Name}` is a public {what} of `{type.Name}`, which the {claim.Designer} {element.SpecializationType} `{element.Name}` describes, but the model doesn't state it. Add it to `{element.Name}`, or add an exception with a reason to its rule.",
                    element.Id, type.Name);
            }
        }

        // A designer's members conventions widen the rule beyond an element type's own public members.
        var types = context.Code.Types.Where(x => context.Scope.Checks(x.At.File) && context.IsLocated(x)).ToList();
        foreach (var (designer, convention) in engine.CodeConventions("members"))
        {
            var files = UnmodelledType.Globs(convention["files"]);
            var kind = convention["kind"]?.GetValue<string>() ?? "member";
            foreach (var hit in FindPaths(convention["find"]).SelectMany(x => FindPath.Run(x, types, context.Code)))
            {
                // What the path ends at: a member, or a place inside one, such as a bound parameter.
                if (hit.Member is null || (files.Count > 0 && !files.Any(x => x.IsMatch(hit.At.File))) || !reported.Add(hit.Node) ||
                    (hit.Node is MemberNode member ? context.IsLocated(member) : context.IsLocated(hit.At)))
                {
                    continue;
                }

                var name = hit.Name(convention["name"]?.GetValue<string>());
                var owner = context.ElementOf(hit.Type);
                yield return new UnmodelledCode(owner?.Designer ?? designer, hit.At, name,
                    $"`{name}` is a {kind} of `{hit.Type.Name}` the model doesn't state. Model it, or add an exception with a reason to its rule.",
                    owner?.Element.Id, hit.Type.Name)
                {
                    Key = hit.Key
                };
            }
        }
    }

    /// <summary>The type is one of the names, or is written of one: <c>T</c> and <c>IReadOnlyList&lt;T&gt;</c> mention <c>T</c>.</summary>
    private static bool Mentions(TypeRefNode? type, IReadOnlyList<string> names) =>
        type is not null && (names.Contains(type.Name) || type.Arguments.Concat(type.Union).Any(x => Mentions(x, names)));

    /// <summary>
    /// The type is one the element type's convention says its members of the kind can't take (<c>unstatableTypes</c>): a function
    /// type (<c>(function)</c>), an object type written in place (<c>(object)</c>), a union of several types (<c>(union)</c>, as
    /// <c>Date | string</c>; literals beside one type are that type, <c>GitChangeSectionKind | "history"</c>), or one of a name
    /// (<c>Promise</c>), nullability aside; and a list or other generic of one (<c>Array&lt;{ id: string }&gt;</c>), which is no
    /// more statable than what it holds.
    /// </summary>
    private static bool Unstatable(TypeRefNode type, IReadOnlySet<string> unstatable)
    {
        if (type.Union.Count > 0)
        {
            var parts = type.Union.Where(x => x.Name is not ("null" or "undefined")).ToList();
            // Literals beside a type are that type, so the type alone decides: { x: number; y: number } | true is an object.
            var typed = parts.Where(x => x.Literal is null).ToList();
            return (typed.Count > 0 ? typed : parts).All(x => Unstatable(x, unstatable))
                   || unstatable.Contains("(union)") && parts.Where(x => x.Literal is null).Select(x => x.Name).Distinct(StringComparer.Ordinal).Count() > 1;
        }

        return type.IsFunction && unstatable.Contains("(function)") || type.IsAnonymous && unstatable.Contains("(object)") || unstatable.Contains(type.Name)
               || type.Arguments.Any(x => Unstatable(x, unstatable));
    }

    /// <summary>
    /// The type is, or is written of, a type no name stands for (<see cref="TypeRefNode.Unnamed"/>): a tuple, a function type,
    /// an intersection. No designer can give a member one, so such a member isn't asked for.
    /// </summary>
    private static bool Unnamed(TypeRefNode? type) => type is not null && (type.Unnamed || type.Arguments.Concat(type.Union).Any(Unnamed));

    /// <summary>
    /// The type, or one it is written of, is code the model describes with an element whose type isn't one of
    /// <paramref name="allowed"/>: <c>IReadOnlyList&lt;BrandViewModel&gt;</c> where <c>BrandViewModel</c> is a View Model.
    /// A library type, or code no element describes, is never one. Code no element of this application describes is described
    /// by another application's element of its name, from a package the model points into (<c>referenced</c>): a Domain Data
    /// Contract's <c>List&lt;SettingsGroupPersistable&gt;</c>, where the backend's Domain has <c>SettingsGroupPersistable</c> as a Class.
    /// </summary>
    private static bool TypedByOther(RuleContext context, TypeRefNode? type, TypeNode from, IReadOnlySet<string> allowed, ILookup<string, string> referenced)
    {
        if (type is null)
        {
            return false;
        }

        var declared = context.Code.TypeFor(type, from);
        if (declared is not null && context.ElementOf(declared) is { Element: var element })
        {
            if (!allowed.Contains(element.SpecializationType))
            {
                return true;
            }
        }
        else if (referenced[declared?.Name ?? type.Name].ToList() is { Count: > 0 } kinds && kinds.All(x => !allowed.Contains(x)))
        {
            return true;
        }

        return type.Arguments.Concat(type.Union).Any(x => TypedByOther(context, x, from, allowed, referenced));
    }

    internal static IEnumerable<string> FindPaths(JsonNode? find) => find switch
    {
        JsonArray list => list.Select(x => x!.GetValue<string>()),
        JsonValue value => [value.GetValue<string>()],
        _ => []
    };
}

/// <summary>
/// <c>unmodelled.interaction</c>: a call, or a markup element, that a designer's <c>interactions</c> conventions find in
/// checked code and that no <c>intent.*</c> claim located: a raise, send or call the model's links could state and don't.
/// Every checked type is looked in, not only located ones, since an interaction in a method the model doesn't have is as
/// unmodelled as one in a method it has.
/// </summary>
internal sealed class UnmodelledInteraction : IOptInRule
{
    public string Id => "unmodelled.interaction";

    public IEnumerable<UnmodelledCode> Find(RuleContext context)
    {
        var types = context.Code.Types.Where(x => context.Scope.Checks(x.At.File)).ToList();
        // What the model's links located: the places their claims read.
        // A link read at several places (every call of an operation a component makes) locates each.
        var linked = context.Claims.Where(x => x.Kind.StartsWith("intent.", StringComparison.Ordinal) && x.Reading?.At is { File.Length: > 0 })
            .SelectMany(x => x.Reading!.Through.Prepend(x.Reading!.At!))
            .Where(x => x.File.Length > 0)
            .ToLookup(x => x.File, StringComparer.Ordinal);
        var reported = new HashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (var (designer, convention) in context.Engine.CodeConventions("interactions"))
        {
            var files = UnmodelledType.Globs(convention["files"]);
            var kind = convention["kind"]?.GetValue<string>() ?? "interaction";
            foreach (var hit in UnmodelledMember.FindPaths(convention["find"]).SelectMany(x => FindPath.Run(x, types, context.Code)))
            {
                if ((files.Count > 0 && !files.Any(x => x.IsMatch(hit.At.File))) || linked[hit.At.File].Any(x => DriftEngine.Inside(hit.At, x)) || !reported.Add(hit.Node))
                {
                    continue;
                }

                var name = hit.Name(convention["name"]?.GetValue<string>());
                var owner = context.ElementOf(hit.Type);
                yield return new UnmodelledCode(owner?.Designer ?? designer, hit.At, name,
                    $"`{name}` is a {kind} the {designer} designer's links can state, but no link in the model states it. Model it, or add an exception with a reason to its rule.",
                    owner?.Element.Id, hit.Type.Name)
                {
                    Key = hit.Key
                };
            }
        }
    }
}

/// <summary>
/// <c>unmodelled.exposed</c>: an in-scope type an endpoint exposes that no element describes. A designer's <c>exposed</c>
/// conventions find where a type is exposed (a parameter, or a member, whose type it is); the rule follows that type to its
/// declaration, through type arguments and union members, then the types of its public properties in turn, and reports each
/// checked type on the way that no claim located. Library types, which aren't declared in scope, are passed through.
/// </summary>
internal sealed class UnmodelledExposed : IOptInRule
{
    public string Id => "unmodelled.exposed";

    public IEnumerable<UnmodelledCode> Find(RuleContext context)
    {
        var types = context.Code.Types.Where(x => context.Scope.Checks(x.At.File)).ToList();
        var reported = new HashSet<TypeNode>();
        foreach (var (designer, convention) in context.Engine.CodeConventions("exposed"))
        {
            var files = UnmodelledType.Globs(convention["files"]);
            var kind = convention["kind"]?.GetValue<string>() ?? "exposed type";
            foreach (var hit in UnmodelledMember.FindPaths(convention["find"]).SelectMany(x => FindPath.Run(x, types, context.Code)))
            {
                if (files.Count > 0 && !files.Any(x => x.IsMatch(hit.At.File)))
                {
                    continue;
                }

                var by = hit.Node is ParameterNode parameter && hit.Member is { } member ? $"{hit.Type.Name}.{member.Name}({parameter.Name})" : hit.Name(null);
                foreach (var type in Exposed(context.Code, hit))
                {
                    if (!context.Scope.Checks(type.At.File) || context.IsLocated(type) || !reported.Add(type))
                    {
                        continue;
                    }

                    yield return new UnmodelledCode(designer, type.At, type.Name,
                        $"`{type.Name}` is exposed as the {kind} of `{by}`, but no element of the {designer} designer describes it. Model it, or add an exception with a reason to its rule.",
                        Type: type.Name);
                }
            }
        }
    }

    /// <summary>The in-scope types a place exposes: its type, what that type is written of, and its public properties' types, transitively.</summary>
    private static IEnumerable<TypeNode> Exposed(CodeGraph code, FindHit hit)
    {
        var root = hit.Node switch { ParameterNode parameter => parameter.Type, MemberNode member => member.Type, _ => null };
        var seen = new HashSet<TypeNode>();
        var queue = new Queue<(TypeRefNode Type, TypeNode From)>();
        if (root is not null)
        {
            queue.Enqueue((root, hit.Type));
        }

        while (queue.TryDequeue(out var current))
        {
            foreach (var inner in current.Type.Arguments.Concat(current.Type.Union))
            {
                queue.Enqueue((inner, current.From));
            }

            if (Resolve(code, current.Type, current.From) is not { } type || !seen.Add(type))
            {
                continue;
            }

            yield return type;
            foreach (var property in code.MembersOf(type).Where(x => x.Kind is "property" or "field" && x.Access == "public" && x.Type is not null))
            {
                queue.Enqueue((property.Type!, type));
            }
        }
    }

    /// <summary>
    /// The in-scope type a reference names, as its file's imports and namespaces resolve it, else the only in-scope type of
    /// its name. A generic type parameter is none.
    /// </summary>
    private static TypeNode? Resolve(CodeGraph code, TypeRefNode type, TypeNode from) =>
        from.TypeParameters.Contains(type.Name) ? null
            : code.TypeFor(type, from) ?? (code.Types.Where(x => x.Name == type.Name).Take(2).ToList() is [var only] ? only : null);
}

/// <summary>
/// <c>unmodelled.value</c>: an explicit value the code states for a <c>whenSet</c> kind that the model leaves unset. For
/// each element a <c>whenSet</c> vocabulary entry selects (its <c>for</c>, ignoring <c>where</c> and <c>when</c>) with no
/// claim of that kind, the kind's rule reads the code as it would for a claim; a value read from the code is reported where
/// the code states it. Silence is never a value, so a framework's convention is never reported.
/// </summary>
internal sealed class UnmodelledValue : IOptInRule
{
    public string Id => "unmodelled.value";

    public IEnumerable<UnmodelledCode> Find(RuleContext context) => context.Engine.UnmodelledValues();
}
