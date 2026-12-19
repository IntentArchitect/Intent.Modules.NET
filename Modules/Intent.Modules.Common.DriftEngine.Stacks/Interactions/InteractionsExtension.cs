using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Messaging;

namespace Intent.Modules.Common.DriftEngine.Stacks.Interactions;

/// <summary>
/// What an operation, command, query or handler does, as the Services designer links it: what it invokes
/// (<c>intent.invokes</c>, a Perform Invocation) and which entities it creates, updates, deletes or queries (the Entity
/// Actions). The Services vocabulary claims each link; this reads it from the code the source runs, the code's own methods it
/// calls included, in any language and with any data access: a <c>DbSet&lt;T&gt;</c>, a repository of the entity, a
/// generic repository's <c>Find&lt;T&gt;()</c>.
/// </summary>
public sealed class InteractionsExtension : IDriftExtension
{
    public string Id => "intent.interactions";

    public IEnumerable<IClaimReader> ClaimReaders => [new InvocationReader(), new EntityActionReader()];

    public IEnumerable<IOptInRule> OptInRules => [new UnmodelledEntityActions()];
}

/// <summary>
/// <c>unmodelled.entityAction</c>, turned on by Must Be Modelled's Interactions: what a Services Command, Query or Operation's
/// code does to a Domain class that no Entity Action of it states, read as the links are (<see cref="EntityActionReader"/>), in
/// any language (user decision, 2026-12-06). A create, update or delete is always asked for. A query only when reading is the
/// whole job: the code changes no class, nor does another element's code it runs, and the model states no other interaction of
/// the element, so a lookup made on the way to a change isn't drawn and the diagram stays readable; it is then one finding
/// naming what is read. What the Domain's own
/// classes and services do in their methods is the domain's behaviour, not the element's interaction, so code reached inside
/// them isn't read: a command calling <c>order.AddLine(...)</c> updates the order, and the line the order creates is its own.
/// Nor is the code of a type that implements or derives from one of them, such as a repository's implementation: the call
/// of the repository is the element's data access, and how the repository does it is the repository's. Another modelled
/// element's code is that element's in the same way: the methods another Command, Query or Operation's code starts from are
/// neither read nor walked through, as what they do is stated, or asked for, on it. A facade's operation that calls a
/// handler's operation isn't asked for what the handler writes, whether or not its Perform Invocation is drawn. Code that
/// creates a class and saves it creates it: its save isn't asked for as an update. A method passed by name as a delegate
/// (<c>new Resolver(pass.ScanAt)</c>) may run only when what it is handed to calls it: what it writes still counts, but what it
/// reads alone doesn't make the element one that only reads.
/// </summary>
internal sealed class UnmodelledEntityActions : IOptInRule
{
    private const string Designer = "Services";

    private static readonly IReadOnlyDictionary<string, string> Links = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["creates"] = "Create Entity Action",
        ["updates"] = "Update Entity Action",
        ["deletes"] = "Delete Entity Action"
    };

    public string Id => "unmodelled.entityAction";

    public string? What => "Interactions";

    public IEnumerable<UnmodelledCode> Find(RuleContext context)
    {
        var entities = context.Model.Elements("Domain", "Class").ToList();
        if (entities.Count == 0)
        {
            yield break;
        }

        var reach = ReachContext.Of(context, Designer);
        var sources = context.Model.Elements(Designer).Where(x => x.SpecializationType is "Command" or "Query" or "Operation").ToList();
        // Where each element's code starts, so the walk from one stops at another's.
        var units = sources.Select(x => Reach.Units(reach, x)).ToList();
        var startOf = new Dictionary<MemberNode, List<IElement>>();
        for (var i = 0; i < sources.Count; i++)
        {
            foreach (var (_, member) in units[i])
            {
                if (!startOf.TryGetValue(member, out var starting))
                {
                    startOf[member] = starting = [];
                }

                starting.Add(sources[i]);
            }
        }

        var domain = new Dictionary<TypeNode, bool>(ReferenceEqualityComparer.Instance);
        bool IsDomain(TypeNode type)
        {
            if (!domain.TryGetValue(type, out var found))
            {
                domain[type] = found = new[] { type }.Concat(context.Code.Bases(type)).Any(x => context.ElementOf(x) is ("Domain", _));
            }

            return found;
        }

        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            if (units[i].Count == 0)
            {
                continue;
            }

            bool Stop(TypeNode type, MemberNode member) => IsDomain(type) || startOf.TryGetValue(member, out var others) && !others.Contains(source);
            var application = Reach.Walk(context.Code, units[i], Stop).Where(x => !IsDomain(x.Type)).ToList();
            // A method the code passes by name as a delegate may run when what it is handed to calls it, not as part of this code
            // (ForPass hands a resolver ScanAt), or within it (a lock helper calling it): its writes still count, so the element
            // isn't one that only reads, but its reads alone don't make it one.
            var direct = Reach.Walk(context.Code, units[i], Stop, references: false).Where(x => !IsDomain(x.Type)).ToList();
            var writes = new List<(IElement Entity, string Action, Span At)>();
            var reads = new List<(IElement Entity, Span At)>();
            // Every entity at once: each reached method is looked up once, not once per entity.
            foreach (var (entity, acts) in entities.Zip(EntityActionReader.Act(reach, entities, null, application, strict: true)))
            {
                // Saving what it has just created is the create (JPA's save(order) after new Order(...)), not an update.
                writes.AddRange(new[] { ("creates", acts.Created), ("updates", acts.Created is null ? acts.Updated : null), ("deletes", acts.Deleted) }
                    .Where(x => x.Item2 is not null)
                    .Select(x => (entity, x.Item1, x.Item2!)));
            }

            // Reads are asked for only when nothing is written and the model states no link, so they are read only then.
            var links = LinksOf(source);
            if (writes.Count == 0 && links.Count == 0)
            {
                foreach (var (entity, acts) in entities.Zip(EntityActionReader.Act(reach, entities, null, direct, strict: true)))
                {
                    if (acts.Queried is { } queried)
                    {
                        reads.Add((entity, queried));
                    }
                }

                // Reading is the whole job only when nothing the code runs changes anything, another element's code included: a
                // save it hands to a modelled operation is asked of that operation, but the reads that feed it are no query.
                if (reads.Count > 0 && Writes(reach, entities, Reach.Walk(context.Code, units[i], (type, _) => IsDomain(type)).Where(x => !IsDomain(x.Type)).ToList()))
                {
                    reads.Clear();
                }
            }

            foreach (var (entity, action, at) in writes.Where(x => !links.Any(l => l.Link == Links[x.Action] && Targets(l.Target, x.Entity))))
            {
                var (name, type) = Where(application, at, source);
                yield return new UnmodelledCode(Designer, at, name,
                    $"`{source.Name}` {action} `{entity.Name}` in the code, but no {Links[action]} of it states it. Model one, or add an exception with a reason to its rule.",
                    source.Id, type)
                {
                    Key = $"{source.Name} {action} {entity.Name}"
                };
            }

            if (writes.Count == 0 && reads.Count > 0 && links.Count == 0)
            {
                var (name, type) = Where(application, reads[0].At, source);
                var read = string.Join(", ", reads.Select(x => $"`{x.Entity.Name}`"));
                yield return new UnmodelledCode(Designer, reads[0].At, name,
                    $"`{source.Name}` only reads, querying {read}, but no Query Entity Action of it states what it reads. Model one to what it is for, or add an exception with a reason to its rule.",
                    source.Id, type)
                {
                    Key = $"{source.Name} queries"
                };
            }
        }
    }

    /// <summary>Whether the reached code creates, updates or deletes any of the entities.</summary>
    private static bool Writes(ReachContext reach, IReadOnlyList<IElement> entities, IReadOnlyList<(TypeNode Type, MemberNode Member)> reached) =>
        EntityActionReader.Act(reach, entities, null, reached, strict: true).Any(x => x.Created is not null || x.Updated is not null || x.Deleted is not null);

    /// <summary>The element's links in the model: each association it is the source of, with its type and target.</summary>
    private static List<(string Link, IElement Target)> LinksOf(IElement source) =>
        (source.AssociatedElements ?? [])
            .Where(end => end.Association is { } association && association.TargetEnd?.Id == end.Id && association.SourceEnd?.TypeReference.Target()?.Id == source.Id)
            .Select(end => (end.Association.SpecializationType, end.TypeReference.Target() as IElement))
            .Where(x => x.Item2 is not null)
            .Select(x => (x.SpecializationType, x.Item2!))
            .ToList();

    /// <summary>A link acts on the entity: it targets the class, or one of its operations or constructors.</summary>
    private static bool Targets(IElement target, IElement entity) => target.Id == entity.Id || target.ParentElement?.Id == entity.Id;

    /// <summary>What an exception names the code by, <c>Type.Member</c> of the reached method holding it, and its type; else the element's name.</summary>
    private static (string Name, string? Type) Where(IReadOnlyList<(TypeNode Type, MemberNode Member)> reached, Span at, IElement source) =>
        reached.FirstOrDefault(x => x.Member.At.File == at.File && x.Member.At.Contains(at)) is { Type: not null } holder
            ? ($"{holder.Type.Name}.{holder.Member.Name}", holder.Type.Name)
            : (source.Name, null);
}

/// <summary>
/// What reading what an element's code reaches needs, from a claim (<see cref="ClaimContext"/>) or a rule
/// (<see cref="RuleContext"/>), so a rule reads the Entity Action reading's facts as a claim does.
/// </summary>
internal sealed record ReachContext(
    CodeGraph Code,
    ModelContext Model,
    Func<IElement, MemberNode?> MemberOf,
    Func<IElement, TypeNode?> TypeOf,
    Func<IElement, IElement?> Owner,
    Func<IElement, string, string?, object?> LocatedOf)
{
    public static ReachContext Of(ClaimContext context) =>
        new(context.Code, context.Model, context.MemberOf, context.TypeOf, context.Owner, (element, kind, designer) => context.LocatedOf(element, kind, designer));

    /// <param name="designer">The designer of the elements it reads the code of: <c>Services</c>.</param>
    public static ReachContext Of(RuleContext context, string designer) =>
        new(context.Code, context.Model, x => context.MemberOf(designer, x), x => context.TypeOf(designer, x), context.Owner,
            (element, kind, other) => context.LocatedOf(other ?? designer, element, kind));
}

/// <summary>A Domain class an element's code creates, updates or deletes, and where (<see cref="EntityActions.WritesOf"/>).</summary>
/// <param name="Entity">The Domain designer's class.</param>
/// <param name="Action"><c>creates</c>, <c>updates</c> or <c>deletes</c>.</param>
/// <param name="At">The code that does it.</param>
public sealed record EntityWrite(IElement Entity, string Action, Span At);

/// <summary>
/// What an element's code does to the Domain designer's classes, as the Entity Action links are read
/// (<see cref="EntityActionReader"/>), for a rule: a query that must not write, say.
/// </summary>
public static class EntityActions
{
    /// <summary>
    /// The Domain classes the code of <paramref name="source"/> (an operation, a command or query, a handler) and what it
    /// reaches creates, updates or deletes, each with where. Null when no code of it was located, so what it does can't be read.
    /// </summary>
    /// <param name="designer">The designer <paramref name="source"/> is in: <c>Services</c>.</param>
    public static IReadOnlyList<EntityWrite>? WritesOf(RuleContext context, string designer, IElement source)
    {
        var reach = ReachContext.Of(context, designer);
        var reached = Reach.From(reach, source, out var own);
        if (own == 0)
        {
            return null;
        }

        var writes = new List<EntityWrite>();
        var entities = context.Model.Elements("Domain", "Class").ToList();
        foreach (var (entity, acts) in entities.Zip(EntityActionReader.Act(reach, entities, null, reached)))
        {
            writes.AddRange(new[] { ("creates", acts.Created), ("updates", acts.Updated), ("deletes", acts.Deleted) }
                .Where(x => x.Item2 is not null)
                .Select(x => new EntityWrite(entity, x.Item1, x.Item2!)));
        }

        return writes;
    }
}

/// <summary>
/// The code a link's source runs: its own methods, and every method of the code they call or a library they hand an object
/// to calls back (<see cref="MessageCode.Runs"/>), transitively.
/// </summary>
internal static class Reach
{
    private sealed class Cache
    {
        public Dictionary<IElement, IReadOnlyList<(TypeNode Type, MemberNode Member)>> Sources { get; } = new(ReferenceEqualityComparer.Instance);
    }

    /// <summary>The source of a link's target end: an operation, a command or query, or a handler.</summary>
    public static IElement? Source(ClaimContext context, IAssociationEnd end) => context.Owner(end);

