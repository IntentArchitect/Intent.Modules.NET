using System.Diagnostics;
using System.Text.Json.Nodes;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.OptIn;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Scope;
using Intent.Modules.Common.DriftEngine.Vocabulary;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>What the claims located: code the model describes (rules.md, Opt-in rules).</summary>
internal sealed record LocatedCode(HashSet<TypeNode> Types, HashSet<MemberNode> Members, HashSet<string> Files, ILookup<string, Span> Readings);

/// <summary>
/// Policy (block 5): the opt-in "must be modelled" rules, turned on by Must Be Modelled rule elements on the Codebase Structure
/// designer, with their exceptions (guardrails plan, decisions 1 to 5). One place does it for every rule, so a module's rule
/// finds code and nothing else.
/// </summary>
public sealed partial class DriftEngine
{
    private RuleModel _rules = null!;

    /// <summary>Every rule element of the Codebase Structure designer, in model order.</summary>
    internal IReadOnlyList<RuleElement> RuleElements => _rules.Rules;

    private IReadOnlySet<string>? _ruleTypesCache;

    /// <summary>The element types that are rules: the engine's own Must Be Modelled, each module opt-in rule's own type, and each policy rule's.</summary>
    private IReadOnlySet<string> _ruleTypes => _ruleTypesCache ??= _extensions.SelectMany(x => x.OptInRules)
        .Select(x => x.RuleType)
        .Concat(_extensions.SelectMany(x => x.PolicyRules).Select(x => x.RuleType))
        .OfType<string>()
        .Append(RuleModel.MustBeModelled)
        .ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// The engine's own opt-in rules' choices in a Must Be Modelled rule's What, each a kind of code any designer and language
    /// has. A stack's rule joins one with <see cref="IOptInRule.What"/> (an EF Core index, a Minimal API endpoint and a Razor
    /// component's region are Members). A rule with no choice and no rule type is never turned on.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, string> WhatChoices = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["optin/unmodelled.file"] = "Files",
        ["optin/unmodelled.type"] = "Types",
        ["optin/unmodelled.member"] = "Members",
        ["optin/unmodelled.interaction"] = "Interactions",
        ["optin/unmodelled.exposed"] = "Exposed types",
        ["optin/unmodelled.value"] = "Values"
    };
    private LocatedCode? _locatedCode;

    internal LocatedCode LocatedNodes => _locatedCode ??= LocateCode();

    /// <summary>
    /// Code is located when some claim's reading came from it or from code inside it, as Common.Drift's ownership is: an
    /// element's type or member, and any type or member a reading's place falls in, with its file.
    /// </summary>
    private LocatedCode LocateCode()
    {
        var types = new HashSet<TypeNode>(_types.Values);
        var members = new HashSet<MemberNode>(_members.Values);
        foreach (var node in _located.Values)
        {
            switch (node)
            {
                case TypeNode type:
                    types.Add(type);
                    break;
                case MemberNode member:
                    members.Add(member);
                    break;
                // A claim that locates several members at once: an enum's literals.
                case IEnumerable<MemberNode> several:
                    members.UnionWith(several);
                    break;
            }
        }

        // The code a reading was read through is what the claim is about as much as its own place: the parent routes a page's
        // route joins, the HasOne a HasForeignKey configures.
        var spans = _claims.Select(x => x.Reading).OfType<Reading>().SelectMany(x => x.Through.Prepend(x.At))
            .OfType<Span>().Where(x => x.File.Length > 0).ToList();
        var typesByFile = _graph.Types.SelectMany(t => t.Files.Distinct().Select(f => (File: f, Type: t))).ToLookup(x => x.File, x => x.Type);
        foreach (var span in spans)
        {
            foreach (var type in typesByFile[span.File])
            {
                if (Inside(type.At, span))
                {
                    types.Add(type);
                }

                members.UnionWith(type.Members.Where(x => Inside(x.At, span)));
            }
        }

        types.UnionWith(_graph.Types.Where(x => x.Members.Any(members.Contains)));

        // An element that may be a class or an interface (a Service, Domain Service or Repository) located as its interface
        // is that interface and the classes implementing it (IPricingService's TieredPricingService), as one located as its
        // class is the class and its interfaces, below.
        var contracts = LocatedTypes()
            .Where(x => x.Type.Kind == "interface" && (Convention(x.Claim.Designer, x.Claim.Source)?["typeKinds"] as JsonArray)?.Any(k => k!.GetValue<string>() == "class") == true)
            .Select(x => x.Type)
            .ToHashSet();
        if (contracts.Count > 0)
        {
            types.UnionWith(_graph.Types.Where(x => x.Kind != "interface" && _graph.Bases(x).Any(contracts.Contains)).ToList());
        }

        // A located class's interfaces are its code: a Service's, Domain Service's or Repository's interface beside its class
        // is no element of its own.
        types.UnionWith(types.Where(x => x.Kind != "interface").SelectMany(_graph.Bases).Where(x => x.Kind == "interface").ToList());
        var files = new HashSet<string>(spans.Select(x => x.File), StringComparer.Ordinal);
        files.UnionWith(types.SelectMany(x => x.Files));
        files.UnionWith(members.Select(x => x.At.File));
        return new LocatedCode(types, members, files, spans.ToLookup(x => x.File, StringComparer.Ordinal));
    }

    /// <summary>
    /// The reading lies within the code: on its lines, and within its columns where both give them, so the reading of one of
    /// several record components written on a line doesn't locate the others.
    /// </summary>
    internal static bool Inside(Span outer, Span inner) =>
        outer.File == inner.File && inner.Line >= outer.Line && inner.Line <= (outer.EndLine ?? outer.Line) &&
        (outer.Column is null || inner.Column is null || outer.Contains(inner));

    /// <summary>The first claim that located each type, by the claims' order, as of when <see cref="_types"/> had this many.</summary>
    private (int Count, Dictionary<TypeNode, Claim> Claims)? _claimsOf;

    internal (string Designer, IElement Element)? ElementOf(TypeNode type)
    {
        // A claim locates its type once, so the index is built again only when claims have located more since.
        if (_claimsOf is not { } index || index.Count != _types.Count)
        {
            var claims = new Dictionary<TypeNode, Claim>();
            foreach (var (claim, located) in _types)
            {
                claims.TryAdd(located, claim);
            }

            _claimsOf = index = (_types.Count, claims);
        }

        return index.Claims.TryGetValue(type, out var found) ? (found.Designer, found.Source) : null;
    }

    /// <summary>The types elements' <c>type.exists</c> claims located, each with its claim.</summary>
    internal IEnumerable<(Claim Claim, TypeNode Type)> LocatedTypes() =>
        _types.Where(x => x.Key.Kind == "type.exists").Select(x => (x.Key, x.Value));

    /// <summary>
    /// The kinds of member an element's type can state (its conventions' <c>states</c>): the last pack's that says, so a house
    /// pack's convention for the element type that says nothing of them keeps the stock pack's.
    /// </summary>
    internal IReadOnlySet<string> States(string designer, IElement element) =>
        (Convention(designer, element)?["states"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToHashSet(StringComparer.Ordinal) ?? [];

    /// <summary>
    /// The files whose every type a scope row excludes by name (R26): what they declare is out of scope with their types, so
    /// <c>unmodelled.file</c> doesn't ask for them. A file that also declares a type still read, or loose code of its own (a
    /// module type), isn't one.
    /// </summary>
    internal IReadOnlySet<string> FilesOfExcludedTypes()
    {
        var read = _graph.Types.SelectMany(x => x.Files).ToHashSet(StringComparer.Ordinal);
        return _excludedTypes.SelectMany(x => x.Type.Files).Where(x => !read.Contains(x)).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// The kinds of member the element type can state as static (its conventions' <c>statics</c>), as its designer's member
    /// types allow: a Domain Class's Operations, never its Attributes. Null when no convention says, so any it states can be.
    /// </summary>
    internal IReadOnlySet<string>? Statics(string designer, IElement element) =>
        (Convention(designer, element)?["statics"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Whether the element type can declare type parameters (its conventions' <c>typeParameters</c>), as its designer's Allow
    /// Generic Types says: a DTO can, a View Model can't, so a member typed by its class's own type parameter can't be stated
    /// on one. Null when no convention says, so it may.
    /// </summary>
    internal bool? DeclaresTypeParameters(string designer, IElement element) => Convention(designer, element)?["typeParameters"]?.GetValue<bool>();

    /// <summary>
    /// The element types the element type's members can be typed by (its conventions' <c>memberTypes</c>), as its designer's
    /// Target Types for them say: a User Interface Property, Operation, Event Emitter or Parameter takes a DTO, Contract,
    /// Type-Definition or Enum, never a View Model or Store. Null when no convention says, so any type can be.
    /// </summary>
    internal IReadOnlySet<string>? MemberTypes(string designer, IElement element) => MemberTypes(designer, element, "*");

    /// <summary>
    /// The element types a kind of member, or a parameter (<c>parameter</c>), can be typed by: <c>memberTypes</c> is a list for
    /// every kind, or keyed by kind, with <c>*</c> for the rest (a Domain Data Contract's attributes take no Class, its
    /// operations' parameters do). Null when no convention says, so any type can be.
    /// </summary>
    internal IReadOnlySet<string>? MemberTypes(string designer, IElement element, string kind) =>
        KeyedList(Convention(designer, element)?["memberTypes"], kind);

    /// <summary>
    /// The kinds of member the element type can give type parameters of their own (its conventions' <c>genericMembers</c>), as
    /// its designer's member types' Allow Generic Types says: a User Interface Proxy's operations can't, a Services Operation
    /// can. Null when no convention says, so any can.
    /// </summary>
    internal IReadOnlySet<string>? GenericMembers(string designer, IElement element) =>
        (Convention(designer, element)?["genericMembers"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// The types a kind of member can't be typed by on the element type (its conventions' <c>unstatableTypes</c>, keyed by kind):
    /// <c>(function)</c> for a function type, <c>(object)</c> for an object type written in place, else a type's name
    /// (<c>Promise</c>). A User Interface Property is a value its component holds, never a callback, an inline shape or a pending
    /// result. Null when none.
    /// </summary>
    internal IReadOnlySet<string>? UnstatableTypes(string designer, IElement element, string kind) =>
        KeyedList(Convention(designer, element)?["unstatableTypes"], kind);

    private static IReadOnlySet<string>? KeyedList(JsonNode? node, string kind) => node switch
    {
        JsonArray list => list.Select(x => x!.GetValue<string>()).ToHashSet(StringComparer.Ordinal),
        JsonObject keyed => (keyed[kind] ?? keyed["*"]) is JsonArray list ? list.Select(x => x!.GetValue<string>()).ToHashSet(StringComparer.Ordinal) : null,
        _ => null
    };

    /// <summary>
    /// What a method's signature states to a designer: its parameters' types in order, less those the framework supplies (a
    /// <c>CancellationToken</c>) and those typed by a function (a <c>Func&lt;T&gt;</c>, a callback), which no Parameter takes. Two
    /// overloads of one stated signature are one operation to the model.
    /// </summary>
    internal string StatedSignature(MemberNode member, TypeNode from) =>
        string.Join(", ", Stated(member).Where(x => !IsFunction(x.Type, member, from)).Select(x => x.Type?.Text ?? "?"));

    /// <summary>
    /// Whether the type is, or is written of, a function, which an overload taking more than another states nothing more for:
    /// one written as a function (<c>(x: string) =&gt; void</c>), one its language's profile names (<c>functionTypes</c>: C#'s
    /// <c>Func</c> and <c>Action</c>, Java's <c>Consumer</c>), or one the code declares as a function (a C# delegate, a
    /// TypeScript alias of a function type, a Java <c>@FunctionalInterface</c>); <c>Task&lt;Action&gt;</c> is written of one.
    /// </summary>
    internal bool IsFunction(TypeRefNode? type, MemberNode member, TypeNode from)
    {
        if (type is null)
        {
            return false;
        }

        var functions = (ProfileOf(member)["functionTypes"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToHashSet(StringComparer.Ordinal) ?? [];
        return Function(type, 0);

        bool Function(TypeRefNode t, int depth) =>
            t.IsFunction || functions.Contains(t.Name)
            || _graph.TypeFor(t, from) is { } declared
               && (declared.Kind == "delegate" || declared.Aliases is { IsFunction: true }
                   || declared.Kind == "interface" && declared.Attributes.Any(x => x.Name.EndsWith("FunctionalInterface", StringComparison.Ordinal)))
            || depth < 4 && t.Arguments.Concat(t.Union).Any(x => Function(x, depth + 1));
    }

    /// <summary>The item a keyed collection holds (<c>Module</c> of an <c>IDictionary&lt;string, Module&gt;</c>), as the member's profile names them; null for any other type.</summary>
    internal TypeRefNode? KeyedItem(MemberNode member, TypeRefNode type) => TypeComparer.KeyedItemOf(type, ProfileOf(member));

    /// <summary>Whether the designer names each of the element type's members uniquely, so only one of a type's overloads can be stated.</summary>
    internal bool UniqueNames(string designer, IElement element) => Convention(designer, element)?["uniqueNames"]?.GetValue<bool>() == true;

    /// <summary>Every pack's type conventions: what <c>unmodelled.type</c> looks for.</summary>
    internal IEnumerable<(string Designer, string ElementType, JsonNode Convention)> TypeConventions() => _packs.SelectMany(x => x.TypeConventions());

    /// <summary>Every pack's conventions of one list: <c>members</c>, <c>interactions</c> or <c>exposed</c>.</summary>
    internal IEnumerable<(string Designer, JsonNode Convention)> CodeConventions(string list) => _packs.SelectMany(x => x.CodeConventions(list));

    /// <summary>
    /// <c>unmodelled.value</c>'s reading (rules.md, Opt-in rules): for each element a <c>whenSet</c> kind's vocabulary entry
    /// selects, ignoring its <c>where</c> and <c>when</c>, that has no claim of the kind, a probe claim with no expected value
    /// is read by the kind's rule as a claim would be. A value the code states is reported; silence, a default and anything
    /// that can't be verified aren't. Probes are never claims of the run, and locate nothing.
    /// </summary>
    internal IReadOnlyList<UnmodelledCode> UnmodelledValues()
    {
        var found = new List<UnmodelledCode>();
        var failures = _extensionFailures.Count;
        var probed = new HashSet<(string, string, string)>();
        foreach (var designer in _input.Designers.Keys)
        {
            var elements = Elements(designer);
            foreach (var pack in _packs)
            {
                foreach (var entry in pack.Vocabulary(designer))
                {
                    if (entry["kind"]?.GetValue<string>() is not { } kind || !_kinds.TryGetValue(kind, out var definition) || definition.Stated != "whenSet" || entry["each"] is not null
                        || !Statable(designer, entry))
                    {
                        continue;
                    }

                    var specialization = entry["for"]?["element"]?.GetValue<string>();
                    var association = entry["for"]?["associationEnd"]?.GetValue<string>();
                    var whole = entry["for"]?["association"]?.GetValue<string>();
                    // `where` tests that the value is set, which a probe is for; `applies` says where the kind applies at all.
                    var applies = entry["for"]?["applies"]?.GetValue<string>();
                    var selected = whole is not null ? Associations(elements, whole)
                        : association is not null ? NavigableEnds(elements, association)
                        : specialization is not null ? elements.Where(x => x.SpecializationType == specialization) : [];
                    foreach (var element in selected.Where(x => applies is null || Expression.Evaluate(applies, x) is true))
                    {
                        if (ClaimOn(designer, element, kind) is not null || !probed.Add((designer, element.Id, kind)) || Probe(designer, pack, entry, element, definition) is not { } probe)
                        {
                            continue;
                        }

                        Report(probe, element, definition);
                    }
                }
            }
        }

        // What claim sources would claim if the model set it, such as a relationship's foreign key with no Foreign Key
        // attributes, probed the same way; a source states it with its value left unset.
        foreach (var (extension, spec) in _unsetSpecs)
        {
            var definition = _kinds[spec.Kind];
            if (ClaimOn(spec.Designer, spec.Element, spec.Kind) is not null || !probed.Add((spec.Designer, spec.Element.Id + spec.Discriminator, spec.Kind))
                || spec.DependsOn is { } needs && !_index.ContainsKey(needs) || spec.WaitsOn.Any(x => !_index.ContainsKey(x)))
            {
                continue;
            }

            Report(ClaimFrom(extension, spec, definition, ""), spec.Element, definition);
        }

        // A reader that fails on a probe has failed on nothing the model states.
        _extensionFailures.RemoveRange(failures, _extensionFailures.Count - failures);
        return found;

        void Report(Claim probe, IElement element, KindDefinition definition)
        {
            Evaluate(probe);
            // A flag the code turns off says what the model does by leaving it unset.
            if (probe.Reading is not { From: "code", Value: { Length: > 0 } value, At: { File.Length: > 0 } at } || definition.ValueType == "bool" && value == "false")
            {
                return;
            }

            var type = probe.Needs?.Kind == "member.exists" && Owner(element) is { } parent ? parent.Name : element.Name;
            // An association end is named by the class whose navigation it is: Order.Buyer.
            var name = element is IAssociationEnd && Owner(element) is { } holder ? $"{holder.Name}.{NameOf(element)}"
                : type == element.Name ? element.Name : $"{type}.{element.Name}";
            found.Add(new UnmodelledCode(probe.Area, at, name,
                $"`{name}` {definition.Label}: the code states `{value}`, which the model leaves unset; it would state it in {probe.SourceText}. Model it, or add an exception with a reason to its rule.",
                element.Id, type));
        }
    }

    /// <summary>The stereotypes an expression reads: <c>stereotype('Validations')['Not Empty']</c>, <c>hasStereotype('Table')</c>, <c>enclosing('Schema')</c>.</summary>
    private static readonly System.Text.RegularExpressions.Regex StereotypeRead =
        new(@"\b(?:stereotype|hasStereotype|enclosing)\(\s*'([^']+)'", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// Whether the model could state what a vocabulary entry claims: the designer defines every stereotype its value and
    /// <c>where</c> read (<see cref="DriftInput.StereotypesDefined"/>). A Validations Not Empty can't be stated in a Services
    /// designer no installed module gives Validations, so <c>unmodelled.value</c> doesn't ask for it. Always, when the host
    /// doesn't say what the designer defines.
    /// </summary>
    private bool Statable(string designer, JsonNode entry)
    {
        if (_input.StereotypesDefined?.GetValueOrDefault(designer) is not { } names)
        {
            return true;
        }

        return new[] { entry["value"], entry["for"]?["where"] }.OfType<JsonValue>()
            .SelectMany(x => StereotypeRead.Matches(x.GetValue<string>()).Select(m => m.Groups[1].Value))
            .All(names.Contains);
    }

    /// <summary>A claim as the vocabulary entry would state it, with no value: null when what it waits on isn't claimed, as it then reads nothing.</summary>
    private Claim? Probe(string designer, Pack pack, JsonNode entry, IElement element, KindDefinition definition)
    {
        var needs = Needs(designer, element, entry["dependsOn"]?.GetValue<string>());
        if (needs is not null && !_index.ContainsKey(needs))
        {
            return null;
        }

        // What it waits on says where the kind applies: a parameter's source waits on its operation being an endpoint, which a
        // business class's operation isn't claimed to be, so there is nothing there to probe.
        if ((entry["waitsOn"] as JsonArray)?.Select(x => Needs(designer, element, x!.GetValue<string>())).Any(x => x is not null && !_index.ContainsKey(x)) == true)
        {
            return null;
        }

        IReadOnlyDictionary<string, string>? bindings;
        try
        {
            bindings = (entry["bindings"] as JsonObject)?.ToDictionary(x => x.Key, x => Expression.Text(Expression.Evaluate(x.Value!.GetValue<string>(), element)) ?? "");
        }
        catch (FormatException)
        {
            bindings = null;
        }

        return new Claim
        {
            Kind = definition.Kind,
            Designer = designer,
            Element = element.Id,
            Path = PathOf(element),
            Expected = "",
            Stated = definition.Stated,
            Bindings = bindings,
            Origin = pack.Id,
            Source = element,
            Definition = definition,
            Needs = needs,
            WaitsOn = (entry["waitsOn"] as JsonArray)?.Select(x => Needs(designer, element, x!.GetValue<string>())).OfType<ClaimRef>().ToList() ?? [],
            SourceText = entry["source"]?.GetValue<string>() ?? definition.Kind,
            Area = pack.Data["vocabulary"]?[designer]?["area"]?.GetValue<string>() ?? designer
        };
    }

    /// <summary>
    /// The opt-in rules the Must Be Modelled rule elements turn on: a kind of code is checked in a file when the deepest such
    /// rule that chooses it in its What covers the file, and the exceptions of every Must Be Modelled rule
    /// covering the file apply. Code a rule already reports as differing from the model (a <c>ModelCode</c> finding at its
    /// file and line, such as the raise <c>messaging/unmodelled.raise</c> reports) isn't reported again, so one place is one
    /// finding.
    /// </summary>
    private List<Finding> OptIn(IReadOnlyList<Finding> reported)
    {
        var places = reported.Where(x => x.Category == "ModelCode" && x.Subject is { File: not null, Line: not null })
            .Select(x => (x.Subject.File!, x.Subject.Line!.Value))
            .ToHashSet();
        // A rule that takes another's id over keeps the choice that turned it on, unless it names its own.
        var rules = StockOptInRules.Own.Select(x => (Extension: "intent.core", Rule: x))
            .Concat(_extensions.SelectMany(x => x.OptInRules.Select(r => (Extension: x.Id, Rule: r))))
            .GroupBy(x => $"optin/{x.Rule.Id}")
            .ToDictionary(x => x.Key, x => (x.Last().Extension, x.Last().Rule, What: x.Select(r => r.Rule.What).LastOrDefault(w => w is not null)));
        var findings = RuleFindings();
        var lists = SuppressionLists(findings);
        var context = new RuleContext(this, _graph, _codeScope, _claims);
        // Each entry of an exception that excepted something: one that excepts nothing is stale on its own.
        var matched = new HashSet<(RuleException, string)>();
        // The rule elements that turned on a rule that ran: only those can say an exception of theirs matches nothing.
        var ran = new HashSet<string>(StringComparer.Ordinal);
        // The rules that threw, whose known violations this run says nothing of.
        var failed = new HashSet<string>(StringComparer.Ordinal);
        var candidates = new List<Candidate>();
        foreach (var (id, (extension, rule, what)) in rules.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            _input.CancellationToken.ThrowIfCancellationRequested();
            // A stock rule is turned on by its choice in a Must Be Modelled rule's What, as is a module's that names one; a module's
            // own by an element of its type.
            var choice = WhatChoices.GetValueOrDefault(id) ?? what;
            (string Type, Func<RuleElement, bool> Chooses)? turnedOn = choice is not null
                ? (RuleModel.MustBeModelled, x => x.What.Contains(choice, StringComparer.Ordinal))
                : rule.RuleType is { } own ? (own, _ => true) : null;
            if (turnedOn is not { } on)
            {
                continue;
            }

            var (type, chooses) = on;

            var choosing = _rules.Rules.Where(x => x.Type == type && chooses(x)).ToList();
            if (choosing.Count == 0)
            {
                continue;
            }

            ran.UnionWith(choosing.Select(x => x.Id));
            List<UnmodelledCode> found;
            Step($"running opt-in rule `{id}`");
            var started = Stopwatch.GetTimestamp();
            try
            {
                found = rule.Find(context).ToList();
                _timings.Add(new Timing(id, Stopwatch.GetElapsedTime(started).TotalMilliseconds, found.Count));
            }
            catch (ArgumentException e)
            {
                // A convention's find path the engine can't read is the pack's error, not the rule's.
                findings.Add(Config("config/ruleInvalid", $"`{id}` can't run: {e.Message}"));
                failed.Add(id);
                continue;
            }
            catch (Exception e)
            {
                Failed(extension, rule, e);
                failed.Add(id);
                continue;
            }

            foreach (var code in found.OrderBy(x => x.At.File, StringComparer.Ordinal).ThenBy(x => x.At.Line))
            {
                // Placement and Filter narrow the rule within scope; they never widen it, and Context code is read, not checked.
                if (!_codeScope.Checks(code.At.File) || _rules.Deciding(type, code.At.File, chooses) is not { } deciding)
                {
                    continue;
                }

                // Every exception that matches excepted the code, so none of them is stale, whichever covering rule holds it.
                var excepting = _rules.Covering(type, code.At.File).SelectMany(x => x.Exceptions)
                    .Select(x => (Exception: x, Entry: x.MatchOf(code.At.File, code.Name, code.Type)))
                    .Where(x => x.Entry is not null)
                    .ToList();
                if (excepting.Count > 0)
                {
                    matched.UnionWith(excepting.Select(x => (x.Exception, x.Entry!)));
                    continue;
                }

                candidates.Add(new Candidate(id, code, deciding, places.Contains((code.At.File, code.At.Line)),
                    new Held(id, code.At.File, MemberAt(code.At), code.Key ?? code.Name)));
            }
        }

        candidates.AddRange(PolicyViolations(context, matched, ran, failed, findings));

        // Where Files and Types are both chosen, a file holding a type Types reports is that one finding, not also its file's:
        // modelling the type locates the file, so the file's finding said nothing more. An excepted type leaves its file's, and
        // a known one keeps it out, as a list holds only what the report showed.
        var typed = candidates.Where(x => x.Rule == "optin/unmodelled.type" && !x.Placed).Select(x => x.Code.At.File).ToHashSet(StringComparer.Ordinal);
        candidates.RemoveAll(x => x.Rule == "optin/unmodelled.file" && typed.Contains(x.Code.At.File));

        // A violation another finding reports at its place is still the rule's, so its list keeps it.
        var heldEntries = new List<(SuppressionList List, int Index, Candidate? Found, bool? Matches)>();
        var known = MatchKnown(candidates, lists, failed, findings, heldEntries);
        known.UnionWith(MatchApprovals(candidates, lists, findings));
        var findingOf = new Dictionary<Candidate, Finding>(ReferenceEqualityComparer.Instance);
        foreach (var candidate in candidates.Where(x => !x.Placed))
        {
            var code = candidate.Code;
            // What a person may accept is accepted as an approval; anything else, only as a known violation. Both go in the rule's one file.
            var file = $"{_input.SuppressionsFolder}/{(lists.TryGetValue(candidate.Deciding.Id, out var held) ? held.FileName : SuppressionFiles.FileName(candidate.Deciding.Name, candidate.Deciding.Id))}";
            var accept = candidate.Approves
                ? $"Only when the user accepts it, add {Code(SuppressionFiles.Entry(ApprovalOf(candidate)))} to `{file}`."
                : $"Only when asked to accept it as a known violation, add {Code(SuppressionFiles.Entry(KnownViolationOf(candidate)))} to `{file}`.";
            // A design rule's violation of the model is about an element, not a place in the code. Code is held against the model
            // element it belongs to, and only code with none against its rule: the message already names the rule.
            var finding = new Finding(candidate.Rule, code.Designer ?? ScopeArea, "ModelCode", "error",
                $"{code.Message} {Because(candidate.Deciding)} {accept}",
                SubjectOf(candidate),
                Against: [code.Owner is not null && code.At.File.Length > 0 ? new Anchor(Element: code.Owner) : new Anchor(Element: candidate.Deciding.Id)])
            {
                RuleId = candidate.Deciding.Id,
                CodeLine = code.At.File.Length == 0 ? null : Lines.Of(code.At.File, code.At.Line),
                FromLayer = candidate.FromLayer,
                ToLayer = candidate.ToLayer
            };
            findingOf[candidate] = finding;
            (known.Contains(candidate) ? _knownFindings : findings).Add(finding);
        }

        KnownEntries(heldEntries, findingOf);

        foreach (var holder in _rules.Rules.Where(x => ran.Contains(x.Id)))
        {
            foreach (var exception in holder.Exceptions)
            {
                foreach (var entry in exception.Entries.Where(x => !matched.Contains((exception, x))))
                {
                    findings.Add(new Finding("optin/staleException", ScopeArea, "Code", "warning",
                        $"An exception of the {holder.Label} rule (`{entry}`) matches nothing. Remove it, or correct its Match.", new Anchor(Element: exception.Id))
                    {
                        Corrections = [new ModelCorrection(ModelCorrection.RemoveException, exception.Id) { Entry = entry }]
                    });
                }
            }
        }

        return findings;
    }

    /// <summary>
    /// The policy rules' violations that no exception excepts (guardrails plan, decision 18): each rule runs once per element of
    /// its type; a violation outside the element's folder and Filter, or in code a Context row decides, is dropped; of
    /// several elements reporting one file, line and key, the deepest's stands, the later in model order of two in one folder;
    /// and the exceptions of every rule of the type covering the file apply. A file out of scope is the rule's own reading, as
    /// a rule about project files makes, so it stands. A rule that throws for an element says nothing of that element's code.
    /// </summary>
    private List<Candidate> PolicyViolations(RuleContext context, HashSet<(RuleException, string)> matched, HashSet<string> ran, HashSet<string> failed, List<Finding> findings)
    {
        var candidates = new List<Candidate>();
        var rules = _extensions.SelectMany(x => x.PolicyRules.Select(r => (Extension: x.Id, Rule: r)))
            .GroupBy(x => x.Rule.Id, StringComparer.Ordinal)
            .ToDictionary(x => x.Key, x => x.Last(), StringComparer.Ordinal);
        var skipped = new List<RuleElement>();
        foreach (var (id, (extension, rule)) in rules.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var found = new List<Candidate>();
            foreach (var element in _rules.Rules.Where(x => x.Type == rule.RuleType))
            {
                _input.CancellationToken.ThrowIfCancellationRequested();
                var view = new PolicyRuleElement(element, _codeScope);
                // A change rule with no base doesn't run: it says nothing, so its exceptions aren't stale and its list stays.
                if (rule.NeedsBase(view) && context.Base is null)
                {
                    skipped.Add(element);
                    failed.Add(element.Id);
                    continue;
                }

                ran.Add(element.Id);
                List<RuleViolation> violations;
                try
                {
                    violations = rule.Check(context, view).ToList();
                }
                catch (ArgumentException e)
                {
                    findings.Add(Config("config/ruleInvalid", $"The {element.Label} rule can't run: {e.Message.TrimEnd('.')}.", element.Id));
                    failed.Add(id);
                    continue;
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    Failed(extension, rule, e);
                    failed.Add(id);
                    continue;
                }

                foreach (var violation in violations)
                {
                    // A violation of the model names its element, in its designer, and is known by its key; an exception names
                    // it by the element's name, as it names a type.
                    if (violation.Element is { } broken)
                    {
                        var model = new UnmodelledCode(violation.Designer, violation.At, violation.Name ?? violation.Key, violation.Message, Owner: broken, Type: violation.Name) { Key = violation.Key };
                        found.Add(new Candidate(id, model, element, false, new Held(id, "", "", violation.Key), rule.AcceptedByApproval, violation.Description ?? violation.Message,
                            violation.FromLayer, violation.ToLayer));
                        continue;
                    }

                    // A rule about files looks whatever the scope says (decision 3); a code rule's Context code is read, not checked.
                    var file = violation.At.File;
                    if (!element.Covers(file) || !rule.IsFileRule && _codeScope.Includes(file) && !_codeScope.Checks(file))
                    {
                        continue;
                    }

                    // An exception names the code by its type, its member (Type.Member) or its file, as for any rule.
                    var member = MemberAt(violation.At);
                    var code = new UnmodelledCode(null, violation.At, member.Length > 0 ? member : file, violation.Message,
                        Type: member.Length > 0 ? member.Split('.')[0] : null) { Key = violation.Key };
                    found.Add(new Candidate(id, code, element, false, new Held(id, file, member, violation.Key), rule.AcceptedByApproval, violation.Description ?? violation.Message,
                        violation.FromLayer, violation.ToLayer));
                }
            }

            foreach (var same in found.GroupBy(x => (x.Code.At.File, x.Code.At.Line, x.Violation.Key)).OrderBy(x => x.Key.File, StringComparer.Ordinal).ThenBy(x => x.Key.Line))
            {
                var deepest = same.OrderByDescending(x => x.Deciding.BasePath.Length).ThenByDescending(x => x.Deciding.Order).First();
                var code = deepest.Code;
                var excepting = _rules.Covering(rule.RuleType, code.At.File).SelectMany(x => x.Exceptions)
                    .Select(x => (Exception: x, Entry: x.MatchOf(code.At.File, code.Name, code.Type)))
                    .Where(x => x.Entry is not null)
                    .ToList();
                if (excepting.Count > 0)
                {
                    matched.UnionWith(excepting.Select(x => (x.Exception, x.Entry!)));
                    continue;
                }

                candidates.Add(deepest);
            }
        }

        // The report holds only drift, so a run that couldn't compare with a base says so once, in the log (decision 21).
        if (skipped.Count > 0)
        {
            findings.Add(new Finding("scope/changeRulesNotRun", ScopeArea, "Code", "info",
                skipped.Count == 1
                    ? $"Change rules not run: {BaseMissing}. The {skipped[0].Label} rule compares the code with the default branch, so it said nothing."
                    : $"Change rules not run: {BaseMissing}. The {string.Join(", ", skipped.Take(skipped.Count - 1).Select(x => x.Label))} and {skipped[^1].Label} rules compare the code with the default branch, so they said nothing.",
                Root));
        }

        return candidates;
    }

    /// <summary>
    /// A list's line as one inline code span, to be copied as it is: fenced by a run of backticks longer than any in it, padded
    /// with a space where it holds one, as CommonMark reads a code span. A decision's description quotes code in backticks of
    /// its own, which would otherwise end a single-backtick span and leave the rest to be escaped as Markdown.
    /// </summary>
    private static string Code(string text)
    {
        var (longest, run) = (0, 0);
        foreach (var c in text)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        var fence = new string('`', longest + 1);
        return longest == 0 ? $"{fence}{text}{fence}" : $"{fence} {text} {fence}";
    }

    /// <summary>The rule a finding answers to, and why it exists when its Reason says.</summary>
    private static string Because(RuleElement rule) =>
        rule.Reason is { } reason ? $"Rule: {rule.Label} ({reason.TrimEnd('.')})." : $"Rule: {rule.Label}.";

    private Anchor Root => new(Text: CodebaseStructure);

    /// <summary>The rule of an in-scope file no reader reads.</summary>
    internal const string UnreadRule = "scope/unread";

    /// <summary>
    /// <c>scope/unread</c>: each checked file a framework the code uses reads only where its code names the file, and no code
    /// does (code-reader.md, Claimed files), as nothing in it is checked: an <c>.html</c> file no Angular component, Jinja
    /// render or Spring handler names. The AI sees it and builds a house rule that reads it; code that isn't to be checked is
    /// taken out of the Drift Scope with a reason. A file of a kind no installed language reads at all (a SQL or PowerShell
    /// script, a config file, an image, a DLL) isn't one: no reader could take what a designer states from it, so it can't
    /// drift. A Context row's code is read, not checked. A hidden file (a name starting with <c>.</c>) nothing reads is a
    /// tool's configuration, and isn't one; nor is a file a stack names as its tools' (<see cref="IDriftExtension.ToolFiles"/>),
    /// nor a package file, which an ecosystem reads (<see cref="IDriftExtension.PackageFiles"/>).
    /// </summary>
    private List<Finding> UnreadFiles()
    {
        var findings = new List<Finding>();
        var tools = _extensions.SelectMany(x => x.ToolFiles).Distinct(StringComparer.OrdinalIgnoreCase).Select(x => new GlobPattern(x)).ToList();
        bool Known(string path) => tools.Any(x => x.IsMatch(path)) || _packageFiles.Any(x => x.Reader.Reads(path));
        // Only a framework the code uses, whose language claimed a file this run, reads some files of the kind: a .NET
        // application's README.md isn't left unread by Vue's Markdown reader, which reads none of its files.
        var claiming = _claimed.Values.Select(x => x.Language).ToHashSet(StringComparer.Ordinal);
        var claimers = _languages.Select(x => x.Language).OfType<IClaimingLanguage>().Where(x => claiming.Contains(x.Name)).ToList();
        // A hidden file no language reads is a tool's configuration, as a hidden folder is (.gitignore, .editorconfig, .env), and
        // no designer states anything of it; one a language reads is code like any other (Nitro's dept/.post.ts).
        foreach (var path in _files.Where(x => _codeScope.Checks(x.Path) && LanguageOf(x.Path) is null && !Path.GetFileName(x.Path).StartsWith('.') && !Known(x.Path))
                     .Select(x => x.Path).OrderBy(x => x, StringComparer.Ordinal))
        {
            var could = claimers.Where(x => x.MayClaim(path)).Select(x => x.Title).Distinct().Order(StringComparer.Ordinal).ToList();
            if (could.Count == 0)
            {
                continue;
            }

            var extension = Path.GetExtension(path) is { Length: > 0 } written ? $"`{written}` files" : "files like it";
            var why = $"the {string.Join(" and ", could)} {(could.Count == 1 ? "reader reads" : "readers read")} {extension} only where their code names one or a folder they declare holds it, and no code does for this one";
            findings.Add(new Finding(UnreadRule, ScopeArea, "Code", "error",
                $"Nothing reads `{path}`: {why}, so nothing in it is checked. Build a house rule that reads it, or take it out of the Drift Scope with a reason.",
                new Anchor(File: path, Line: 1)));
        }

        return findings;
    }

    /// <summary>
    /// The rule elements' own configuration: a Drift Check stereotype left from 1.x, whose rules no longer run, a Filter
    /// line the matcher can't take, a Must Be Modelled rule that chooses nothing, and an exception with no Match or no reason.
    /// Each finding names the element at fault.
    /// </summary>
    private List<Finding> RuleFindings()
    {
        var findings = new List<Finding>();
        foreach (var (element, name) in _rules.DriftChecks)
        {
            findings.Add(Config("config/driftCheck",
                $"The Drift Check stereotype on `{name}` isn't read any more: rule elements replaced it. Add a Must Be Modelled rule for its Opt-in Rules, " +
                "with its exceptions as the rule's children and a Drift Scope Out row for each scope/unread exception, then remove the stereotype.", element));
        }

        foreach (var rule in _rules.Rules)
        {
            foreach (var line in rule.Filter.Where(x => x.Unsupported is not null))
            {
                findings.Add(Config("config/glob", $"The {rule.Label} rule's Filter has the glob `{line.Pattern}`, which matches no file: {line.Unsupported}.", rule.Id));
            }

            if (rule.Type == RuleModel.MustBeModelled && !rule.What.Any(x => WhatChoices.Values.Contains(x, StringComparer.Ordinal)))
            {
                findings.Add(Config("config/ruleEmpty", $"The {rule.Label} rule chooses nothing in its What, so it checks nothing. Choose what must be modelled, or remove the rule.", rule.Id));
            }

            foreach (var exception in rule.Exceptions)
            {
                if (!exception.Entries.Any())
                {
                    findings.Add(Config("config/exceptionMatch", $"An exception of the {rule.Label} rule has no Match entries, so it excepts nothing. Say what code it excepts, or remove it.", exception.Id));
                }

                if (exception.Reason is null)
                {
                    findings.Add(Config("config/exceptionReason", $"An exception of the {rule.Label} rule (`{exception.Match.Replace('\n', ' ')}`) has no reason. Say why this code is right, though the rule would report it.", exception.Id));
                }
            }
        }

        return findings;
    }

    private Finding Config(string rule, string message, string? element = null) =>
        new(rule, ScopeArea, "Code", "error", message, element is null ? Root : new Anchor(Element: element));
}
