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
/// whole job: the code changes no class and the model states no other interaction of the element, so a lookup made on the way
/// to a change isn't drawn and the diagram stays readable; it is then one finding naming what is read. What the Domain's own
/// classes and services do in their methods is the domain's behaviour, not the element's interaction, so code reached inside
/// them isn't read: a command calling <c>order.AddLine(...)</c> updates the order, and the line the order creates is its own.
/// Code that creates a class and saves it creates it: its save isn't asked for as an update.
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
        foreach (var source in context.Model.Elements(Designer).Where(x => x.SpecializationType is "Command" or "Query" or "Operation"))
        {
            var reached = Reach.From(reach, source, out var own);
            if (own == 0)
            {
                continue;
            }

            var application = reached.Where(x => context.ElementOf(x.Type) is not ("Domain", _)).ToList();
            var writes = new List<(IElement Entity, string Action, Span At)>();
            var reads = new List<(IElement Entity, Span At)>();
            // Every entity at once: each reached method is looked up once, not once per entity.
            foreach (var (entity, acts) in entities.Zip(EntityActionReader.Act(reach, entities, null, application)))
            {
                // Saving what it has just created is the create (JPA's save(order) after new Order(...)), not an update.
                writes.AddRange(new[] { ("creates", acts.Created), ("updates", acts.Created is null ? acts.Updated : null), ("deletes", acts.Deleted) }
                    .Where(x => x.Item2 is not null)
                    .Select(x => (entity, x.Item1, x.Item2!)));
                if (acts.Queried is { } queried)
                {
                    reads.Add((entity, queried));
                }
            }

            var links = LinksOf(source);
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

    /// <summary>The element's links in the model: each association it is the source of, with its type and target.</summary>
    private static List<(string Link, IElement Target)> LinksOf(IElement source) =>
        (source.AssociatedElements ?? [])
            .Where(end => end.Association is { } association && association.TargetEnd?.Id == end.Id && association.SourceEnd?.TypeReference?.Element?.Id == source.Id)
            .Select(end => (end.Association.SpecializationType, end.TypeReference?.Element as IElement))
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
        var units = MessageCode.Units(context.Code, source, context.MemberOf, context.TypeOf, context.Owner, x => MessageCode.NamesOf(context.Model, x));
        own = units.Count;
        if (context.Code.Get<Cache>() is not { } cache)
        {
            context.Code.Set(cache = new Cache());
        }

        if (cache.Sources.TryGetValue(source, out var reached))
        {
            return reached;
        }

        var all = new List<(TypeNode Type, MemberNode Member)>();
        var seen = new HashSet<MemberNode>();
        var queue = new Queue<(TypeNode Type, MemberNode Member)>(units.Where(x => seen.Add(x.Member)));
        while (queue.TryDequeue(out var current))
        {
            all.Add(current);
            foreach (var call in current.Member.Calls)
            {
                foreach (var body in MessageCode.Runs(context.Code, current.Type, call).Where(x => seen.Add(x.Member)))
                {
                    queue.Enqueue(body);
                }
            }
        }

        cache.Sources[source] = all;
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
        || depth < 3 && value.Given.Any(x => Carries(x, isType, name, depth + 1));

    private static readonly System.Text.RegularExpressions.Regex WordPattern = new("[A-Z]?[a-z0-9]+|[A-Z]+(?![a-z])");

    /// <summary>A name's words, lower case: <c>BulkInsert</c> is <c>bulk</c>, <c>insert</c>; <c>save_all</c> is <c>save</c>, <c>all</c>.</summary>
    public static IReadOnlyList<string> Words(string name) => WordPattern.Matches(name).Select(x => x.Value.ToLowerInvariant()).ToList();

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

    /// <summary>What a call on a collection of parts does to change it: adds to it, removes from it or clears it.</summary>
    private static readonly string[] CollectionChanges = ["add", "insert", "remove", "delete", "clear"];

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
        var at = operation is not null ? called : context.Kind switch
        {
            "intent.creates" => created,
            "intent.deletes" => deleted,
            "intent.updates" => updated,
            _ => queried
        };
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
    internal static IReadOnlyList<Acts> Act(ReachContext context, IReadOnlyList<IElement> entities, string? operation, IReadOnlyList<(TypeNode Type, MemberNode Member)> reached)
    {
        var facts = entities.Select(x => FactsOf(context, x)).ToArray();
        // Per entity: created, deleted, updated, queried, changed, called, loaded with its owner, and held by a property named.
        const int Width = 8;
        var first = new Span?[facts.Length * Width];
        foreach (var (type, member) in reached)
        {
            // Each action's first place is the first reached method's that has one, so what a method does is read once per
            // entity, however many elements reach it.
            var row = RowOf(context.Code, operation, type, member);
            for (var i = 0; i < facts.Length; i++)
            {
                var acts = ActsOf(context.Code, row, facts[i], operation, type, member);
                if (ReferenceEquals(acts, MethodActs.None))
                {
                    continue;
                }

                var at = i * Width;
                first[at] ??= acts.Created;
                first[at + 1] ??= acts.Deleted;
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
            var updated = first[at + 2] ?? (queried is not null || loadedWithOwner is not null ? changed : null);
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
    private sealed record EntityFacts(
        IElement Entity,
        int Ordinal,
        string Name,
        TypeNode? Located,
        IReadOnlyList<TypeNode> Repositories,
        IReadOnlySet<string> Parts,
        IReadOnlyList<(string Name, IReadOnlyList<TypeNode> Repositories)> Owners);

    /// <summary>
    /// The first place in one method's code where it creates, deletes, updates, queries, changes or calls the entity, and whether
    /// it names a property of the code's own that holds it (<see cref="HeldNames"/>).
    /// </summary>
    private sealed record MethodActs(Span? Created, Span? Deleted, Span? Updated, Span? Queried, Span? Changed, Span? Called, Span? LoadedWithOwner, bool Holds)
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
    }

    /// <summary>What one reached method does to each entity, in the slot of its <see cref="EntityFacts.Ordinal"/>, null until read.</summary>
    private sealed class Row(int entities)
    {
        public MethodActs?[] Slots = new MethodActs?[Math.Max(8, entities)];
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
        if (!memo.Facts.TryGetValue(entity, out var facts))
        {
            memo.Facts[entity] = facts = new EntityFacts(
                entity,
                memo.Facts.Count,
                entity.Name,
                Reach.Located<TypeNode>(context, entity, "type.exists"),
                Repositories(context, entity),
                Aggregate(entity, towardsParts: true).Select(x => x.Name).ToHashSet(StringComparer.Ordinal),
                Aggregate(entity, towardsParts: false).Select(x => (x.Name, Repositories: Repositories(context, x))).ToList());
        }

        return facts;
    }

    /// <summary>The row of what one reached method, of its type, does to each entity, for the operation looked for: all a scan reads but the entity.</summary>
    private static Row RowOf(CodeGraph code, string? operation, TypeNode type, MemberNode member)
    {
        var memo = MemoOf(code);
        var key = (member, type, operation);
        if (!memo.Rows.TryGetValue(key, out var row))
        {
            memo.Rows[key] = row = new Row(memo.Facts.Count);
        }

        return row;
    }

    /// <summary>What one method of the reached code does to the entity (<see cref="Scan"/>), read once per run.</summary>
    private static MethodActs ActsOf(CodeGraph code, Row row, EntityFacts facts, string? operation, TypeNode type, MemberNode member)
    {
        if (facts.Ordinal >= row.Slots.Length)
        {
            Array.Resize(ref row.Slots, Math.Max(row.Slots.Length * 2, facts.Ordinal + 1));
        }

        return row.Slots[facts.Ordinal] ??= Scan(code, facts, operation, type, member);
    }

    /// <summary>Where one method of the reached code, of <paramref name="type"/>, first creates, deletes, updates, queries, changes or calls the entity.</summary>
    private static MethodActs Scan(CodeGraph code, EntityFacts facts, string? operation, TypeNode type, MemberNode member)
    {
        var (name, located, repositories, parts, owners) = (facts.Name, facts.Located, facts.Repositories, facts.Parts, facts.Owners);
        Span? created = null, deleted = null, updated = null, queried = null, changed = null, called = null, loadedWithOwner = null;

        // By name: a DbSet<Order> read from a caller resolves Order in the caller's namespace, which may hold a query's own
        // Order.
        bool IsEntity(TypeRefNode reference) => reference.Name == name
                                               || code.TypeFor(reference, type) is { } resolved && (resolved == located || resolved.Name == name);

        created ??= member.Creations.FirstOrDefault(x => IsEntity(x.Type))?.At;
        foreach (var call in WithLambdas(member.Calls))
        {
            if (call.Name == operation && (call.ReceiverType is null || IsEntity(call.ReceiverType)))
            {
                called ??= call.At;
            }

            var words = Reach.Words(call.Name);
            var touch = Accessing(code, call, type, IsEntity, name, repositories);

            // A part is loaded with its owner: any access of the owner's but a delete or a create of it.
            if (loadedWithOwner is null && !words.Any(x => DeleteVerbs.Contains(x) || CreateVerbs.Contains(x))
                && owners.Any(owner => Accessing(code, call, type,
                    reference => reference.Name == owner.Name || code.TypeFor(reference, type)?.Name == owner.Name, owner.Name, owner.Repositories) == Touch.Accessed))
            {
                loadedWithOwner = call.At;
            }

            // Only data access names the entity by what it is made on; a call that is only given one, such as a
            // mapper's or a logger's, counts when it adds, changes or removes it: Insert(order), BulkInsert(orders).
            if (touch == Touch.Accessed || touch == Touch.Given && words.Any(x => DeleteVerbs.Contains(x) || CreateVerbs.Contains(x) && x != "create" || UpdateVerbs.Contains(x)))
            {
                if (words.Any(DeleteVerbs.Contains))
                {
                    deleted ??= call.At;
                }
                else if (words.Any(CreateVerbs.Contains))
                {
                    created ??= call.At;
                }
                else if (words.Any(UpdateVerbs.Contains))
                {
                    updated ??= call.At;
                }
                else
                {
                    queried ??= call.At;
                }
            }
            else if (!Reads(words)
                     && (call.ReceiverType is { } receiver ? IsEntity(receiver) : call.Receiver is not null && OwnMethod(code, located, call)))
            {
                // A method of the entity itself changes it: order.Cancel(). Made on what the code doesn't type, a load's
                // result (var customer = customers.findById(id).orElseThrow()) or a lambda's parameter (s -> s.receive(n)),
                // it is the entity's when it can only be one of the entity's own methods.
                changed ??= call.At;
            }
            else if (ThroughPart(code, located, parts, call.Receiver, call.ReceiverType is null ? null : [call.ReceiverType]) is { } part
                     && (part.Collection ? words.Any(CollectionChanges.Contains) : !Reads(words)))
            {
                // A change made through the entity to a part it owns changes the aggregate: order.Payment.Fail(), or
                // order.OrderItems.Remove(item) on the collection of its items.
                changed ??= call.At;
            }
        }

        // Setting the entity's properties changes it, with nothing else to call: EF Core writes a tracked entity's
        // changes back when the unit of work commits (order.Status = command.Status). Set on what the code doesn't type, a
        // load's result or a loop's item, it is the entity's when the entity has a property or field of the name. Set on
        // a part reached through the entity (order.Payment.Status = ...), it changes the aggregate.
        foreach (var assignment in member.Body?.Assignments ?? [])
        {
            if (assignment.Receiver is { } receiver
                && (receiver.Types.Any(IsEntity) || !receiver.IsKnown && OwnMember(code, located, assignment.Target[(assignment.Target.LastIndexOf('.') + 1)..])
                    || ThroughPart(code, located, parts, receiver.Text, receiver.IsKnown ? receiver.Types : null) is { Collection: false }))
            {
                changed ??= assignment.At;
            }
        }

        var holds = HeldNames(code, member).Contains(name);
        return (created ?? deleted ?? updated ?? queried ?? changed ?? called ?? loadedWithOwner) is null && !holds
            ? MethodActs.None
            : new MethodActs(created, deleted, updated, queried, changed, called, loadedWithOwner, holds);
    }

    /// <summary>A call's name read as a read of what it is made on: <c>GetTotal()</c>, <c>IsPaid()</c>, <c>ToDto()</c>.</summary>
    private static bool Reads(IReadOnlyList<string> words) => words.FirstOrDefault() is "get" or "is" or "has" or "to" or "equals" or "find";

    /// <summary>
    /// How the call names the entity (<see cref="Touches"/>), its modelled repository included: the entity's repository as the
    /// model has it, or an interface the code gives it (IAccountRepository), accesses the entity whatever its methods are
    /// given: <c>_accountRepository.Delete(account.AccountId)</c>.
    /// </summary>
    private static Touch Accessing(CodeGraph code, CallNode call, TypeNode from, Func<TypeRefNode, bool> isEntity, string entity, IReadOnlyList<TypeNode> repositories)
    {
        var touch = Touches(code, call, from, isEntity, entity);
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
                    && end.TypeReference?.Element is IElement other && seen.Add(other.Id))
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
    /// <summary>The code of each Domain Repository the model gives the entity (its type is the entity), as its <c>type.exists</c> located it.</summary>
    private static IReadOnlyList<TypeNode> Repositories(ReachContext context, IElement entity) =>
        context.Model.Elements("Domain", "Repository")
            .Where(x => x.TypeReference?.Element?.Id == entity.Id)
            .Select(x => context.LocatedOf(x, "type.exists", "Domain") as TypeNode)
            .OfType<TypeNode>()
            .ToList();

    private static Touch Touches(CodeGraph code, CallNode call, TypeNode from, Func<TypeRefNode, bool> isEntity, string entity)
    {
        if (call.TypeArguments.Any(x => Reach.Over(x, isEntity)))
        {
            return Touch.Accessed;
        }

        // What it is made on, when the code doesn't type it (services.Context.CatalogItems): the type of the member the chain
        // ends with, a DbSet<CatalogItem> property of the code's own; or what a method of the code's own returns, a collection
        // of the entity (wishlist.getItems().remove(item), an owned item's removal).
        var receiverType = call.ReceiverType;
        if (receiverType is null && call.Receiver?.Split('.') is { Length: > 1 } chain && MembersNamed(code).TryGetValue(chain[^1], out var types))
        {
            receiverType = types.FirstOrDefault(x => x.Arguments.Any(a => Reach.Over(a, isEntity)));
        }

        if (receiverType is null && call.On is { ReceiverType: null } on && MethodsNamed(code).TryGetValue((on.Name, on.Arguments.Count), out var returns))
        {
            receiverType = returns.FirstOrDefault(x => x.Arguments.Any(a => Reach.Over(a, isEntity)));
        }

        if (receiverType is { } receiver)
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

    /// <summary>The call can only be one of the entity type's own methods, its bases' included: a method of its name taking its arguments.</summary>
    private static bool OwnMethod(CodeGraph code, TypeNode? entity, CallNode call) =>
        entity is not null && new[] { entity }.Concat(code.Bases(entity)).SelectMany(x => x.Members)
            .Any(x => x.Kind == "method" && x.Name == call.Name && x.Parameters.Count == call.Arguments.Count);

    /// <summary>The entity type, or a base of it, has a property or field of the name.</summary>
    private static bool OwnMember(CodeGraph code, TypeNode? entity, string name) =>
        entity is not null && new[] { entity }.Concat(code.Bases(entity)).SelectMany(x => x.Members).Any(x => x.Kind is "property" or "field" && x.Name == name);

    private sealed class MemberTypes
    {
        public required Dictionary<string, List<TypeRefNode>> ByName { get; init; }
    }

    private sealed class MethodTypes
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

    private sealed class HeldTypeNames
    {
        public Dictionary<MemberNode, IReadOnlySet<string>> Of { get; } = [];
    }

    private static readonly System.Text.RegularExpressions.Regex AccessPattern = new(@"\.\s*([A-Za-z_]\w*)");

    /// <summary>
    /// The type names a method's text reaches through the code's own properties and fields it accesses by name
    /// (<c>.CatalogItems</c>): every name in their types' type arguments, at any depth (<c>CatalogItem</c> of a
    /// <c>DbSet&lt;CatalogItem&gt;</c>). Found once per method.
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
            void Add(TypeRefNode type)
            {
                names.Add(type.Name);
                foreach (var argument in type.Arguments)
                {
                    Add(argument);
                }
            }

            foreach (System.Text.RegularExpressions.Match access in AccessPattern.Matches(member.Text))
            {
                if (members.TryGetValue(access.Groups[1].Value, out var types))
                {
                    foreach (var argument in types.SelectMany(x => x.Arguments))
                    {
                        Add(argument);
                    }
                }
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