    /// <summary>The source's own methods (<see cref="MessageCode.Units"/>), then what they reach, nearest first.</summary>
    public static IReadOnlyList<(TypeNode Type, MemberNode Member)> From(ClaimContext context, IElement source, out int own) => From(ReachContext.Of(context), source, out own);

    /// <summary>The source's own methods (<see cref="MessageCode.Units"/>), then what they reach, nearest first.</summary>
    public static IReadOnlyList<(TypeNode Type, MemberNode Member)> From(ReachContext context, IElement source, out int own)
    {
        var units = Units(context, source);
        own = units.Count;
        if (context.Code.Get<Cache>() is not { } cache)
        {
            context.Code.Set(cache = new Cache());
        }

        if (cache.Sources.TryGetValue(source, out var reached))
        {
            return reached;
        }

        cache.Sources[source] = reached = Walk(context.Code, units, null);
        return reached;
    }

    /// <summary>The source's own methods, where its code starts (<see cref="MessageCode.Units"/>).</summary>
    public static IReadOnlyList<(TypeNode Type, MemberNode Member)> Units(ReachContext context, IElement source) =>
        MessageCode.Units(context.Code, source, context.MemberOf, context.TypeOf, context.Owner, x => MessageCode.NamesOf(context.Model, x));

    /// <summary>
    /// The units, then the code's own methods they call or a library they hand an object to calls back, transitively, nearest
    /// first; a method <paramref name="stop"/> says is someone else's code is neither read nor walked through.
    /// </summary>
    /// <param name="references">
    /// Whether a method passed by name as a delegate (<c>new Resolver(pass.ScanAt)</c>) is walked into, as one that runs. Only
    /// <see cref="UnmodelledEntityActions"/>' reads leave it out, as it may run only when what it is handed to calls it.
    /// </param>
    public static IReadOnlyList<(TypeNode Type, MemberNode Member)> Walk(CodeGraph code, IReadOnlyList<(TypeNode Type, MemberNode Member)> units, Func<TypeNode, MemberNode, bool>? stop,
        bool references = true)
    {
        var all = new List<(TypeNode Type, MemberNode Member)>();
        var seen = new HashSet<MemberNode>();
        var queue = new Queue<(TypeNode Type, MemberNode Member)>(units.Where(x => seen.Add(x.Member)));
        while (queue.TryDequeue(out var current))
        {
            all.Add(current);
            foreach (var call in current.Member.Calls.Where(x => references || !x.IsReference))
            {
                foreach (var body in MessageCode.Runs(code, current.Type, call).Where(x => seen.Add(x.Member)))
                {
                    if (stop is null || !stop(body.Type, body.Member))
                    {
                        queue.Enqueue(body);
                    }
                }
            }
        }

        return all;
    }

    /// <summary>Where a finding says the code was read: the source's own method, or its handlers.</summary>
    public static string Where(IReadOnlyList<(TypeNode Type, MemberNode Member)> units, int own) =>
        own == 1 ? $"`{MessageCode.Display(units[0].Type, units[0].Member)}` ({units[0].Member.At.File})"
            : $"any of {string.Join(", ", units.Take(own).Select(x => $"`{MessageCode.Display(x.Type, x.Member)}`"))}";

    /// <summary>A model element as a finding names its source.</summary>
    public static string Describe(ClaimContext context, IElement source) => source switch
    {
        IAssociationEnd => MessageCode.Describe(source),
        { SpecializationType: "Operation" } when context.Owner(source) is { } owner => $"`{owner.Name}.{source.Name}`",
        _ => $"`{source.Name}`"
    };

    /// <summary>What an element's existence claim located, in this claim's designer or another.</summary>
    public static T? Located<T>(ClaimContext context, IElement element, string kind) where T : class => Located<T>(ReachContext.Of(context), element, kind);

    /// <summary>What an element's existence claim located, in the context's designer or another.</summary>
    public static T? Located<T>(ReachContext context, IElement element, string kind) where T : class =>
        context.LocatedOf(element, kind, null) as T
        ?? context.LocatedOf(element, kind, "Domain") as T
        ?? context.LocatedOf(element, kind, "Services") as T;

    /// <summary>
    /// The value names the type: it creates one, is one, or is given one, or a wrapper over one (<c>IdentifiedCommand&lt;T, R&gt;</c>);
    /// or, when <paramref name="name"/> is given, the expression it is given names it as a type argument, as a load through a
    /// generic repository does (<c>Find&lt;Order&gt;(...).FirstOrDefault()</c>), whose result's type the code doesn't declare.
    /// </summary>
    public static bool Carries(ValueNode value, Func<TypeRefNode, bool> isType, string? name = null, int depth = 0) =>
        value.Creations.Any(x => Over(x.Type, isType))
        || value.Parameter?.Type is { } parameter && Over(parameter, isType)
        || value.Types.Any(x => Over(x, isType))
        // The name is in the text before the pattern is built: a pattern per entity would also evict the cached ones.
        || name is not null && value.Text.Contains(name, StringComparison.Ordinal)
                            && System.Text.RegularExpressions.Regex.IsMatch(value.Text, $@"<\s*{System.Text.RegularExpressions.Regex.Escape(name)}\s*[,>]")
        || depth < 3 && (value.Given.Any(x => Carries(x, isType, name, depth + 1)) || Projected(value).Any(x => Carries(x, isType, name, depth + 1)));

    /// <summary>
    /// What the lambdas of the calls a value is the result of return, along the chain: a projection's result holds them
    /// (<c>groups.Select(g =&gt; new WorkItemGroup(g.Id)).ToList()</c>, Java's <c>stream().map(...)</c>, TypeScript's
    /// <c>map(...)</c>). A lambda whose value is a test or a member read (<c>Any(x =&gt; x.IsOpen)</c>) returns no creation.
    /// </summary>
    public static IEnumerable<ValueNode> Projected(ValueNode value)
    {
        for (var call = value.Call; call is not null; call = call.On)
        {
            foreach (var function in call.Arguments.Select(x => x.Function).OfType<FunctionNode>())
            {
                foreach (var returned in function.Returns)
                {
                    yield return returned;
                }
            }
        }
    }

    private static readonly System.Text.RegularExpressions.Regex WordPattern = new("[A-Z]?[a-z0-9]+|[A-Z]+(?![a-z])");

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<string>> WordsOf = new(StringComparer.Ordinal);

    /// <summary>
    /// A name's words, lower case: <c>BulkInsert</c> is <c>bulk</c>, <c>insert</c>; <c>save_all</c> is <c>save</c>, <c>all</c>.
    /// Each name's are worked out once: a reading asks for a call's for every entity it reads it for. The process outlives a
    /// run, so the names kept are bounded.
    /// </summary>
    public static IReadOnlyList<string> Words(string name)
    {
        if (WordsOf.TryGetValue(name, out var words))
        {
            return words;
        }

        if (WordsOf.Count > 200_000)
        {
            WordsOf.Clear();
        }

        return WordsOf[name] = WordPattern.Matches(name).Select(m => m.Value.ToLowerInvariant()).ToList();
    }

    /// <summary>The type is the one, or names it as a type argument.</summary>
    public static bool Over(TypeRefNode type, Func<TypeRefNode, bool> isType) => isType(type) || type.Arguments.Any(x => Over(x, isType));
}

/// <summary>
/// A Perform Invocation: the source's code calls the target operation (on its type, an interface of it, or an implementation),
/// or hands on the target command or query, created, given or wrapped.
/// </summary>
internal sealed class InvocationReader : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["intent.invokes"];

    public ClaimReading? Read(ClaimContext context)
    {
        if (context.Element is not IAssociationEnd { TypeReference.Element: IElement target } end || Reach.Source(context, end) is not { } source)
        {
            return null;
        }

        var reached = Reach.From(context, source, out var own);
        if (own == 0)
        {
            return ClaimReading.CantVerify("notFound", $"No method of the code is {Reach.Describe(context, source)}, so what it invokes can't be read.");
        }

        if (target.SpecializationType is "Command" or "Query")
        {
            var request = Reach.Located<TypeNode>(context, target, "type.exists");
            foreach (var (type, member) in reached)
            {
                bool IsRequest(TypeRefNode reference) => context.Code.TypeFor(reference, type) is { } resolved
                    ? request is null ? resolved.Name == target.Name : resolved == request
                    : reference.Name == target.Name;
                if (member.Calls.FirstOrDefault(call => call.Arguments.Any(x => Reach.Carries(x, IsRequest))) is { } send)
                {
                    return ClaimReading.Compared("present", send.At, true);
                }
            }

            return Absent(context, source, target, reached, own, $"no `{target.Name}` is handed on");
        }

        var owner = context.Owner(target);
        var method = Reach.Located<MemberNode>(context, target, "member.exists");
        var declaring = owner is null ? null : Reach.Located<TypeNode>(context, owner, "type.exists");
        var name = method?.Name ?? target.Name;
        foreach (var (type, member) in reached)
        {
            // An operation with no method of its own in the code, another application's that a client of this one calls, is
            // called by its name, or by the name .NET's task-based pattern gives its asynchronous form: Ordering's
            // OrdersService.FindOrderById is IOrdersService.FindOrderByIdAsync in Invoicing's HTTP client.
            foreach (var call in member.Calls.Where(x => x.Name == name || method is null && x.Name == name + "Async"))
            {
                if (method is not null && (call.Target?.Member == method
                                           || context.Code.Targets(call.Name, call.Receiver, call.ReceiverType, call.Arguments.Count, type).Any(x => x.Member == method))
                    || OnTarget(context.Code, call, type, declaring, owner?.Name))
                {
                    return ClaimReading.Compared("present", call.At, true);
                }
            }
        }

        return Absent(context, source, target, reached, own, $"no call of `{owner?.Name}.{target.Name}` is made");
    }

    /// <summary>
    /// The call is made on the target's type: its class, an interface it implements or a class implementing it, or, called
    /// unqualified, the caller's own type or a base of it. By name when the target's type isn't located.
    /// </summary>
    private static bool OnTarget(CodeGraph code, CallNode call, TypeNode from, TypeNode? declaring, string? owner)
    {
        if (call.ReceiverType is null)
        {
            return call.Receiver is null or "this" or "base" or "super"
                ? declaring is not null && (from == declaring || code.Bases(from).Contains(declaring))
                : call.Receiver == owner || declaring is not null && call.Receiver == declaring.Name;
        }

        if (code.TypeFor(call.ReceiverType, from) is { } receiver && declaring is not null)
        {
            return receiver == declaring || code.Bases(declaring).Contains(receiver) || code.Bases(receiver).Contains(declaring);
        }

        // Another application's class, which no element of this model locates, is the code's type of its name: a call on an
        // interface it implements is its call (IAnalyticsService.OpenApplicationAsync is AnalyticsApiClient's).
        if (declaring is null && owner is not null && code.TypeFor(call.ReceiverType, from) is { } held
            && code.TypesNamed(owner).Any(x => x == held || code.Bases(x).Contains(held)))
        {
            return true;
        }

        return owner is not null && (call.ReceiverType.Name == owner || call.ReceiverType.Name == $"I{owner}")
               || declaring is not null && (call.ReceiverType.Name == declaring.Name || call.ReceiverType.Name == $"I{declaring.Name}");
    }

    private static ClaimReading Absent(ClaimContext context, IElement source, IElement target, IReadOnlyList<(TypeNode Type, MemberNode Member)> reached, int own, string what) =>
        ClaimReading.Compared("absent", reached[0].Member.At, false,
            $"{Reach.Describe(context, source)} invokes `{(context.Owner(target) is { SpecializationType: not ("Folder") } owner ? $"{owner.Name}." : "")}{target.Name}` in the model, but it isn't in the code: {what} in {Reach.Where(reached, own)} or the code's own methods it calls. Remove the Perform Invocation if the code is right.");
}

/// <summary>
/// An Entity Action. The code the source runs creates the entity (<c>new</c> it, or add or insert one), deletes it
/// (<c>Delete…</c> or <c>Remove…</c> of it), queries it (any other data access that names it), or updates it (an update or
/// save of it, or a load of it then a change, by a method of its own or by setting its properties; a save alone isn't one). Data access names the entity by a type argument
/// (<c>Find&lt;Order&gt;()</c>, <c>Set&lt;Order&gt;()</c>), by what it is made on (a <c>DbSet&lt;Order&gt;</c>, a repository
/// whose bases name <c>Order</c>, an <c>OrderRepository</c>), or by what it is given (an <c>Order</c>).
/// An aggregate is loaded and changed as a whole, its parts being what it owns through a composite association (the Domain
/// designer's association whose owning end is of multiplicity 1): a change made through the entity to a part changes it
/// (<c>order.Payment.Fail()</c>, <c>order.OrderItems.Remove(item)</c>), and a part is loaded with its owner
/// (<c>customer.Preferences.SpecialOffers = true</c> after the customer's load updates its <c>Preferences</c>).
/// </summary>
internal sealed class EntityActionReader : IClaimReader
{
    private static readonly string[] DeleteVerbs = ["delete", "remove"];
    private static readonly string[] CreateVerbs = ["add", "insert", "create", "persist"];
    private static readonly string[] UpdateVerbs = ["update", "save", "upsert", "attach", "merge", "modify", "patch", "replace", "set"];

    /// <summary>What an object that stores itself is asked to do: <c>Save</c>, <c>insert()</c>, <c>persist</c>.</summary>
    private static readonly string[] StoreVerbs = ["save", "insert", "persist", "upsert"];

    /// <summary>
    /// What a value hands on that the code creates: what it is created as (<see cref="Messaging.MessageCode.Created"/>, through
    /// locals and the code's own methods), what a projection of it returns (<see cref="Reach.Projected"/>), and what each of
    /// those is built from, as data access stores an object with what it holds: the <c>TeamNextAction</c>s in
    /// <c>store.SaveProjectAsync(statuses)</c> after <c>statuses = dto.Statuses.Select(x =&gt; new TeamStatus(x.Id,
    /// x.NextActions.Select(a =&gt; new TeamNextAction(a.Label)).ToList())).ToList()</c>.
    /// </summary>
    private static IEnumerable<CreationNode> Handed(CodeGraph code, TypeNode from, ValueNode value, int depth = 0)
    {
        if (depth > 4)
        {
            yield break;
        }

        foreach (var creation in Messaging.MessageCode.Created(code, from, value))
        {
            yield return creation;
            foreach (var held in creation.Arguments.Concat(creation.Initializers.Select(x => x.Value)).Concat(creation.Items)
                         .SelectMany(x => Handed(code, from, x, depth + 1)))
            {
                yield return held;
            }
        }

        foreach (var projected in Reach.Projected(value).Concat(value.Given.SelectMany(Reach.Projected)).SelectMany(x => Handed(code, from, x, depth + 1)))
        {
            yield return projected;
        }

        // A literal's items: a tuple's (headRef, new TeamPullRequest(...)), an array's.
        foreach (var item in value.Items.SelectMany(x => Handed(code, from, x, depth + 1)))
        {
            yield return item;
        }
    }

    /// <summary>
    /// Where the method makes the entity a local of it holds: the creation of the entity the method's steps give the local
    /// (<c>var configuration = new ModuleConfigurationPersistable { ... }</c>), or, where its language reader gives no steps,
    /// the method's only creation of the entity. Null for a parameter, a field or a path, and when the local is given a load.
    /// </summary>
    private static Span? MadeAs(CodeGraph code, TypeNode type, MemberNode member, string local, Func<TypeRefNode, bool> isEntity)
    {
        if (member.Body is not { } body || local is "this" or "self" || !local.All(x => char.IsLetterOrDigit(x) || x == '_')
            || body.Parameters.Any(x => x.Name == local))
        {
            return null;
        }

        if (body.Steps is { } steps)
        {
            return Sets(steps).Where(x => x.Local == local && x.Value is not null)
                .SelectMany(x => Handed(code, type, x.Value!)).FirstOrDefault(x => isEntity(x.Type))?.At;
        }

        return body.Creations.Where(x => isEntity(x.Type)).ToList() is [var only] ? only.At : null;
    }

    private static IEnumerable<SetStep> Sets(IEnumerable<StepNode> steps) => steps.SelectMany(step => step switch
    {
        SetStep set => [set],
        IfStep branch => Sets(branch.Then).Concat(Sets(branch.Else)),
        LoopStep loop => Sets(loop.Body).Concat(Sets(loop.Next)),
        EachStep each => Sets(each.Body),
        _ => []
    });

    /// <summary>What a call on a collection of parts does to change it: adds to it, removes from it or clears it.</summary>
    private static readonly string[] CollectionChanges = ["add", "insert", "remove", "delete", "clear", "append", "push", "unshift", "extend", "put", "pop", "discard", "splice"];

    /// <summary>What adds to a collection beyond <see cref="CreateVerbs"/>: Python's <c>append</c> and <c>extend</c>, JavaScript's <c>push</c> and <c>unshift</c>, a map's <c>put</c>.</summary>
    private static readonly string[] CollectionAdds = ["append", "push", "unshift", "extend", "put"];

    /// <summary>What takes from a collection beyond <see cref="DeleteVerbs"/>: <c>clear</c>, Python's <c>pop</c> and <c>discard</c>, JavaScript's <c>splice</c>.</summary>
    private static readonly string[] CollectionRemoves = ["clear", "pop", "discard", "splice"];

    private static readonly IReadOnlyDictionary<string, (string Verb, string Link)> Actions = new Dictionary<string, (string, string)>
    {
        ["intent.creates"] = ("creates", "Create Entity Action"),
        ["intent.updates"] = ("updates", "Update Entity Action"),
        ["intent.deletes"] = ("deletes", "Delete Entity Action"),
        ["intent.queries"] = ("queries", "Query Entity Action")
    };

    public IReadOnlyCollection<string> Kinds { get; } = Actions.Keys.ToList();

    public ClaimReading? Read(ClaimContext context)
    {
        if (context.Element is not IAssociationEnd { TypeReference.Element: IElement target } end || Reach.Source(context, end) is not { } source)
        {
            return null;
        }

        // A link to a constructor or operation acts on its class.
        var entity = target.SpecializationType == "Class" ? target : context.Owner(target) ?? target;
        var (verb, link) = Actions[context.Kind];
        var reach = ReachContext.Of(context);
        var reached = Reach.From(reach, source, out var own);
        if (own == 0)
        {
            return ClaimReading.CantVerify("notFound", $"No method of the code is {Reach.Describe(context, source)}, so what it {verb} can't be read.");
        }

        // A link to an operation states that it is the way: ShipOrderCommand updates Order by calling SetShippedStatus, by the
        // name its method has in the code (Java's cancel for Cancel).
        var operation = target.SpecializationType == "Operation" ? Reach.Located<MemberNode>(context, target, "member.exists")?.Name ?? target.Name : null;
        var (created, deleted, updated, queried, called, loadedWithOwner, owners) = Act(reach, entity, operation, reached);
        Span? Of(Acts acts) => operation is not null ? acts.Called : context.Kind switch
        {
            "intent.creates" => acts.Created,
            "intent.deletes" => acts.Deleted,
            "intent.updates" => acts.Updated,
            _ => acts.Queried
        };

        // What unmodelled.entityAction reads the code doing, it verifies once modelled: the reading for the model to state types
        // receivers only by what the code states, and may read one this reading misses (a solution a helper declares it
        // returns, changed and then saved).
        var at = Of(new Acts(created, deleted, updated, queried, called, loadedWithOwner, owners))
                 ?? (operation is null ? Of(Act(reach, [entity], null, reached, strict: true)[0]) : null);
        if (at is { } found)
        {
            return ClaimReading.Compared("present", found, true);
        }

        var what = operation is not null ? $"no call of `{entity.Name}.{operation}` is made" : context.Kind switch
        {
            "intent.creates" => $"no `new {entity.Name}(...)`, and no add or insert of one, is made",
            "intent.deletes" => $"no delete or remove of `{entity.Name}` is made",
            "intent.updates" when queried is not null => $"`{entity.Name}` is loaded but never changed",
            "intent.updates" when loadedWithOwner is not null => $"`{entity.Name}` is loaded with its {string.Join(" or ", owners.Select(x => $"`{x}`"))} but never changed",
            "intent.updates" => $"`{entity.Name}` is neither updated nor saved, nor loaded and then changed",
            _ => $"`{entity.Name}` is never read"
        };
        return ClaimReading.Compared("absent", reached[0].Member.At, false,
            $"{Reach.Describe(context, source)} {verb} `{entity.Name}` in the model, but it isn't in the code: {what} in {Reach.Where(reached, own)} or the code's own methods it calls. Remove the {link} if the code is right.");
    }

    /// <summary>What the reached code does to the entity, and where: each action's first place, or null where it doesn't.</summary>
    /// <param name="Owners">The entity's owners in its aggregate, by name.</param>
    internal sealed record Acts(Span? Created, Span? Deleted, Span? Updated, Span? Queried, Span? Called, Span? LoadedWithOwner, IReadOnlyList<string> Owners);

    /// <param name="operation">An operation of the entity the link names as the way it acts, which is then looked for as a call.</param>
    /// <param name="reached">What the source's code reaches (<see cref="Reach.From(ReachContext, IElement, out int)"/>).</param>
    internal static Acts Act(ReachContext context, IElement entity, string? operation, IReadOnlyList<(TypeNode Type, MemberNode Member)> reached) =>
        Act(context, [entity], operation, reached)[0];

    /// <summary>
    /// What the reached code does to each of the entities, in their order, as <see cref="Act(ReachContext, IElement, string?, IReadOnlyList{ValueTuple{TypeNode, MemberNode}})"/>
    /// reads it for one: each reached method is looked up once for all of them, and what it does to each is read once per run.
    /// </summary>
    /// <param name="strict">
    /// Reading what the code does for the model to state (<c>unmodelled.entityAction</c>), not verifying what it states: a
    /// receiver is the entity only where the code types it (a declaration, a parameter, a field, a <c>new</c>, an in-scope
    /// method's declared return, a library method the language knows, a lambda's parameter over a collection so typed), never
    /// by a member name another type shares, nor a property the method's text names without saying whose.
    /// </param>
    internal static IReadOnlyList<Acts> Act(ReachContext context, IReadOnlyList<IElement> entities, string? operation, IReadOnlyList<(TypeNode Type, MemberNode Member)> reached, bool strict = false)
    {
        // The rule asks for the same entities for every element, so their facts are looked up once for the list.
        var memo = MemoOf(context.Code);
        if (!ReferenceEquals(memo.FactsFor.Entities, entities))
        {
            memo.FactsFor = (entities, entities.Select(x => FactsOf(context, x)).ToArray());
        }

        var facts = memo.FactsFor.Facts;
        // What the operation's code saves whole, wherever in it: an add to, or removal from, a navigation no persistence
        // framework maps is saved with an owner of one of those types (conversation.TurnSnapshots.Add(snapshot) in a helper,
        // then SaveConversationSafelyAsync(conversation)).
        var rows = reached.Select(x => RowOf(context.Code, operation, x.Type, x.Member, strict)).ToList();
        var saved = new HashSet<string>(StringComparer.Ordinal);
        for (var r = 0; r < rows.Count; r++)
        {
            saved.UnionWith(rows[r].SavesWhole ??= SavesWholeOf(reached[r].Member));
        }

        // Per entity: created, deleted, updated, queried, changed, called, loaded with its owner, and held by a property named.
        const int Width = 8;
        var first = new Span?[facts.Length * Width];
        for (var r = 0; r < rows.Count; r++)
        {
            // Each action's first place is the first reached method's that has one, so what a method does is read once per
            // entity, however many elements reach it.
            var (type, member) = reached[r];
            var row = rows[r];
            for (var i = 0; i < facts.Length; i++)
            {
                var acts = ActsOf(context.Code, row, facts[i], operation, type, member, strict);
                if (ReferenceEquals(acts, MethodActs.None))
                {
                    continue;
                }

                var at = i * Width;
                first[at] ??= acts.Created ?? (acts.AddedTo is { } added && added.Owners.Any(saved.Contains) ? added.At : null);
                first[at + 1] ??= acts.Deleted ?? (acts.RemovedFrom is { } removed && removed.Owners.Any(saved.Contains) ? removed.At : null);
                first[at + 2] ??= acts.Updated;
                first[at + 3] ??= acts.Queried;
                first[at + 4] ??= acts.Changed;
                first[at + 5] ??= acts.Called;
                first[at + 6] ??= acts.LoadedWithOwner;
                first[at + 7] ??= acts.Holds ? member.At : null;
            }
        }

        var all = new List<Acts>(facts.Length);
        for (var i = 0; i < facts.Length; i++)
        {
            var at = i * Width;
            var (changed, loadedWithOwner) = (first[at + 4], first[at + 6]);
            // A read the calls don't show, as of a cast's local (var root = (IQueryable<CatalogItem>)services.Context.CatalogItems):
            // the method names a property of the code's own that holds the entity, a DbSet<CatalogItem>.
            var queried = first[at + 3] ?? first[at + 7];
            // A load, then a change, writes it back. A save alone changes nothing: the one a handler reaches may be another
            // context's (an integration event log's), and a unit of work commits whatever is tracked. A part's load is its owner's.
            // Read for the model to state, a change is written back only where something tracks the entity or its owner, a
            // persistence framework that maps it or a Repository the Domain designer gives it (a unit of work commits what its
            // repositories loaded), or the operation's code saves one of them whole (model.Save()): a file the code serializes
            // keeps a change to the copy it loaded only when saved, so normalising a loaded copy to compare it updates nothing.
            // A save of what holds it, as a member or a list (config.Files of FileItems, then config.Save()), saves it too, and
            // the code that saves it whole loaded it with what it saves.
            var located = facts[i].Located;
            var savedWhole = strict && located is not null
                             && (saved.Contains(facts[i].Name) || saved.Contains(located.Name) || facts[i].Owners.Any(x => saved.Contains(x.Name))
                                 || saved.Any(name => context.Code.TypesNamed(name).Any(holder => context.Code.MembersOf(holder)
                                     .Any(m => m.Kind is "property" or "field" && m.Type is { } held && Reach.Over(held, t => t.Name == located.Name)))));
            var stored = !strict || located is null || savedWhole || context.Code.Tracked.Contains(located)
                         || facts[i].Repositories.Count > 0 || facts[i].Owners.Any(x => x.Repositories.Count > 0)
                         || context.Code.Tracked.Any(x => facts[i].Owners.Any(o => o.Name == x.Name));
            var updated = first[at + 2] ?? (stored && (queried is not null || loadedWithOwner is not null || savedWhole) ? changed : null);
            all.Add(new Acts(first[at], first[at + 1], updated, queried, first[at + 5], loadedWithOwner, facts[i].Owners.Select(x => x.Name).ToList()));
        }

        return all;
    }

    private enum Touch
    {
        None,
        Given,
        Accessed
    }

    /// <summary>
    /// What a reading needs of the entity, whichever element's code it reads: the type its <c>type.exists</c> located, its
    /// modelled repositories, its parts by name, and its owners with their repositories (<see cref="Aggregate"/>).
    /// </summary>
    /// <param name="Ordinal">The entity's place in the run's memo: its slot in each reached method's row (<see cref="Row"/>).</param>
    /// <param name="Name">The entity's name, read once.</param>
    /// <param name="Names">
    /// The names of the types a method must name to act on the entity (<see cref="Mentions"/>): the entity's, its located
    /// type's, its owners', and their repositories' and those repositories' bases'.
    /// </param>
    /// <param name="Methods">The names of the located type's methods, its bases' included, which an untyped receiver's call may be (<see cref="OwnMethod"/>).</param>
    /// <param name="Fields">The names of its properties and fields, which an untyped receiver's assignment may set (<see cref="OwnMember"/>).</param>
    private sealed record EntityFacts(
        IElement Entity,
        int Ordinal,
        string Name,
        TypeNode? Located,
        IReadOnlyList<TypeNode> Repositories,
        IReadOnlySet<string> Parts,
        IReadOnlyList<(string Name, IReadOnlyList<TypeNode> Repositories)> Owners,
        IReadOnlySet<string> Names,
        IReadOnlySet<string> Methods,
        IReadOnlySet<string> Fields);

    /// <summary>
    /// The first place in one method's code where it creates, deletes, updates, queries, changes or calls the entity, and whether
    /// it names a property of the code's own that holds it (<see cref="HeldNames"/>).
    /// </summary>
    /// <param name="AddedTo">A new one added to, or set on, a navigation no persistence framework maps, created if the operation saves its owner whole.</param>
    /// <param name="RemovedFrom">One removed from such a navigation, deleted if the operation saves its owner whole.</param>
    private sealed record MethodActs(Span? Created, Span? Deleted, Span? Updated, Span? Queried, Span? Changed, Span? Called, Span? LoadedWithOwner, bool Holds,
        Pending? AddedTo = null, Pending? RemovedFrom = null)
    {
        public static readonly MethodActs None = new(null, null, null, null, null, null, null, false);
    }

    /// <summary>
    /// What one run's readings worked out, kept on the graph for the claims and rules after: each entity's facts, and what each
    /// reached method does to each entity. A method a hundred operations reach is read once per entity, not a hundred times,
    /// by the Entity Action claims and <c>unmodelled.entityAction</c> alike. The graph drops it when the run ends, since it
    /// depends on the model.
    /// </summary>
    private sealed class Memo
    {
        public Dictionary<IElement, EntityFacts> Facts { get; } = new(ReferenceEqualityComparer.Instance);

        public Dictionary<(MemberNode Member, TypeNode Type, string? Operation), Row> Rows { get; } = new(SameNodes.Instance);

        /// <summary>The rows of the strict reading, what the code does for the model to state (<see cref="Act(ReachContext, IReadOnlyList{IElement}, string?, IReadOnlyList{ValueTuple{TypeNode, MemberNode}}, bool)"/>).</summary>
        public Dictionary<(MemberNode Member, TypeNode Type, string? Operation), Row> StrictRows { get; } = new(SameNodes.Instance);

        /// <summary>The last list of entities read, with their facts in its order.</summary>
        public (IReadOnlyList<IElement>? Entities, EntityFacts[] Facts) FactsFor { get; set; } = (null, []);

        /// <summary>The types the Domain designer's Repositories locate, of any entity or none: the code's data access.</summary>
        public HashSet<TypeNode>? Stores { get; set; }

        /// <summary>Each entity's located Repositories, by the entity's id, read from the model once per run rather than once per entity.</summary>
        public Dictionary<string, List<TypeNode>>? RepositoriesOf { get; set; }

        /// <summary>The types the entities read so far locate: a type one of them locates is that entity, never another of its name.</summary>
        public HashSet<TypeNode> EntityTypes { get; } = new(ReferenceEqualityComparer.Instance);
    }

    /// <summary>What one reached method does to each entity, in the slot of its <see cref="EntityFacts.Ordinal"/>, null until read.</summary>
    private sealed class Row(int entities)
    {
        public MethodActs?[] Slots = new MethodActs?[Math.Max(8, entities)];

        /// <summary>What the method names that an entity can be read from, worked out the first time an entity is read.</summary>
        public Mentions? Mentions;

        /// <summary>The types the method saves whole (<see cref="SavesWholeOf"/>), worked out the first time an operation's code is read.</summary>
        public IReadOnlySet<string>? SavesWhole;
    }

    /// <summary>
    /// What one method names that a reading of it for an entity looks at (<see cref="Scan"/>), worked out once for every entity:
    /// the types it names (what it creates, the types its calls are given and made on and the type arguments those bases give,
    /// what its arguments are and carry, and their resolved names), the names its untyped receivers' calls and assignments use,
    /// and the members its receivers go through. A method that names none of an entity's (<see cref="EntityFacts"/>) does
    /// nothing to it, so it isn't scanned for it: of a large codebase's methods, each names few of its Domain classes.
    /// </summary>
    private sealed class Mentions
    {
        public HashSet<string> Types { get; } = new(StringComparer.Ordinal);

        /// <summary>The names of the calls made on a receiver the code doesn't type.</summary>
        public HashSet<string> UntypedCalls { get; } = new(StringComparer.Ordinal);

        /// <summary>The members its assignments set on a receiver the code doesn't fully type.</summary>
        public HashSet<string> UntypedSets { get; } = new(StringComparer.Ordinal);

        /// <summary>The second name of each two-part receiver (<c>Payment</c> of <c>order.Payment</c>), a part's holder (<see cref="ThroughPart"/>).</summary>
        public HashSet<string> Through { get; } = new(StringComparer.Ordinal);

        public bool Names(EntityFacts facts) =>
            facts.Names.Overlaps(Types) || facts.Methods.Overlaps(UntypedCalls) || facts.Fields.Overlaps(UntypedSets) || facts.Parts.Count > 0 && facts.Fields.Overlaps(Through);
    }

    /// <summary>Compares the nodes by reference, as the graph's nodes are compared, and the operation by its name.</summary>
    private sealed class SameNodes : IEqualityComparer<(MemberNode Member, TypeNode Type, string? Operation)>
    {
        public static readonly SameNodes Instance = new();

        public bool Equals((MemberNode Member, TypeNode Type, string? Operation) x, (MemberNode Member, TypeNode Type, string? Operation) y) =>
            ReferenceEquals(x.Member, y.Member) && ReferenceEquals(x.Type, y.Type) && string.Equals(x.Operation, y.Operation, StringComparison.Ordinal);

        public int GetHashCode((MemberNode Member, TypeNode Type, string? Operation) key) =>
            HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.Member), System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.Type),
                key.Operation is null ? 0 : StringComparer.Ordinal.GetHashCode(key.Operation));
    }

    private static Memo MemoOf(CodeGraph code)
    {
        if (code.Get<Memo>() is not { } memo)
        {
            code.Set(memo = new Memo());
        }

        return memo;
    }

    private static EntityFacts FactsOf(ReachContext context, IElement entity)
    {
        var memo = MemoOf(context.Code);
        if (memo.RepositoriesOf is null)
        {
            memo.RepositoriesOf = new Dictionary<string, List<TypeNode>>(StringComparer.Ordinal);
            memo.Stores = [];
            foreach (var repository in context.Model.Elements("Domain", "Repository"))
            {
                if (context.LocatedOf(repository, "type.exists", "Domain") is not TypeNode located)
                {
                    continue;
                }

                memo.Stores.Add(located);
                if (repository.TypeReference.Target()?.Id is { } of)
                {
                    (memo.RepositoriesOf.TryGetValue(of, out var list) ? list : memo.RepositoriesOf[of] = []).Add(located);
                }
            }
        }

        if (!memo.Facts.TryGetValue(entity, out var facts))
        {
            var located = Reach.Located<TypeNode>(context, entity, "type.exists");
            var repositories = Repositories(context, entity);
            var owners = Aggregate(entity, towardsParts: false).Select(x => (x.Name, Repositories: Repositories(context, x))).ToList();
            var names = new HashSet<string>(StringComparer.Ordinal) { entity.Name };
            if (located is not null)
            {
                names.Add(located.Name);
                memo.EntityTypes.Add(located);
            }

            foreach (var repository in repositories.Concat(owners.SelectMany(x => x.Repositories)))
            {
                names.UnionWith(new[] { repository }.Concat(context.Code.Bases(repository)).Select(x => x.Name));
            }

            names.UnionWith(owners.Select(x => x.Name));
            var members = located is null ? [] : new[] { located }.Concat(context.Code.Bases(located)).SelectMany(x => x.Members).ToList();
            memo.Facts[entity] = facts = new EntityFacts(
                entity,
                memo.Facts.Count,
                entity.Name,
                located,
                repositories,
                Aggregate(entity, towardsParts: true).Select(x => x.Name).ToHashSet(StringComparer.Ordinal),
                owners,
                names,
                members.Where(x => x.Kind == "method").Select(x => x.Name).ToHashSet(StringComparer.Ordinal),
                members.Where(x => x.Kind is "property" or "field").Select(x => x.Name).ToHashSet(StringComparer.Ordinal));
        }

        return facts;
    }

    /// <summary>The row of what one reached method, of its type, does to each entity, for the operation looked for: all a scan reads but the entity.</summary>
    private static Row RowOf(CodeGraph code, string? operation, TypeNode type, MemberNode member, bool strict)
    {
        var memo = MemoOf(code);
        var rows = strict ? memo.StrictRows : memo.Rows;
        var key = (member, type, operation);
        if (!rows.TryGetValue(key, out var row))
        {
            rows[key] = row = new Row(memo.Facts.Count);
        }

        return row;
    }

    /// <summary>What one method of the reached code does to the entity (<see cref="Scan"/>), read once per run.</summary>
    private static MethodActs ActsOf(CodeGraph code, Row row, EntityFacts facts, string? operation, TypeNode type, MemberNode member, bool strict)
    {
        if (facts.Ordinal >= row.Slots.Length)
        {
            Array.Resize(ref row.Slots, Math.Max(row.Slots.Length * 2, facts.Ordinal + 1));
        }

        // A link to an operation looks for its call by name, which no entity's names cover, so that reading scans.
        return row.Slots[facts.Ordinal] ??= operation is null && !(row.Mentions ??= MentionsOf(code, type, member)).Names(facts)
            ? MethodActs.None
            : Scan(code, facts, operation, type, member, strict);
    }

    private static readonly System.Text.RegularExpressions.Regex Identifier = new(@"[A-Za-z_]\w*");

    /// <summary>
    /// What the method names, as <see cref="Scan"/> reads it for an entity, gathered for every entity at once: each name a
    /// test of it compares with an entity's (<see cref="Mentions"/>). It must name all a scan can act on, so it errs wide.
    /// </summary>
    private static Mentions MentionsOf(CodeGraph code, TypeNode type, MemberNode member)
    {
        var mentions = new Mentions();
        var types = mentions.Types;

        // A type, its arguments at any depth, and what each resolves to, as an entity test resolves it.
        void Type(TypeRefNode? reference)
        {
            if (reference is null)
            {
                return;
            }

            types.Add(reference.Name);
            if (code.TypeFor(reference, type) is { } resolved)
            {
                types.Add(resolved.Name);
            }

            foreach (var argument in reference.Arguments)
            {
                Type(argument);
            }
        }

        // What a call is made on: the type, and the type arguments its bases give (a repository whose base names the entity).
        void Receiver(TypeRefNode receiver)
        {
            Type(receiver);
            if (code.TypeFor(receiver, type) is { } resolved)
            {
                foreach (var each in new[] { resolved }.Concat(code.Bases(resolved)))
                {
                    types.Add(each.Name);
                    foreach (var argument in each.BaseTypes.SelectMany(x => x.Arguments))
                    {
                        Type(argument);
                    }
                }
            }
        }

        // What a value is or carries (Reach.Carries), down to the same depth, and the names its text holds (Find<Order>(...)).
        void Value(ValueNode value, int depth)
        {
            foreach (var creation in value.Creations)
            {
                Type(creation.Type);
            }

            Type(value.Parameter?.Type);
            foreach (var each in value.Types)
            {
                Type(each);
            }

            foreach (System.Text.RegularExpressions.Match name in Identifier.Matches(value.Text))
            {
                types.Add(name.Value);
            }

            if (depth < 3)
            {
                foreach (var given in value.Given)
                {
                    Value(given, depth + 1);
                }
            }
        }

        foreach (var creation in member.Creations)
        {
            Type(creation.Type);
        }

        foreach (var call in WithLambdas(member.Calls))
        {
            foreach (var argument in call.TypeArguments)
            {
                Type(argument);
            }

            if (call.ReceiverType is { } receiver)
            {
                Receiver(receiver);
            }
            else if (call.Receiver is not null)
            {
                mentions.UntypedCalls.Add(call.Name);
            }

            if (call.Receiver?.Split('.') is { Length: > 1 } chain)
            {
                mentions.Through.Add(chain[1].TrimEnd('?'));
                if (MembersNamed(code).TryGetValue(chain[^1], out var held))
                {
                    foreach (var each in held)
                    {
                        Receiver(each);
                    }
                }
            }

            if (call.On is { ReceiverType: null } on && MethodsNamed(code).TryGetValue((on.Name, on.Arguments.Count), out var returns))
            {
                foreach (var each in returns)
                {
                    Receiver(each);
                }
            }

            foreach (var argument in call.Arguments)
            {
                Value(argument, 0);
            }
        }

        foreach (var assignment in member.Body?.Assignments ?? [])
        {
            if (assignment.Receiver is not { } receiver)
            {
                continue;
            }

            foreach (var each in receiver.Types)
            {
                Type(each);
            }

            if (!receiver.IsKnown)
            {
                mentions.UntypedSets.Add(assignment.Target[(assignment.Target.LastIndexOf('.') + 1)..]);
            }

            if (receiver.Text.Split('.') is { Length: 2 } path)
            {
                mentions.Through.Add(path[1].TrimEnd('?'));
            }
        }

        // What it reads through paths the code types (board.Items of a Board parameter, a List<Item>): what each holds.
        foreach (var read in member.Body?.Reads ?? [])
        {
            foreach (var each in read.Types)
            {
                Type(each);
            }
        }

        types.UnionWith(HeldNames(code, member));
        return mentions;
    }

    /// <summary>Where one method of the reached code, of <paramref name="type"/>, first creates, deletes, updates, queries, changes or calls the entity.</summary>
    private static MethodActs Scan(CodeGraph code, EntityFacts facts, string? operation, TypeNode type, MemberNode member, bool strict)
    {
        var (name, located, repositories, parts, owners) = (facts.Name, facts.Located, facts.Repositories, facts.Parts, facts.Owners);
        Span? created = null, deleted = null, updated = null, queried = null, changed = null, called = null, loadedWithOwner = null;
        Pending? addedTo = null, removedFrom = null;

        // By name: a DbSet<Order> read from a caller resolves Order in the caller's namespace, which may hold a query's own
        // Order. Read for the model to state, a type another Domain class locates is that class, never this one of its name:
        // OutputConfig.FileItem isn't LegacyCorrelations.FileItem.
        var others = strict ? MemoOf(code).EntityTypes : null;
        bool IsEntity(TypeRefNode reference)
        {
            // Read for the model to state, an array of the entity is a collection of it, not the entity: package.Elements.Where(...)
            // reads the elements, it isn't a method of one.
            if (strict && reference.IsArray)
            {
                return false;
            }

            if (reference.Name == name)
            {
                return others is null || code.TypeFor(reference, type) is not { } named || named == located || !others.Contains(named);
            }

            return code.TypeFor(reference, type) is { } resolved && (resolved == located || resolved.Name == name && (others is null || !others.Contains(resolved)));
        }

        // Read for the model to state, a path through a part is the entity's only where the code doesn't type the path's root as
        // another type: moduleConfiguration.Dependencies is a ModuleConfiguration's, though a PackageInteroperability, a part of
        // it, also holds Dependencies. The root is typed by what the method does with it, a call or an assignment made on it.
        bool RootIsAnother(string? path)
        {
            if (!strict || path?.Split('.') is not { Length: > 1 } chain)
            {
                return false;
            }

            var root = chain[0].TrimEnd('?', '!');
            var types = WithLambdas(member.Calls).Where(x => x.Receiver == root && x.ReceiverType is not null).Select(x => x.ReceiverType!)
                .Concat((member.Body?.Assignments ?? []).Where(x => x.Receiver is { IsKnown: true } typed && typed.Text == root).SelectMany(x => x.Receiver!.Types))
                .ToList();
            return types.Count > 0 && !types.Any(x => IsEntity(x) || located is not null && code.TypeFor(x, type) is { } held && code.Bases(held).Contains(located));
        }

        // What the method creates of the entity, of its own code (not a factory's it calls), where it is handed to data access:
        // the create is that creation, as the claims and findings name it (new Order(...), then orders.save(order)).
        Span? CreatedIn(CallNode call) => call.Arguments.SelectMany(x => Handed(code, type, x))
            .FirstOrDefault(x => IsEntity(x.Type) && x.At.File == member.At.File && member.At.Contains(x.At))?.At;

        // An object made with new only exists in memory, until data access is handed it or a framework that tracks its owner
        // inserts it with the owner (user decision, 2026-12-11).
        foreach (var call in WithLambdas(member.Calls))
        {
            if (call.Name == operation && (call.ReceiverType is null || IsEntity(call.ReceiverType)))
            {
                called ??= call.At;
            }

            var words = Reach.Words(call.Name);
            // Read for the model to state, a try names what it tries: TryGetDesigner gets, TryLoadPackage loads.
            if (strict && words is ["try", _, ..])
            {
                words = words.Skip(1).ToList();
            }

            var touch = Accessing(code, call, type, IsEntity, name, repositories, strict);
            if (strict && touch != Touch.None && !IsDataAccess(code, type, member, call, touch, IsEntity))
            {
                touch = Touch.None;
            }
            var adds = words.Any(x => CreateVerbs.Contains(x) && x != "create" || CollectionAdds.Contains(x));
            var removes = words.Any(x => DeleteVerbs.Contains(x) || CollectionRemoves.Contains(x));
            var writes = adds || removes || words.Any(x => CreateVerbs.Contains(x) || UpdateVerbs.Contains(x));
            var inMemory = touch == Touch.None || !writes ? null : InMemory(code, call, IsEntity);

            // A part is loaded with its owner: any access of the owner's but a delete or a create of it.
            if (loadedWithOwner is null && !words.Any(x => DeleteVerbs.Contains(x) || CreateVerbs.Contains(x))
                && owners.Any(owner => Accessing(code, call, type,
                    reference => reference.Name == owner.Name || code.TypeFor(reference, type)?.Name == owner.Name, owner.Name, owner.Repositories, strict) == Touch.Accessed))
            {
                loadedWithOwner = call.At;
            }

            if (inMemory is { } cascade)
            {
                // A list or dictionary of the entity's in memory isn't data access: adding to one creates nothing, and removing
                // from one deletes nothing. A navigation the persistence framework saves through is, as far as it cascades:
                // EF Core inserts a new child added to a loaded order's lines (order.Lines.Add(new OrderLine(...))) and deletes
                // one removed when it is owned or required; JPA only where the relationship cascades or removes orphans.
                if (removes && cascade.HasFlag(Cascade.DeletesOrphans))
                {
                    deleted ??= call.At;
                }
                else if (adds && cascade.HasFlag(Cascade.Inserts))
                {
                    created ??= CreatedIn(call) ?? call.At;
                }
                // A navigation no persistence framework maps (deviationsLog.CustomFiles) holds what its owner is saved with:
                // pending until the operation's code saves an owner of the type whole (deviationsLog.Save()), which Act settles.
                else if ((adds || removes) && NavigationKey(call) is { } navigation && !IsNavigation(code, navigation)
                         && Holders(code, navigation, IsEntity) is { Count: > 0 } holders)
                {
                    // The method saving the very local the navigation is reached from settles it, whether or not the code types
                    // the local (var deviationsLog = application?.TryLoadDeviationsLog(); ... deviationsLog.Save()).
                    var saved = RootLocal(call.On?.Receiver ?? call.Receiver) is { } root && SavesLocal(member, root);
                    var names = holders.Select(x => x.Name).ToList();
                    if (removes)
                    {
                        if (saved)
                        {
                            deleted ??= call.At;
                        }
                        else
                        {
                            removedFrom ??= new Pending(names, call.At);
                        }
                    }
                    else if (saved)
                    {
                        created ??= CreatedIn(call) ?? call.At;
                    }
                    else
                    {
                        addedTo ??= new Pending(names, CreatedIn(call) ?? call.At);
                    }
                }
            }
            // A setter is an assignment (Java's order.setShippingAddress(new Address(...))): what it is given is inserted only
            // through a navigation the persistence framework inserts through, as order.ShippingAddress = ... is; an object
            // only in memory stores nothing, and a reference it is given is only referred to (order.setBuyer(buyer) changes
            // the order).
            else if (touch == Touch.Given && call.Arguments.Count == 1 && call.Receiver is not null && SetterOf(code, call.Name) is { } field
                     && (!strict || call.ReceiverType is not null))
            {
                if (created is null
                    && (call.ReceiverType is { } receiverType && code.TypeFor(receiverType, type) is { } held
                        ? CascadeOf(code, held, field, [field]).HasFlag(Cascade.Inserts)
                        : Through(code, field, IsEntity).HasFlag(Cascade.Inserts)))
                {
                    created = CreatedIn(call);
                }
                else if (created is null && addedTo is null && !IsNavigation(code, field) && CreatedIn(call) is { } made)
                {
                    var names = call.ReceiverType is { } owner ? [owner.Name] : Holders(code, field, IsEntity).Select(x => x.Name).ToList();
                    addedTo = names.Count > 0 ? new Pending(names, made) : null;
                }
            }
            // Only data access names the entity by what it is made on; a call that is only given one, such as a
            // mapper's or a logger's, counts when it adds, changes or removes it: Insert(order), BulkInsert(orders).
            else if (touch == Touch.Accessed || touch == Touch.Given && words.Any(x => DeleteVerbs.Contains(x) || CreateVerbs.Contains(x) && x != "create" || UpdateVerbs.Contains(x)))
            {
                // Read for the model to state, a call whose name starts by reading (a cache's GetOrAdd, a find-or-create) reads
                // what it returns, rather than writing it.
                if (strict && Reads(words))
                {
                    queried ??= call.At;
                }
                else if (words.Any(DeleteVerbs.Contains))
                {
                    deleted ??= call.At;
                }
                else if (words.Any(CreateVerbs.Contains))
                {
                    created ??= CreatedIn(call) ?? call.At;
                }
                else if (words.Any(UpdateVerbs.Contains))
                {
                    // Saving what the method has just made creates it: JPA's orders.save(order) after new Order(...).
                    if (CreatedIn(call) is { } made)
                    {
                        created ??= made;
                    }
                    else
                    {
                        updated ??= call.At;
                    }
                }
                else
                {
                    queried ??= call.At;
                }
            }
            // Read for the model to state, only the entity's own method (its type's, or a base's) is one: an extension or a
            // library's method made on it (package.MapToDto()) is someone else's code, which the walk reads where it is the code's.
            else if (!Reads(words)
                     && (call.ReceiverType is { } receiver
                         ? IsEntity(receiver) && (!strict || facts.Methods.Contains(call.Name))
                         : !strict && call.Receiver is not null && OwnMethod(code, located, call)))
            {
                // A method of the entity itself changes it: order.Cancel(). Made on what the code doesn't type, a load's
                // result (var customer = customers.findById(id).orElseThrow()) or a lambda's parameter (s -> s.receive(n)),
                // it is the entity's when it can only be one of the entity's own methods. One the method makes that stores
                // itself is created (an active record's configuration.Save(path) after new ModuleConfiguration { ... }).
                if (call.ReceiverType is not null && words.Any(StoreVerbs.Contains) && call.Receiver is { } local
                    && MadeAs(code, type, member, local, IsEntity) is { } made)
                {
                    created ??= made;
                }
                else
                {
                    changed ??= call.At;
                }
            }
            else if ((!strict || call.ReceiverType is not null)
                     && ThroughPart(code, located, parts, call.Receiver, call.ReceiverType is null ? null : [call.ReceiverType]) is { } part
                     && (part.Collection ? words.Any(CollectionChanges.Contains) : !Reads(words))
                     && !RootIsAnother(call.Receiver))
            {
                // A change made through the entity to a part it owns changes the aggregate: order.Payment.Fail(), or
                // order.OrderItems.Remove(item) on the collection of its items.
                changed ??= call.At;
            }
            else if (created is null && (adds || words.Any(StoreVerbs.Contains) || !removes && !Reads(words) && OnRepository(code, call, type))
                     && (InMemory(code, call, IsEntity) is { } through
                         ? adds && through.HasFlag(Cascade.Inserts)
                         : words.Any(x => x == "add" || StoreVerbs.Contains(x)) || !removes && !Reads(words) && OnRepository(code, call, type))
                     && CreatedIn(call) is { } held)
            {
                // A new one built into what is added or saved is stored with it: the next actions each status holds in
                // store.SaveProjectAsync(statuses). Only a new one: what the code loaded and wraps is only referred to
                // (Add(new AuditEntry(order))). Only a store: settings built into what an installer's UpdateModules(...) is
                // given are its instructions, not what it stores. A Repository the Domain designer models is the code's data
                // access whatever its method is named, so new objects it is handed are stored unless it reads or removes
                // (store.ApplyPullRequestsAsync(pullRequests)).
                created = held;
            }
        }

        // Setting the entity's properties changes it, with nothing else to call: EF Core writes a tracked entity's
        // changes back when the unit of work commits (order.Status = command.Status). Set on what the code doesn't type, a
        // load's result or a loop's item, it is the entity's when only the entity has a property or field of the name. Set on
        // a part reached through the entity (order.Payment.Status = ...), it changes the aggregate.
        foreach (var assignment in member.Body?.Assignments ?? [])
        {
            if (assignment.Receiver is { } receiver
                && (receiver.Types.Any(IsEntity) || !strict && !receiver.IsKnown && OwnMember(code, located, assignment.Target[(assignment.Target.LastIndexOf('.') + 1)..])
                    || (!strict || receiver.IsKnown) && ThroughPart(code, located, parts, receiver.Text, receiver.IsKnown ? receiver.Types : null) is { Collection: false }
                    && !RootIsAnother(receiver.Text)))
            {
                changed ??= assignment.At;
            }

            // A new one set on a navigation the persistence framework inserts through is inserted with its owner:
            // order.ShippingAddress = new Address(...) on a loaded EF Core order. Set on what the code doesn't type, every type
            // with a member of the name must insert through it.
            var set = assignment.Target[(assignment.Target.LastIndexOf('.') + 1)..];
            if (strict && assignment.Receiver is { IsKnown: false })
            {
                continue;
            }

            if (created is null && assignment.Receiver is { } owner
                && (owner.IsKnown
                    ? owner.Types.Any(x => code.TypeFor(x, type) is { } held && CascadeOf(code, held, set, [set]).HasFlag(Cascade.Inserts))
                    : Through(code, set, IsEntity).HasFlag(Cascade.Inserts)))
            {
                created = Handed(code, type, assignment.Value).FirstOrDefault(x => IsEntity(x.Type) && member.At.Contains(x.At))?.At;
            }
            // Set on a navigation no persistence framework maps, it is saved with its owner when the operation saves the owner
            // whole (persistable.Entries = ...; persistable.Save()), which Act settles.
            else if (created is null && addedTo is null && assignment.Receiver is { } unmapped && !IsNavigation(code, set)
                     && Handed(code, type, assignment.Value).FirstOrDefault(x => IsEntity(x.Type) && member.At.Contains(x.At)) is { } made)
            {
                var setOn = unmapped.IsKnown ? unmapped.Types.Select(x => x.Name).ToList() : Holders(code, set, IsEntity).Select(x => x.Name).ToList();
                addedTo = setOn.Count > 0 ? new Pending(setOn, made.At) : null;
            }
        }

        // A property holding the entity the method reads: read for the model to state, only a value the code types as holding
        // it (services.Context.CatalogItems, a DbSet<CatalogItem> through its declared types), never a name the text accesses,
        // which may be a namespace's or a static class's (System.IO.Path).
        var holds = strict
            ? (member.Body?.Reads ?? []).Any(x => x.Types.Any(t => t.Arguments.Any(a => Reach.Over(a, IsEntity))) && !GivenToTheMethod(code, type, member, x.Text, IsEntity, inMemory: x.Types.All(InMemoryList)))
            : HeldNames(code, member).Contains(name);
        return (created ?? deleted ?? updated ?? queried ?? changed ?? called ?? loadedWithOwner) is null && !holds && addedTo is null && removedFrom is null
            ? MethodActs.None
            : new MethodActs(created, deleted, updated, queried, changed, called, loadedWithOwner, holds, addedTo, removedFrom);
    }

    /// <summary>
    /// Read for the model to state, whether a call that names the entity (<see cref="Touches"/>) is data access, as only what
    /// the code states says so. What the method is given isn't: a collection of the entity it is handed
    /// (<c>ToDtos(IEnumerable&lt;Package&gt; packages)</c>), or a member of an entity it is handed (<c>designer.PackageReferences</c>).
    /// Nor is a library type's own static call (<c>Array.Empty&lt;Package&gt;()</c>). A call that is only given one isn't
    /// data access by its name where the walk reads what it does, the code's own method (<c>cache.Set(path, application)</c>,
    /// <c>index.UpdatePackageIndex(package)</c>) unless the Domain designer locates its type, nor where the code doesn't type
    /// what it is made on (<c>children.Add(element)</c> on an <c>out var</c>).
    /// </summary>
    private static bool IsDataAccess(CodeGraph code, TypeNode type, MemberNode member, CallNode call, Touch touch, Func<TypeRefNode, bool> isEntity)
    {
        var memo = MemoOf(code);
        var receiver = ReceiverTypeOf(code, call, isEntity, strict: true);
        if (touch == Touch.Accessed)
        {
            // A write to a list is left to what saves through it (InMemory): an add to a navigation EF Core maps creates.
            var reads = !Reach.Words(call.Name).Any(x => CreateVerbs.Contains(x) || UpdateVerbs.Contains(x) || DeleteVerbs.Contains(x) || CollectionChanges.Contains(x));
            if (GivenToTheMethod(code, type, member, call.Receiver, isEntity, inMemory: reads && receiver is not null && InMemoryList(receiver)))
            {
                return false;
            }

            return receiver is not null || call.Receiver is null || code.TypesNamed(call.Receiver).Count > 0
                   || !call.TypeArguments.Any(x => Reach.Over(x, isEntity));
        }

        if (call.Target is { Member.Body: not null } own && !memo.EntityTypes.Contains(own.Type) && memo.Stores?.Contains(own.Type) != true)
        {
            return false;
        }

        return receiver is not null || call.Receiver is null && call.On is null;
    }

    /// <summary>
    /// A list, set, array or other collection its language holds in memory (<c>List&lt;Element&gt;</c>, <c>IEnumerable&lt;Element&gt;</c>),
    /// which a method reads off what it is handed without data access (<see cref="GivenToTheMethod"/>). A query
    /// (<c>IQueryable&lt;T&gt;</c>) is data access, as a <c>DbSet&lt;T&gt;</c> or a repository is.
    /// </summary>
    private static bool InMemoryList(TypeRefNode type) => IsCollectionForm(type) && type.Name != "IQueryable";

    /// <summary>
    /// What the call is made on is what the method was handed: one of its parameters, typed as the entity or a collection of it,
    /// a member of a parameter typed as a Domain class (<c>designer.PackageReferences</c>), a list read off any parameter
    /// (<paramref name="inMemory"/>: an event's <c>@event.UnassignedTemplateOutputs</c>, where a context's <c>context.Orders</c>
    /// is data access), or the same through a loop over one (<c>foreach (var e in elements) Walk(e.ChildElements)</c>). A
    /// value the class holds isn't handed to the method, so reading it is read for the model to state.
    /// </summary>
    private static bool GivenToTheMethod(CodeGraph code, TypeNode type, MemberNode member, string? receiver, Func<TypeRefNode, bool> isEntity, bool inMemory = false, int depth = 0)
    {
        if (receiver is null || depth > 4)
        {
            return false;
        }

        var root = receiver.Split('.', '?', '[', '(', '!')[0];
        if (member.Parameters.FirstOrDefault(x => x.Name == root)?.Type is not { } declared)
        {
            // A loop's variable is each item of what it loops over, so it is handed to the method when that is.
            return (member.Body?.Loops ?? []).FirstOrDefault(x => x.Item == root) is { Items: { } items } && GivenToTheMethod(code, type, member, items, isEntity, inMemory: true, depth + 1);
        }

        return inMemory || (receiver == root
            ? Reach.Over(declared, isEntity) || declared.IsArray && isEntity(new TypeRefNode { Text = declared.Name, Name = declared.Name, QualifiedName = declared.QualifiedName })
            : code.TypeFor(declared, type) is { } held && MemoOf(code).EntityTypes.Contains(held));
    }

    /// <summary>
    /// The call is made on a type a Domain designer Repository locates, its own or one it implements or derives from: the
    /// code's data access, as the walk treats it (it doesn't enter a repository's code).
    /// </summary>
    private static bool OnRepository(CodeGraph code, CallNode call, TypeNode from) =>
        MemoOf(code).Stores is { Count: > 0 } stores && call.ReceiverType is { } receiver && code.TypeFor(receiver, from) is { } on
        && (stores.Contains(on) || code.Bases(on).Any(stores.Contains) || stores.Any(x => code.Bases(x).Contains(on)));

    /// <summary>
    /// An add to, or removal from, a navigation no persistence framework maps (<see cref="CodeGraph.Cascades"/>), where, and the
    /// types of the code whose navigation it can be: saved when the operation's code saves one of those whole (<see cref="Act(ReachContext, IReadOnlyList{IElement}, string?, IReadOnlyList{ValueTuple{TypeNode, MemberNode}})"/>).
    /// </summary>
    private sealed record Pending(IReadOnlyList<string> Owners, Span At);

    /// <summary>The local a receiver starts from: <c>deviationsLog</c> for <c>deviationsLog.CustomFiles</c>; null for <c>this</c>, a call's result or a field path.</summary>
    private static string? RootLocal(string? receiver) =>
        receiver?.Split('.') is [var first, ..] && first.TrimEnd('?', '!') is { Length: > 0 } local and not ("this" or "self")
        && local.All(x => char.IsLetterOrDigit(x) || x == '_') ? local : null;

    /// <summary>The method saves what a local holds whole: the local saves itself (<c>deviationsLog.Save()</c>), or a save is handed it (<c>store.SaveAsync(log)</c>).</summary>
    private static bool SavesLocal(MemberNode member, string local) =>
        WithLambdas(member.Calls).Any(x => Reach.Words(x.Name).Any(StoreVerbs.Contains)
                                          && (x.Receiver?.TrimEnd('?', '!') == local || x.Arguments.Any(a => a.Text.TrimEnd('!') == local)));

    /// <summary>
    /// The types a method saves whole, by name: what saves itself (<c>deviationsLog.Save()</c>, an object writing its own file)
    /// and what it hands to a save (<c>SaveConversationSafelyAsync(conversation)</c>, <c>store.SaveAsync(log)</c>). What is
    /// written is what the object holds then, so a new one added to a navigation of it is created, and one removed deleted,
    /// wherever in the operation's code that is done.
    /// </summary>
    private static IReadOnlySet<string> SavesWholeOf(MemberNode member)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var call in WithLambdas(member.Calls).Where(x => Reach.Words(x.Name).Any(StoreVerbs.Contains)))
        {
            if (call.ReceiverType is { } receiver)
            {
                names.Add(receiver.Name);
            }

            foreach (var argument in call.Arguments)
            {
                foreach (var given in argument.Given.Prepend(argument))
                {
                    names.UnionWith(given.Types.Select(x => x.Name));
                    names.UnionWith(given.Creations.Select(x => x.Type.Name));
                    if (given.Parameter?.Type is { } parameter)
                    {
                        names.Add(parameter.Name);
                    }
                }
            }
        }

        return names;
    }

    /// <summary>A call's name read as a read of what it is made on: <c>GetTotal()</c>, <c>IsPaid()</c>, <c>ToDto()</c>.</summary>
    private static bool Reads(IReadOnlyList<string> words) => words.FirstOrDefault() is "get" or "is" or "has" or "to" or "equals" or "find";

    /// <summary>
    /// How the call names the entity (<see cref="Touches"/>), its modelled repository included: the entity's repository as the
    /// model has it, or an interface the code gives it (IAccountRepository), accesses the entity whatever its methods are
    /// given: <c>_accountRepository.Delete(account.AccountId)</c>.
    /// </summary>
    private static Touch Accessing(CodeGraph code, CallNode call, TypeNode from, Func<TypeRefNode, bool> isEntity, string entity, IReadOnlyList<TypeNode> repositories, bool strict)
    {
        var touch = Touches(code, call, from, isEntity, entity, strict);
        if (touch == Touch.None && repositories.Count > 0 && call.ReceiverType is { } held && code.TypeFor(held, from) is { } repository
            && repositories.Any(x => x == repository || code.Bases(x).Contains(repository)))
        {
            return Touch.Accessed;
        }

        return touch;
    }

    /// <summary>
    /// The entity's aggregate, by the Domain designer's composite associations, whose owning end (the source) is of
    /// multiplicity 1: towards its parts, what it owns and they own in turn (Order's OrderItems and Payment); otherwise its
    /// owners, what owns it and them in turn (Preferences' Customer).
    /// </summary>
    private static IReadOnlyList<IElement> Aggregate(IElement entity, bool towardsParts)
    {
        var found = new List<IElement>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { entity.Id };
        var queue = new Queue<IElement>([entity]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var end in current.AssociatedElements ?? [])
            {
                // From the owner, its parts are at the association's target end; from a part, its owner at the source end.
                if (end.Association is { SpecializationType: "Association", SourceEnd.TypeReference: { IsNullable: false, IsCollection: false } } association
                    && (ReferenceEquals(association.TargetEnd, end) || association.TargetEnd?.Id == end.Id && association.SourceEnd?.Id != end.Id) == towardsParts
                    && end.TypeReference.Target() is IElement other && seen.Add(other.Id))
                {
                    found.Add(other);
                    queue.Enqueue(other);
                }
            }
        }

        return found;
    }

    /// <summary>
    /// The part of the entity a receiver reaches through it, and whether it is the collection of them: <c>order.Payment</c> is
    /// the order's <c>Payment</c>, <c>order.OrderItems</c> the collection of its <c>OrderItem</c>s. The receiver's first member
    /// after what it starts at is one of the entity's, holding a part; what the code types the receiver as, when it does,
    /// must be that part or a collection of it.
    /// </summary>
    private static (string Part, bool Collection)? ThroughPart(CodeGraph code, TypeNode? entity, IReadOnlySet<string> parts, string? receiver, IReadOnlyList<TypeRefNode>? typed)
    {
        if (entity is null || parts.Count == 0 || receiver?.Split('.') is not { Length: 2 } path
            || new[] { entity }.Concat(code.Bases(entity)).SelectMany(x => x.Members).FirstOrDefault(x => x.Kind is "property" or "field" && x.Name == path[1].TrimEnd('?')) is not { Type: { } held })
        {
            return null;
        }

        var collection = held.IsArray || held.Arguments.Count == 1;
        var item = held is { IsArray: false, Arguments: [var one] } ? one : held;
        return parts.Contains(item.Name) && (typed is null || typed.Any(x => x.Name == item.Name || x.Arguments.Any(a => a.Name == item.Name)))
            ? (item.Name, collection)
            : null;
    }

    /// <summary>
    /// How the call names the entity: <see cref="Touch.Accessed"/> when a type argument names it or what it is made on is a
    /// collection or repository of it (its type, or a base of it, has the entity as a type argument); <see cref="Touch.Given"/>
    /// when it is only given one.
    /// </summary>
    /// <summary>The code of each Domain Repository the model gives the entity (its type is the entity), as its <c>type.exists</c> located it (<see cref="Memo.RepositoriesOf"/>).</summary>
    private static IReadOnlyList<TypeNode> Repositories(ReachContext context, IElement entity) =>
        MemoOf(context.Code).RepositoriesOf?.GetValueOrDefault(entity.Id) ?? [];

    private static Touch Touches(CodeGraph code, CallNode call, TypeNode from, Func<TypeRefNode, bool> isEntity, string entity, bool strict)
    {
        if (call.TypeArguments.Any(x => Reach.Over(x, isEntity)))
        {
            return Touch.Accessed;
        }

        if (ReceiverTypeOf(code, call, isEntity, strict) is { } receiver)
        {
            if (isEntity(receiver))
            {
                return Touch.None;
            }

            if (receiver.Arguments.Any(x => Reach.Over(x, isEntity))
                || code.TypeFor(receiver, from) is { } type
                && new[] { type }.Concat(code.Bases(type)).Any(x => x.BaseTypes.Any(b => b.Arguments.Any(a => Reach.Over(a, isEntity)))))
            {
                return Touch.Accessed;
            }
        }

        return call.Arguments.Any(x => Reach.Carries(x, isEntity, entity)) ? Touch.Given : Touch.None;
    }

    /// <summary>
    /// What the call is made on, also when the code doesn't type it (services.Context.CatalogItems): the type of the member the
    /// chain ends with, a DbSet&lt;CatalogItem&gt; property of the code's own; or what a method of the code's own returns, a
    /// collection of the entity (wishlist.getItems().remove(item), an owned item's removal).
    /// </summary>
    private static TypeRefNode? ReceiverTypeOf(CodeGraph code, CallNode call, Func<TypeRefNode, bool> isEntity, bool strict = false)
    {
        var receiverType = call.ReceiverType;

        // Read for the model to state, only what the code types: the receiver as declared, or what the in-scope method it is
        // the result of declares it returns. Never a member another type has of the chain's last name.
        if (strict)
        {
            return receiverType ?? (call.On is { Target.Returns: { } returned } ? returned : null);
        }

        if (receiverType is null && call.Receiver?.Split('.') is { Length: > 1 } chain && MembersNamed(code).TryGetValue(chain[^1], out var types))
        {
            receiverType = types.FirstOrDefault(x => x.Arguments.Any(a => Reach.Over(a, isEntity)));
        }

        if (receiverType is null && call.On is { ReceiverType: null } on && MethodsNamed(code).TryGetValue((on.Name, on.Arguments.Count), out var returns))
        {
            receiverType = returns.FirstOrDefault(x => x.Arguments.Any(a => Reach.Over(a, isEntity)));
        }

        // A getter the code doesn't declare (Lombok's @Getter) gives its field: order.getLines() is lines.
        if (receiverType is null && call.On is { ReceiverType: null, Arguments.Count: 0 } getter)
        {
            receiverType = Accessed(getter.Name).SelectMany(x => MembersNamed(code).GetValueOrDefault(x) ?? []).FirstOrDefault(x => x.Arguments.Any(a => Reach.Over(a, isEntity)));
        }

        return receiverType;
    }

    /// <summary>
    /// Whether the call is made on a collection held in memory, one of its language's collection forms (a list, a set, a
    /// dictionary) rather than data access (a DbSet, a repository): null when it isn't one; otherwise what is saved through it
    /// when it is a navigation named through its owner (<c>order.Lines</c>, <c>wishlist.getItems()</c>): what the code's
    /// persistence framework does through that navigation of every concrete type of the code with a member of the name
    /// (<see cref="CodeGraph.Cascades"/>). The Domain designer's composite associations are the model's concept, not how the
    /// code stores anything, so have no say (user, 2026-12-11). Nothing for a list the method fills, or a navigation nothing
    /// saves through.
    /// </summary>
    private static Cascade? InMemory(CodeGraph code, CallNode call, Func<TypeRefNode, bool> isEntity)
    {
        var key = NavigationKey(call);
        // A navigation a persistence framework maps is one whatever its declared type wraps it in (SQLAlchemy's
        // Mapped[list[OrderLine]]); anything else is memory only when it is a collection.
        if (key is not null && IsNavigation(code, key))
        {
            return Through(code, key, isEntity);
        }

        if (ReceiverTypeOf(code, call, isEntity) is not { } receiver || !IsCollectionForm(receiver))
        {
            return null;
        }

        return key is null ? Cascade.None : Through(code, key, isEntity);
    }

    /// <summary>The member a call on a navigation is made through: <c>Lines</c> for <c>order.Lines.Add(...)</c>, <c>getLines(0)</c> for <c>order.getLines().add(...)</c>.</summary>
    private static string? NavigationKey(CallNode call) =>
        call.On is { } on ? $"{on.Name}({on.Arguments.Count})"
        : call.Receiver?.Split('.') is { Length: > 1 } chain ? chain[^1].TrimEnd('?')
        : null;

    /// <summary>A type of the code has a navigation of the key that a persistence framework maps (<see cref="CodeGraph.Cascades"/>), also through a getter's field.</summary>
    private static bool IsNavigation(CodeGraph code, string key)
    {
        if (code.Cascades.Count == 0)
        {
            return false;
        }

        var keys = key.EndsWith("(0)", StringComparison.Ordinal) ? [key, .. Accessed(key[..^3])] : new[] { key };
        var index = Holders(code);
        return keys.Any(k => index.Of.TryGetValue(k, out var holders)
                             && holders.Any(h => index.Member.TryGetValue((h, k), out var m) && code.Cascades.ContainsKey(m)));
    }

    /// <summary>
    /// What is saved through the navigation a member key names (<c>Lines</c>, <c>getLines(0)</c>) on every concrete type of the
    /// code whose member of it can hold the entity: the persistence framework's cascades they all share
    /// (<see cref="CodeGraph.Cascades"/>). A DTO's <c>Lines</c> of <c>OrderLineDto</c> doesn't hold an <c>OrderLine</c>, so has
    /// no say. A getter the code doesn't declare names its field.
    /// </summary>
    private static Cascade Through(CodeGraph code, string key, Func<TypeRefNode, bool> isEntity)
    {
        var (named, concrete, keys) = HoldersNamed(code, key, isEntity);
        return concrete.Count == 0 ? Cascade.None
            : concrete.Aggregate(Cascade.Inserts | Cascade.DeletesOrphans, (all, holder) => all & CascadeOf(code, holder, named!, keys));
    }

    /// <summary>The concrete types of the code whose member a key names can hold the entity: the owners a navigation of the name can be on.</summary>
    private static IReadOnlyList<TypeNode> Holders(CodeGraph code, string key, Func<TypeRefNode, bool> isEntity) => HoldersNamed(code, key, isEntity).Holders;

    private static (string? Named, IReadOnlyList<TypeNode> Holders, IReadOnlyList<string> Keys) HoldersNamed(CodeGraph code, string key, Func<TypeRefNode, bool> isEntity)
    {
        var keys = key.EndsWith("(0)", StringComparison.Ordinal) ? [key, .. Accessed(key[..^3])] : new[] { key };
        foreach (var named in keys)
        {
            if (HoldersOf(code).TryGetValue(named, out var found))
            {
                return (named, found.Where(x => !x.IsAbstract && x.Kind != "interface" && (MemberFor(code, x, [named]) is not { Type: { } held } || Reach.Over(held, isEntity))).ToList(), keys);
            }
        }

        return (null, [], keys);
    }

    /// <summary>A type's member, its own or a base's, of the first key that names one (<c>Lines</c>, <c>getLines(0)</c>).</summary>
    private static MemberNode? MemberFor(CodeGraph code, TypeNode holder, IEnumerable<string> keys)
    {
        var index = Holders(code).Member;
        return keys.Select(k => index.GetValueOrDefault((holder, k))).OfType<MemberNode>().FirstOrDefault();
    }

    /// <summary>
    /// What a type's navigation of a member key saves: the member's own cascades, else, for a getter, its field's (JPA's
    /// annotations sit on the field, or on the getter for property access).
    /// </summary>
    private static Cascade CascadeOf(CodeGraph code, TypeNode holder, string key, IReadOnlyList<string> keys)
    {
        var index = Holders(code).Member;
        return keys.Prepend(key).Distinct(StringComparer.Ordinal)
            .Select(k => index.GetValueOrDefault((holder, k)))
            .OfType<MemberNode>()
            .Select(m => code.Cascades.GetValueOrDefault(m))
            .FirstOrDefault(x => x != Cascade.None);
    }

    /// <summary>
    /// The field or property a setter sets, by its language's accessors (Java's <c>set{Name|pascal}</c>): <c>shippingAddress</c>
    /// for <c>setShippingAddress</c>, when a type of the code has one of that name. Null for any other call.
    /// </summary>
    private static string? SetterOf(CodeGraph code, string name) =>
        name.StartsWith("set", StringComparison.Ordinal) ? Accessed(name).FirstOrDefault(HoldersOf(code).ContainsKey) : null;

    /// <summary>
    /// The fields a getter may read by its language's accessors (Java's <c>get{Name|pascal}</c>, <c>is{Name|pascal}</c>):
    /// <c>lines</c> and <c>Lines</c> for <c>getLines</c>. None for a name no accessor makes.
    /// </summary>
    private static IEnumerable<string> Accessed(string getter)
    {
        foreach (var prefix in AccessorPrefixes.Value)
        {
            if (getter.Length > prefix.Length && getter.StartsWith(prefix, StringComparison.Ordinal) && char.IsUpper(getter[prefix.Length]))
            {
                var rest = getter[prefix.Length..];
                yield return char.ToLowerInvariant(rest[0]) + rest[1..];
                yield return rest;
            }
        }
    }

    /// <summary>What a stock language's accessors start with: Java's <c>get</c>, <c>is</c> and <c>set</c>; only a call given nothing is read as a getter.</summary>
    private static readonly Lazy<IReadOnlyList<string>> AccessorPrefixes = new(() => Languages
        .SelectMany(language =>
        {
            try
            {
                return (StockExtensions.LoadPack(language).Profile(language)?["accessors"] as System.Text.Json.Nodes.JsonArray)?.Select(x => x!.GetValue<string>()) ?? [];
            }
            catch (InvalidOperationException)
            {
                return [];
            }
        })
        .Select(x => x.IndexOf('{') is > 0 and var open ? x[..open] : null)
        .OfType<string>()
        .Distinct(StringComparer.Ordinal)
        .ToList());

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlySet<(string Name, int Arity)>> CollectionForms = new(StringComparer.Ordinal);

    private static readonly string[] Languages = ["csharp", "java", "typescript", "python"];

    /// <summary>
    /// The type is one of its language profile's collection or keyed collection forms (<c>List&lt;T&gt;</c>,
    /// <c>Dictionary&lt;K, T&gt;</c>), or an array; of any stock language's when its reader doesn't say its language.
    /// </summary>
    private static bool IsCollectionForm(TypeRefNode type) =>
        type.IsArray || (type.Language is { } language ? [language] : Languages).Any(x => CollectionForms.GetOrAdd(x, FormsOf).Contains((type.Name, type.Arguments.Count)));

    private static IReadOnlySet<(string Name, int Arity)> FormsOf(string language)
    {
        System.Text.Json.Nodes.JsonNode? profile;
        try
        {
            profile = StockExtensions.LoadPack(language).Profile(language);
        }
        catch (InvalidOperationException)
        {
            return new HashSet<(string, int)>();
        }

        var forms = new HashSet<(string Name, int Arity)>();
        foreach (var form in new[] { "collections", "keyedCollections" }
                     .SelectMany(x => (profile?[x] as System.Text.Json.Nodes.JsonArray)?.Select(f => f!.GetValue<string>()) ?? []))
        {
            var open = form.IndexOf('<');
            if (open > 0 && form.EndsWith('>'))
            {
                forms.Add((form[..open], form[(open + 1)..^1].Split(',').Length));
            }
        }

        return forms;
    }

    /// <summary>The calls, and those of the lambdas they are given, which run as part of the method: change(id, s -> s.receive(n)).</summary>
    private static IEnumerable<CallNode> WithLambdas(IEnumerable<CallNode> calls)
    {
        foreach (var call in calls)
        {
            yield return call;
            foreach (var nested in WithLambdas(call.Arguments.Select(x => x.Function).OfType<FunctionNode>().SelectMany(x => x.Calls)))
            {
                yield return nested;
            }
        }
    }

    /// <summary>
    /// The call, made on what the code doesn't type, can only be one of the entity type's own methods (<see cref="OnlyTheEntitys"/>):
    /// a method of its name taking its arguments.
    /// </summary>
    private static bool OwnMethod(CodeGraph code, TypeNode? entity, CallNode call) => OnlyTheEntitys(code, entity, $"{call.Name}({call.Arguments.Count})");

    /// <summary>
    /// What the assignment sets, on what the code doesn't type, can only be the entity type's own property or field of the name
    /// (<see cref="OnlyTheEntitys"/>).
    /// </summary>
    private static bool OwnMember(CodeGraph code, TypeNode? entity, string name) => OnlyTheEntitys(code, entity, name);

    /// <summary>
    /// A member named on a receiver the code doesn't type can only be the entity's: the entity's type has it, declared or
    /// inherited, and every other type of the code that has it is abstract, an interface, or derives from the entity. A
    /// <c>t.RelativePath = ...</c> on a loop's item the code doesn't type, where forty Domain classes and the loop's own type
    /// have a <c>RelativePath</c>, is none of theirs; a <c>customer.deactivate()</c> on a load's result, where only Customer
    /// has <c>deactivate</c>, is Customer's.
    /// </summary>
    /// <param name="key">A method's name and parameter count, <c>Deactivate(0)</c>, or a property's or field's name.</param>
    private static bool OnlyTheEntitys(CodeGraph code, TypeNode? entity, string key) =>
        entity is not null && HoldersOf(code).TryGetValue(key, out var holders) && holders.Contains(entity)
        && holders.All(x => x == entity || x.IsAbstract || x.Kind == "interface" || code.Bases(x).Contains(entity));

    private sealed class MemberHolders : IKeptWithCode
    {
        public Dictionary<string, List<TypeNode>> Of { get; } = new(StringComparer.Ordinal);

        /// <summary>Each type's member of each key, its own before a base's: what <see cref="MemberFor"/> finds without listing the type's members again.</summary>
        public Dictionary<(TypeNode Type, string Key), MemberNode> Member { get; } = new(HolderKeys.Instance);
    }

    /// <summary>Compares a type by reference, as the graph's nodes are compared, and a member key by its text.</summary>
    private sealed class HolderKeys : IEqualityComparer<(TypeNode Type, string Key)>
    {
        public static readonly HolderKeys Instance = new();

        public bool Equals((TypeNode Type, string Key) x, (TypeNode Type, string Key) y) =>
            ReferenceEquals(x.Type, y.Type) && string.Equals(x.Key, y.Key, StringComparison.Ordinal);

        public int GetHashCode((TypeNode Type, string Key) key) =>
            HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.Type), StringComparer.Ordinal.GetHashCode(key.Key));
    }

    /// <summary>
    /// Every type of the code that has a method (by name and parameter count), property or field of each name, declared or
    /// inherited from a base of the code's own, found once per run.
    /// </summary>
    private static Dictionary<string, List<TypeNode>> HoldersOf(CodeGraph code) => Holders(code).Of;

    private static MemberHolders Holders(CodeGraph code)
    {
        if (code.Get<MemberHolders>() is { } known)
        {
            return known;
        }

        var holders = new MemberHolders();
        foreach (var type in code.Types)
        {
            foreach (var member in new[] { type }.Concat(code.Bases(type)).SelectMany(x => x.Members).Where(x => x.Kind is "method" or "property" or "field"))
            {
                var key = member.Kind == "method" ? $"{member.Name}({member.Parameters.Count})" : member.Name;
                if (!holders.Of.TryGetValue(key, out var list))
                {
                    holders.Of[key] = list = [];
                }

                if (list.Count == 0 || list[^1] != type)
                {
                    list.Add(type);
                }

                holders.Member.TryAdd((type, key), member);
            }
        }

        code.Set(holders);
        return holders;
    }

    private sealed class MemberTypes : IKeptWithCode
    {
        public required Dictionary<string, List<TypeRefNode>> ByName { get; init; }
    }

    private sealed class MethodTypes : IKeptWithCode
    {
        public required Dictionary<(string Name, int Parameters), List<TypeRefNode>> ByName { get; init; }
    }

    /// <summary>
    /// What the code's own methods return, by name and parameter count, in the graph's order, found once per run: what a chain's
    /// untyped call returns is looked up here, not by walking every member of every type for each call.
    /// </summary>
    private static Dictionary<(string Name, int Parameters), List<TypeRefNode>> MethodsNamed(CodeGraph code)
    {
        if (code.Get<MethodTypes>() is not { } known)
        {
            var byName = new Dictionary<(string Name, int Parameters), List<TypeRefNode>>();
            foreach (var method in code.Types.SelectMany(x => x.Members).Where(x => x is { Kind: "method", Type: not null }))
            {
                var key = (method.Name, method.Parameters.Count);
                if (!byName.TryGetValue(key, out var returns))
                {
                    byName[key] = returns = [];
                }

                returns.Add(method.Type!);
            }

            code.Set(known = new MethodTypes { ByName = byName });
        }

        return known.ByName;
    }

    private sealed class HeldTypeNames : IKeptWithCode
    {
        public Dictionary<MemberNode, IReadOnlySet<string>> Of { get; } = [];
    }

    /// <summary>A member accessed by name, not called: <c>.CatalogItems</c>, not <c>.Groups(id)</c> or <c>.Set&lt;T&gt;()</c>.</summary>
    private static readonly System.Text.RegularExpressions.Regex AccessPattern = new(@"\.\s*([A-Za-z_]\w*)(?!\w|\s*[(<])");

    /// <summary>
    /// The type names a method's text reaches through the code's own properties and fields it accesses by name
    /// (<c>.CatalogItems</c>): every name in their types' type arguments, at any depth (<c>CatalogItem</c> of a
    /// <c>DbSet&lt;CatalogItem&gt;</c>). The text doesn't say whose property it accesses, so of several of the name, only what
    /// every one holds: <c>.Items</c> of a dozen types' lists of different things holds none of them. A call isn't an access.
    /// Found once per method.
    /// </summary>
    private static IReadOnlySet<string> HeldNames(CodeGraph code, MemberNode member)
    {
        if (code.Get<HeldTypeNames>() is not { } known)
        {
            code.Set(known = new HeldTypeNames());
        }

        if (!known.Of.TryGetValue(member, out var held))
        {
            var members = MembersNamed(code);
            var names = new HashSet<string>(StringComparer.Ordinal);
            static void Add(HashSet<string> into, TypeRefNode type)
            {
                into.Add(type.Name);
                foreach (var argument in type.Arguments)
                {
                    Add(into, argument);
                }
            }

            foreach (System.Text.RegularExpressions.Match access in AccessPattern.Matches(member.Text))
            {
                if (!members.TryGetValue(access.Groups[1].Value, out var types))
                {
                    continue;
                }

                HashSet<string>? every = null;
                foreach (var type in types)
                {
                    var one = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var argument in type.Arguments)
                    {
                        Add(one, argument);
                    }

                    if (every is null)
                    {
                        every = one;
                    }
                    else
                    {
                        every.IntersectWith(one);
                    }
                }

                names.UnionWith(every ?? []);
            }

            known.Of[member] = held = names;
        }

        return held;
    }

    /// <summary>The types of the code's own properties and fields, by name, found once per run.</summary>
    private static Dictionary<string, List<TypeRefNode>> MembersNamed(CodeGraph code)
    {
        if (code.Get<MemberTypes>() is not { } known)
        {
            code.Set(known = new MemberTypes
            {
                // Inherited ones too, a library base's included: _context.Users on an IdentityDbContext<AppUser>.
                ByName = code.Types.SelectMany(code.MembersOf)
                    .Where(x => x.Kind is "property" or "field" && x.Type is not null)
                    .GroupBy(x => x.Name)
                    .ToDictionary(x => x.Key, x => x.Select(m => m.Type!).ToList())
            });
        }

        return known.ByName;
    }
}
