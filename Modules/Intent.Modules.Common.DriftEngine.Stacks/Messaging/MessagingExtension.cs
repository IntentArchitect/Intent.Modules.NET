using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;

namespace Intent.Modules.Common.DriftEngine.Stacks.Messaging;

/// <summary>
/// Domain events raised, integration events published and integration commands sent, whatever does the raising (user
/// decision, 2026-11-14): code raises a message when it creates one and hands it to a call, through
/// <c>AddDomainEvent</c>, an outbox, a bus or a codebase's own wrapper alike. A link the model draws is a claim the code
/// must bear out (<c>intent.raises</c>, <c>intent.publishes</c>, <c>intent.sends</c>), and a message, or a raise of one,
/// that the diagram could show and doesn't is drift (<see cref="UnmodelledMessages"/>).
/// </summary>
public sealed class MessagingExtension : IDriftExtension
{
    public string Id => "intent.messaging";

    public IEnumerable<KindDefinition> Kinds => MessageLink.All.Select(x => new KindDefinition(x.Kind, x.Verb, ValueType: "presence", Comparer: "presence", Existence: true));

    public IEnumerable<IClaimSource> ClaimSources => [new MessageLinkSource(), new SubscribedCopySource()];

    public IEnumerable<IClaimReader> ClaimReaders => [new MessageLinkReader(), new SubscriptionReader(), new MessageCopyReader()];

    public IEnumerable<IDriftRule> Rules => [new UnmodelledMessages()];
}

/// <summary>A kind of link from code that runs to the message it raises.</summary>
/// <param name="Association">The association type the model draws it with.</param>
/// <param name="Message">The element type of what it links to.</param>
/// <param name="Link">What a finding calls the link: the designer's name for it.</param>
/// <param name="Verb">What the code does with the message: <c>raises</c>.</param>
/// <param name="Rule">The rule id of the finding for a message the code raises that no link covers.</param>
/// <param name="What">What a finding calls the message, in prose: <c>domain event</c>.</param>
/// <param name="Own">The word a call that does it is named with (<c>publish</c>), when buses share one.</param>
/// <param name="Other">The word of the link it isn't: a <c>Publish</c> call sends nothing.</param>
internal sealed record MessageLink(string Kind, string Designer, string Association, string Message, string Verb, string Rule, string Link, string What, string? Own = null, string? Other = null)
{
    public static IReadOnlyList<MessageLink> All { get; } =
    [
        new("intent.raises", "Domain", "Domain Event Origin Association", "Domain Event", "raises", "messaging/unmodelled.raise", "Domain Event Origin", "domain event"),
        new("intent.publishes", "Services", "Publish Integration Event", "Message", "publishes", "messaging/unmodelled.publish", "Publish Integration Event", "integration event", "publish", "send"),
        new("intent.sends", "Services", "Send Integration Command", "Integration Command", "sends", "messaging/unmodelled.send", "Send Integration Command", "integration command", "send", "publish")
    ];

    public static MessageLink Of(string kind) => All.Single(x => x.Kind == kind);
}

/// <summary>
/// Each link the model draws, as a claim on its target end: from a Domain constructor or operation; from a Services
/// operation or command; or from an event handler's subscription, which is an association end itself.
/// </summary>
internal sealed class MessageLinkSource : IClaimSource
{
    public IEnumerable<ClaimSpec> Claims(ModelContext model)
    {
        foreach (var link in MessageLink.All.Where(x => model.Designers.Contains(x.Designer)))
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var source in model.Elements(link.Designer).SelectMany(x => new[] { x }.Concat(Subscriptions(x))))
            {
                foreach (var target in model.Links(source, link.Association).Where(x => seen.Add(x.End.Id)))
                {
                    yield return new ClaimSpec
                    {
                        Designer = link.Designer,
                        Element = target.End,
                        Kind = link.Kind,
                        Expected = "present",
                        DependsOn = DependsOn(link.Designer, source),
                        Source = $"its {link.Link} link"
                    };
                }
            }
        }
    }

    /// <summary>A handler's subscriptions: the target ends of its own associations, which a publish or send may start from.</summary>
    internal static IEnumerable<IElement> Subscriptions(IElement element) =>
        (element.AssociatedElements ?? []).Where(x => x.Association?.TargetEnd?.Id == x.Id);

    /// <summary>The source's existence claim, which locates the code it runs; a handler is found by what it takes instead.</summary>
    private static ClaimRef? DependsOn(string designer, IElement source) => source.SpecializationType switch
    {
        "Operation" or "Class Constructor" => new ClaimRef(designer, source.Id, "member.exists"),
        "Command" => new ClaimRef(designer, source.Id, "type.exists"),
        _ => null
    };
}

/// <summary>A handler's subscription to a message, which the Services vocabulary claims on the link.</summary>
internal static class Subscription
{
    public const string Kind = "subscription.handler";

    public const string Designer = "Services";

    public static readonly string[] Associations = ["Subscribe Integration Event", "Subscribe Integration Command"];
}

/// <summary>
/// A subscription to a message another application owns, a referenced package's, as a <c>message.copy</c> claim on the
/// subscription: the subscriber deserialises the message into a copy of its own, which only the handler names. A
/// subscription to this application's own message gives none, as the message is its own type. The types such a message
/// carries through its fields (its Eventing DTOs, and theirs in turn) are deserialised into copies too, which only the
/// message's copy names, so each is a <c>message.copy</c> claim of its own, on the first subscription whose message carries
/// it, keyed by the type's name (<see cref="CarriedType"/>). A send or publish of another application's message is one too,
/// on its first link: the sender's code may hold a copy of its own (an IPC request class the receiver also declares).
/// </summary>
internal sealed class SubscribedCopySource : IClaimSource
{
    public IEnumerable<ClaimSpec> Claims(ModelContext model)
    {
        if (!model.Designers.Contains(Subscription.Designer))
        {
            yield break;
        }

        // Another application's message is one this application's designer doesn't hold: its link reaches a referenced package.
        // The message is the link's target, whatever packages the host hands over: in a Software Factory run a subscriber's
        // referenced Eventing package isn't among them, and the message's fields are reached from it all the same.
        var own = model.Elements(Subscription.Designer).Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        var carried = new Dictionary<string, (IElement Type, List<IAssociationEnd> Subscriptions)>(StringComparer.Ordinal);
        foreach (var handler in model.Elements(Subscription.Designer))
        {
            foreach (var link in Subscription.Associations.SelectMany(x => model.Links(handler, x)).Where(x => !own.Contains(x.Target.Id)))
            {
                yield return new ClaimSpec
                {
                    Designer = Subscription.Designer,
                    Element = link.End,
                    Kind = "message.copy",
                    Expected = "present",
                    DependsOn = new ClaimRef(Subscription.Designer, handler.Id, "type.exists"),
                    Source = $"its {link.End.Association?.SpecializationType} link"
                };

                foreach (var type in CarriedType.Of(link.Target).Select(x => x.Type).Where(x => !own.Contains(x.Id)))
                {
                    if (!carried.TryGetValue(type.Id, out var entry))
                    {
                        carried[type.Id] = entry = (type, []);
                    }

                    if (!entry.Subscriptions.Contains(link.End))
                    {
                        entry.Subscriptions.Add(link.End);
                    }
                }
            }
        }

        // What it sends or publishes of another application's, once per message, from operations, commands and subscriptions alike.
        var sent = new HashSet<string>(StringComparer.Ordinal);
        foreach (var kind in MessageLink.All.Where(x => x.Designer == Subscription.Designer))
        {
            foreach (var source in model.Elements(Subscription.Designer).SelectMany(x => new[] { x }.Concat(MessageLinkSource.Subscriptions(x))))
            {
                foreach (var link in model.Links(source, kind.Association).Where(x => !own.Contains(x.Target.Id) && sent.Add(x.Target.Id)))
                {
                    yield return new ClaimSpec
                    {
                        Designer = Subscription.Designer,
                        Element = link.End,
                        Kind = "message.copy",
                        Expected = "present",
                        Source = $"its {kind.Link} link"
                    };
                }
            }
        }

        foreach (var group in carried.Values.GroupBy(x => x.Subscriptions[0].Id, StringComparer.Ordinal))
        {
            foreach (var (type, subscriptions) in group)
            {
                var end = subscriptions[0];
                yield return new ClaimSpec
                {
                    Designer = Subscription.Designer,
                    Element = end,
                    Kind = "message.copy",
                    // One claim per carried type on the subscription, told apart by its name; by its package too where two share it.
                    Discriminator = group.Count(x => x.Type.Name == type.Name) > 1 && type.Package?.Name is { } package ? $"{package}.{type.Name}" : type.Name,
                    Expected = "present",
                    Value = new CarriedType(type, subscriptions),
                    Source = $"`{type.Name}`'s fields, which `{end.TypeReference.Target()?.Name}` carries"
                };
            }
        }
    }
}

/// <summary>
/// A type a subscribed message carries through its fields, directly or through another carried type's, such as an Eventing
/// DTO, with the subscriptions whose messages carry it. The subscriber's copy of it is the type the copy of a carrying
/// message (or of a carrying type) names in a property, and its properties are checked against the type's fields.
/// </summary>
internal sealed record CarriedType(IElement Type, IReadOnlyList<IAssociationEnd> Subscriptions)
{
    /// <summary>
    /// The types an element's fields carry, each with the element whose field carries it, nearest first: any element a field's
    /// type names that has typed fields of its own (an Eventing DTO, a DTO), not an enum or a primitive, and theirs in turn.
    /// </summary>
    public static IEnumerable<(IElement Type, IElement Carrier)> Of(IElement message)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal) { message.Id };
        var queue = new Queue<IElement>([message]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var type in Fields(current).Select(TypeOf).OfType<IElement>().Where(x => Fields(x).Any()).DistinctBy(x => x.Id))
            {
                yield return (type, current);
                if (seen.Add(type.Id))
                {
                    queue.Enqueue(type);
                }
            }
        }
    }

    /// <summary>An element's fields: its children with a type, one Intent can't load included (<see cref="Unloadable"/>).</summary>
    public static IEnumerable<IElement> Fields(IElement element) => element.ChildElements.Where(x => Unloadable(x) || x.TypeReference?.Element is not null);

    /// <summary>The element a field's type names; null for none, and for one Intent can't load (<see cref="Unloadable"/>).</summary>
    public static IElement? TypeOf(IElement field) => Unloadable(field) ? null : field.TypeReference?.Element as IElement;

    /// <summary>
    /// Intent can't load the field's type: a type of a module this application doesn't install, as Intent.Common.CSharp's
    /// <c>Dictionary&lt;TKey,TValue&gt;</c> typing another application's message field is to an application without it. The
    /// field is still one of the element's, by its name, and its type isn't read, so the rest of the copies are checked.
    /// </summary>
    public static bool Unloadable(IElement field)
    {
        try
        {
            _ = field.TypeReference?.Element;
            return false;
        }
        catch (Intent.Exceptions.ElementException)
        {
            return true;
        }
    }
}

/// <summary>
/// The handler's class handles the message: it, or a class of the code it derives from, declares a base over it
/// (<c>IHandleMessages&lt;T&gt;</c>, <c>IIntegrationEventHandler&lt;T&gt;</c>, <c>INotificationHandler&lt;T&gt;</c>, whatever the
/// framework), or else has a method that takes it, as a convention-based framework's handler does.
/// </summary>
internal sealed class SubscriptionReader : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = [Subscription.Kind];

    public ClaimReading? Read(ClaimContext context)
    {
        // A handler whose class isn't found is its own existence claim's finding.
        if (context.Element is not IAssociationEnd { TypeReference.Element: IElement message } end || context.Owner(end) is not { } handler
            || context.Located<TypeNode>() is not { } type)
        {
            return null;
        }

        var designer = message.SpecializationType == "Domain Event" ? "Domain" : Subscription.Designer;
        var located = context.LocatedOf(message, "type.exists", designer) as TypeNode;
        var names = MessageCode.NamesOf(context.Model, message);
        // A service's own copy of a message it shares is the message too, of its name or with its kind's suffix (CustomerCreatedEvent).
        bool Is(TypeRefNode reference, TypeNode from) =>
            context.Code.TypeFor(reference, from) is { } resolved ? resolved == located || names.Contains(resolved.Name) : names.Contains(reference.Name);
        bool Over(TypeRefNode reference, TypeNode from) => reference.Arguments.Any(x => Is(x, from) || Over(x, from));

        // The methods that take the message are where it is handled (a framework's Handle, and the implementation method a
        // partial half hands it to), so they are the subscription's code, not unmodelled members.
        var methods = type.Members.Where(x => x.Kind == "method" && x.Parameters.Any(p => p.Type is { } t && (Is(t, type) || Over(t, type)))).ToList();
        if (methods.Count > 0)
        {
            return ClaimReading.Found(methods, methods[0].At);
        }

        foreach (var current in new[] { type }.Concat(context.Code.Bases(type)))
        {
            if (current.BaseTypes.Any(x => Over(x, current)))
            {
                return ClaimReading.Compared("present", type.At, true);
            }
        }

        // A consumer of a queue the framework hands only the raw message (an Azure Service Bus processor's
        // ProcessMessageEventArgs) makes the message from its body, so the methods doing that handle it.
        var making = type.Members.Where(x => MessageCode.Makes(x, t => Is(t, type))).ToList();
        if (making.Count > 0)
        {
            return ClaimReading.Found(making, making[0].At);
        }

        var association = end.Association?.SpecializationType ?? "subscription";
        return ClaimReading.Compared("absent", type.At, false,
            $"The model says `{handler.Name}` handles `{message.Name}`, but the code doesn't: `{type.Name}` ({type.At.File}) neither implements a handler of `{message.Name}` nor has a method that takes one. Remove the {association} link if the code is right.");
    }
}

/// <summary>
/// A subscriber's copy of a message another service publishes (Integration Event Subscription, from the copy to the
/// published message): every property the copy has, the published message has, of the same type, so what is sent can be
/// read. The copy may leave properties out. So too for the copy of a subscribed message's own, and for the copies of the
/// types it carries (<see cref="CarriedType"/>), against their modelled fields.
/// </summary>
internal sealed class MessageCopyReader : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["message.copy"];

    public ClaimReading? Read(ClaimContext context)
    {
        if (context.ExpectedValue is CarriedType carried)
        {
            return Carried(context, carried);
        }

        if (context.Element is IAssociationEnd { TypeReference.Element: IElement subscribed } subscription
            && Subscription.Associations.Contains(subscription.Association?.SpecializationType))
        {
            return Subscribed(context, subscribed);
        }

        if (context.Element is IAssociationEnd { TypeReference.Element: IElement message } sending
            && MessageLink.All.Any(x => x.Association == sending.Association?.SpecializationType))
        {
            return Sent(context, message);
        }

        if (context.Element is not IAssociationEnd { TypeReference.Element: IElement published } || context.Located<TypeNode>() is not { } copy)
        {
            return null;
        }

        // A published message that isn't found is its own existence claim's finding.
        if (context.LocatedOf(published, "type.exists") is not TypeNode source)
        {
            return ClaimReading.CantVerify("blocked", $"Waits on `{published.Name}`'s type.exists");
        }

        var sent = Properties(context.Code, source).GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        foreach (var property in Properties(context.Code, copy))
        {
            if (!sent.TryGetValue(property.Name, out var original))
            {
                problems.Add($"`{property.Name}` isn't one of its properties");
            }
            else if (property.Type is { } type && original.Type is { } sentType && Shown(type) != Shown(sentType) && !ReadsEnum(context.Code, source, sentType, type))
            {
                problems.Add($"`{property.Name}` is `{type.Text}` in the copy and `{sentType.Text}` in it");
            }
        }

        return problems.Count == 0
            ? ClaimReading.Compared("present", copy.At, true)
            : ClaimReading.Compared("absent", copy.At, false,
                $"`{copy.Name}` ({copy.At.File}) is a copy of `{published.Name}` ({source.At.File}), but {string.Join("; ", problems)}. Make the copy's properties those of the message it copies, or remove the Integration Event Subscription link if it copies no message.");
    }

    /// <summary>
    /// A copy's property that is its base's contract, not the message's data, as what it inherits from a base class is the
    /// bus's: an interface it implements declares it (TypeScript's <c>IIpcRequest</c>'s <c>requestType</c>), or, for an
    /// interface of a library the code doesn't declare, every type of the code that implements it declares it, which is the
    /// interface requiring it (C#'s <c>IIpcEvent</c>'s <c>ContextId</c>).
    /// </summary>
    private static bool Contract(CodeGraph code, TypeNode copy, string name)
    {
        if (code.Bases(copy).Any(x => x.Kind == "interface" && x.Members.Any(m => m.Name == name)))
        {
            return true;
        }

        if (code.Get<Implementers>() is not { } implementers)
        {
            code.Set(implementers = new Implementers(code.Types.SelectMany(t => t.BaseTypes.Select(b => (b.Name, Type: t)))
                .ToLookup(x => x.Name, x => x.Type, StringComparer.Ordinal)));
        }

        return copy.BaseTypes.Where(x => code.TypeFor(x, copy) is null)
            .Any(library => implementers.Of[library.Name].ToList() is { Count: > 1 } all && all.All(t => t.Members.Any(m => m.Name == name)));
    }

    /// <summary>The types of the code that derive from or implement each base, by its name, found once per run.</summary>
    private sealed record Implementers(ILookup<string, TypeNode> Of) : IKeptWithCode;

    /// <summary>
    /// A subscription to another application's message: the type the handler takes for it is the subscriber's copy, read
    /// against the message's modelled properties, as the publisher's code isn't this application's to read. Only the copy's
    /// own properties count; what it inherits is the bus's (an <c>IntegrationEvent</c>'s id and date).
    /// </summary>
    private static ClaimReading? Subscribed(ClaimContext context, IElement message)
    {
        if (context.Located<TypeNode>() is not { } handler)
        {
            return null;
        }

        var copy = CopyOf(context.Code, handler, MessageCode.NamesOf(context.Model, message));
        if (copy is null)
        {
            // A handler that takes no such type is its subscription's finding; one that takes a library's has no copy to read.
            return ClaimReading.CantVerify("blocked", $"`{handler.Name}` takes no type of the code named `{message.Name}`, so there is no copy to read.");
        }

        var problems = Problems(context, copy, message);
        return problems.Count == 0
            ? ClaimReading.Compared("present", copy.At, true)
            : ClaimReading.Compared("absent", copy.At, false,
                $"`{copy.Name}` ({copy.At.File}) is `{handler.Name}`'s copy of `{message.Name}`, which it subscribes to from another application, but {string.Join("; ", problems)}. Make the copy's properties those of the message, or model what the message sends.");
    }

    /// <summary>
    /// A send or publish of another application's message: the code's own type of the message's name is the sender's copy (an
    /// IPC request class the receiver also declares), read against the message's modelled properties as a subscriber's copy
    /// is. It may leave properties out, which it then doesn't send. Code with no type of the name sends the message's own type,
    /// a library's, so there is no copy to read; of several, which one is sent isn't known.
    /// </summary>
    private static ClaimReading Sent(ClaimContext context, IElement message)
    {
        var copies = context.Code.TypesNamed(MessageCode.NamesOf(context.Model, message)).Where(x => x.Kind is not ("module" or "enum")).ToList();
        if (copies is not [var copy])
        {
            return ClaimReading.CantVerify("blocked", copies.Count == 0
                ? $"The code declares no type named `{message.Name}`: it sends the message's own type, so there is no copy to read."
                : $"{copies.Count} types of the code are named `{message.Name}`, so which one it sends isn't known.");
        }

        var problems = Problems(context, copy, message);
        return problems.Count == 0
            ? ClaimReading.Compared("present", copy.At, true)
            : ClaimReading.Compared("absent", copy.At, false,
                $"`{copy.Name}` ({copy.At.File}) is this application's copy of `{message.Name}`, which it sends to another application, but {string.Join("; ", problems)}. Make the copy's properties those of the message, or model what the message carries.");
    }

    /// <summary>What in a copy's own public properties isn't among the message's modelled ones, or is typed differently.</summary>
    private static List<string> Problems(ClaimContext context, TypeNode copy, IElement message)
    {
        var modelled = CarriedType.Fields(message)
            .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        foreach (var property in copy.Members.Where(x => x.Kind == "property" && x.Access == "public" && !x.IsStatic && !Contract(context.Code, copy, x.Name)))
        {
            if (!modelled.TryGetValue(property.Name, out var field))
            {
                problems.Add($"`{property.Name}` isn't one of its modelled properties");
            }
            else if (CarriedType.Unloadable(field))
            {
                continue;
            }
            else if (field.TypeReference is var sent && property.Type is { } type && !context.TypeMatches(sent, type) && !(sent.Element is { SpecializationType: "Enum" } && NameOrNumber(type)))
            {
                problems.Add($"`{property.Name}` is `{type.Text}` in the copy and `{sent.Element!.Name}{(sent.IsCollection ? "[]" : "")}` in the model");
            }
        }

        return problems;
    }

    /// <summary>
    /// The copy of a type a subscribed message carries (<see cref="CarriedType"/>): the type of its name that the copy of a
    /// carrying message names in a property, or the copy of a carrying type does, found through every subscription whose
    /// message carries it. Its properties, its bases' included, must be among the type's modelled fields, with the same
    /// types. A copy may leave fields out, as a message's copy may.
    /// </summary>
    private static ClaimReading Carried(ClaimContext context, CarriedType carried)
    {
        var type = carried.Type;
        var copies = new List<(TypeNode Copy, IElement Carrier)>();
        foreach (var subscription in carried.Subscriptions)
        {
            // A handler whose class isn't found, or that takes no copy of the message, is its own claims' finding.
            if (subscription.TypeReference.Target() is not IElement message || context.Owner(subscription) is not { } handler
                || context.LocatedOf(handler, "type.exists", Subscription.Designer) is not TypeNode handlerType
                || CopyOf(context.Code, handlerType, MessageCode.NamesOf(context.Model, message)) is not { } messageCopy)
            {
                continue;
            }

            // Down the model's fields from the message, each carried type's copy named by its carrier's copy, by the type's name.
            var seen = new HashSet<(string, TypeNode)>();
            var queue = new Queue<(IElement Element, TypeNode Copy)>([(message, messageCopy)]);
            while (queue.TryDequeue(out var current))
            {
                foreach (var next in CarriedType.Fields(current.Element).Select(CarriedType.TypeOf).OfType<IElement>().Where(x => CarriedType.Fields(x).Any()).DistinctBy(x => x.Id))
                {
                    foreach (var copy in Named(context.Code, current.Copy, next.Name))
                    {
                        if (next.Id == type.Id && copies.All(x => x.Copy != copy))
                        {
                            copies.Add((copy, current.Element));
                        }

                        if (seen.Add((next.Id, copy)))
                        {
                            queue.Enqueue((next, copy));
                        }
                    }
                }
            }
        }

        if (copies.Count == 0)
        {
            return ClaimReading.CantVerify("blocked", $"No copy of a message that carries `{type.Name}` names a type of the code called `{type.Name}`, so there is no copy to read.");
        }

        var fields = CarriedType.Fields(type).GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
        var what = type.Package?.Name is { } owner ? $"the {type.SpecializationType} of `{owner}`" : $"the {type.SpecializationType}";
        var differences = new List<string>();
        foreach (var (copy, carrier) in copies)
        {
            var problems = new List<string>();
            foreach (var property in Properties(context.Code, copy))
            {
                if (!fields.TryGetValue(property.Name, out var element))
                {
                    problems.Add($"`{property.Name}` isn't one of its fields");
                }
                else if (!CarriedType.Unloadable(element) && element.TypeReference is var field
                         && property.Type is { } propertyType && !context.TypeMatches(field, propertyType) && !(field.Element is { SpecializationType: "Enum" } && NameOrNumber(propertyType)))
                {
                    problems.Add($"`{property.Name}` is `{propertyType.Text}` in the copy and `{field.Element!.Name}{(field.IsCollection ? "[]" : "")}` in the model");
                }
            }

            if (problems.Count > 0)
            {
                differences.Add($"`{copy.Name}` ({copy.At.File}) is the copy of `{type.Name}`, {what} that `{carrier.Name}` carries, but {string.Join("; ", problems)}");
            }
        }

        var first = copies[0].Copy.At;
        var others = copies.Skip(1).Select(x => x.Copy.At);
        return differences.Count == 0
            ? ClaimReading.Compared("present", first, true).Through(others)
            : ClaimReading.Compared("absent", first, false, $"{string.Join(". ", differences)}. Make the copy's properties the fields of `{type.Name}`, or model what the message sends.").Through(others);
    }

    /// <summary>
    /// The handler's copy of a message: the type of the code of one of the message's names (<see cref="MessageCode.NamesOf"/>)
    /// that it, or a class it derives from, takes for it, in a base's type arguments (<c>IIntegrationEventHandler&lt;T&gt;</c>)
    /// or a method's parameter. Null for none.
    /// </summary>
    private static TypeNode? CopyOf(CodeGraph code, TypeNode handler, IReadOnlyCollection<string> names) =>
        new[] { handler }.Concat(code.Bases(handler))
            .SelectMany(x => x.BaseTypes.Concat(x.Members.Where(m => m.Kind == "method").SelectMany(m => m.Parameters).Select(p => p.Type).OfType<TypeRefNode>()))
            .SelectMany(Nested)
            .Where(x => names.Contains(x.Name))
            .Select(x => code.TypeFor(x, handler))
            .OfType<TypeNode>()
            .FirstOrDefault();

    /// <summary>The types of the code of a name that a copy's properties name, as their type or a type argument of it.</summary>
    private static IEnumerable<TypeNode> Named(CodeGraph code, TypeNode copy, string name) =>
        Properties(code, copy).Select(x => x.Type).OfType<TypeRefNode>()
            .SelectMany(Nested)
            .Where(x => x.Name == name)
            .Select(x => code.TypeFor(x, copy))
            .OfType<TypeNode>()
            .Distinct();

    private static IEnumerable<TypeRefNode> Nested(TypeRefNode type) => new[] { type }.Concat(type.Arguments.SelectMany(Nested));

    private static IEnumerable<MemberNode> Properties(CodeGraph code, TypeNode type) =>
        new[] { type }.Concat(code.Bases(type)).SelectMany(x => x.Members).Where(x => x.Kind == "property" && x.Access == "public" && !x.IsStatic);

    /// <summary>A type as compared: its text without nullability or whitespace.</summary>
    private static string Shown(TypeRefNode type) => type.Text.Replace(" ", "").TrimEnd('?');

    /// <summary>The message sends an enum, which the copy reads as its name or number: an enum is serialized as one or the other.</summary>
    private static bool ReadsEnum(CodeGraph code, TypeNode message, TypeRefNode sent, TypeRefNode copy) =>
        code.TypeFor(sent, message) is { Kind: "enum" } && NameOrNumber(copy);

    private static bool NameOrNumber(TypeRefNode type) => Shown(type) is "string" or "String" or "int" or "long" or "short" or "byte";
}

/// <summary>
/// Whether the code the link starts from raises its message: the method, or the code's own methods it calls, hands one on
/// (<see cref="MessageCode.HandsOn"/>), a <c>new</c> one or a value the code types as one (<see cref="MessageCode.MessagesOf"/>).
/// A command's code is the method that takes it; a handler subscription's is the handler's method that takes what it subscribes to.
/// </summary>
internal sealed class MessageLinkReader : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = MessageLink.All.Select(x => x.Kind).ToList();

    public ClaimReading? Read(ClaimContext context)
    {
        var link = MessageLink.Of(context.Kind);
        if (context.Element is not IAssociationEnd { TypeReference.Element: IElement message } end || context.Owner(end) is not { } source)
        {
            return null;
        }

        var units = MessageCode.Units(context.Code, source, context.MemberOf, context.TypeOf, context.Owner, x => MessageCode.NamesOf(context.Model, x));
        if (units.Count == 0)
        {
            return ClaimReading.CantVerify("notFound", MessageCode.NotFound(context, source, link));
        }

        var names = MessageCode.NamesOf(context.Model, message);
        var type = MessageCode.TypeOf(context.Code, (designer, element) => context.LocatedOf(element, "type.exists", designer) as TypeNode, link, message, names);
        // A publish isn't a send, nor a send a publish, on any bus: NServiceBus's, MassTransit's, MediatR's, Wolverine's.
        var calls = units.SelectMany(x => MessageCode.Raising(context.Code, x.Type, x.Member, created => MessageCode.Is(context.Code, created, x.Type, type, names))
                .Where(r => !MessageCode.IsOther(context.Code, r.In, r.Call, link)))
            .ToList();
        MessageCode.Cover(context.Code, calls.Select(x => x.Call));
        if (calls.Count > 0)
        {
            // Where the member does it: the call itself, or its call of the method that does.
            return ClaimReading.Compared("present", calls[0].Root.At, true);
        }

        var unit = units[0];
        var where = units.Count == 1 ? $"`{MessageCode.Display(unit.Type, unit.Member)}`" : $"any of {string.Join(", ", units.Select(x => $"`{MessageCode.Display(x.Type, x.Member)}`"))}";
        // A message handed on that the code doesn't say, such as a library factory's, may be this message or another.
        var supertypes = type is not null ? context.Code.Supertypes(type) : [];
        if (units.SelectMany(x => x.Member.Calls.Select(call => (x.Type, x.Member, Call: call)))
                .FirstOrDefault(x => (link.Own is not { } own || Interactions.Reach.Words(x.Call.Name).Contains(own))
                    && x.Call.Arguments.Select((a, i) => (Value: a, Index: i))
                        .Any(a => MessageCode.Untyped(context.Code, x.Type, a.Value, supertypes) && MessageCode.HandsOn(context.Code, x.Type, x.Member, x.Call, a.Index, names)))
                is { Call: { } unreadable })
        {
            return ClaimReading.CantVerify("unreadable",
                $"{where} {link.Verb} a message the code doesn't type, so it can't read whether it is `{message.Name}`.", unreadable.At);
        }

        return ClaimReading.Compared("absent", unit.Member.At, false,
                $"{MessageCode.Describe(source)} {link.Verb} `{message.Name}` in the model, but it isn't in the code: no `{message.Name}`, new or typed as one, is handed on in {where} or the code's own methods it calls ({unit.Member.At.File}). Remove the {link.Link} link if the code is right.")
            .Correcting(new ModelCorrection(ModelCorrection.RemoveLink, end.Id));
    }
}

/// <summary>
/// The diagram showing the code's messages wherever it can (user decision, 2026-11-14: "if the diagram can't reflect it,
/// it's not drift; if the diagram could reflect it and they're not in sync, it's drift"). On by default, unlike the opt-in
/// rules for other code the model doesn't describe; a Severity Overrides row can lower them.
/// <list type="bullet">
/// <item>A message type in the code must be modelled (<c>messaging/unmodelled.message</c>).</item>
/// <item>
/// A raise, publish or send in the code needs its link wherever the diagram has somewhere to draw it from
/// (<c>messaging/unmodelled.raise</c>, <c>.publish</c>, <c>.send</c>): a modelled constructor, operation, command or handler
/// subscription whose code reaches it, helpers it calls included; a method of a modelled class or service, which the
/// diagram can show as an operation; a handler of a modelled message, which it can show as a subscription. A send from code
/// the diagram can't show, such as a background router, is no drift.
/// </item>
/// </list>
/// </summary>
internal sealed class UnmodelledMessages : IDriftRule
{
    private sealed record Send(TypeNode Type, MemberNode Member, CallNode Call, TypeNode Message, IElement? Modelled);

    public string Id => "messaging/unmodelled";

    public IEnumerable<Finding> Check(RuleContext context)
    {
        var covered = context.Code.Get<CoveredCalls>()?.Calls ?? [];
        var kinds = MessageLink.All
            .Where(x => context.Model.Designers.Contains(x.Designer))
            .Select(x => (Link: x, Messages: MessageCode.Messages(context, x)))
            .Where(x => x.Messages.Types.Count > 0)
            .ToList();
        var modelled = new Dictionary<TypeNode, IElement>(ReferenceEqualityComparer.Instance);
        foreach (var (type, element) in kinds.SelectMany(x => x.Messages.Types).Where(x => x.Value is not null))
        {
            modelled.TryAdd(type, element!);
        }

        // An unmodelled message a link's finding already asks to model isn't reported again on its own.
        var asked = new HashSet<TypeNode>(ReferenceEqualityComparer.Instance);
        foreach (var (link, messages) in kinds)
        {
            var sends = Sends(context, link, messages.Types, covered);
            if (sends.Count == 0)
            {
                continue;
            }

            var reach = Reach(context, link, new HashSet<CallNode>(sends.Select(x => x.Call), ReferenceEqualityComparer.Instance));
            foreach (var send in sends)
            {
                if (Fix(context, link, send, reach, modelled) is not { } fix)
                {
                    continue;
                }

                var name = send.Message.Name;
                var text = send.Modelled is null ? $"Model the {link.Message} `{name}`, then {char.ToLowerInvariant(fix.Text[0])}{fix.Text[1..]}" : fix.Text;
                if (send.Modelled is null)
                {
                    asked.Add(send.Message);
                }

                yield return new Finding(link.Rule, link.Designer, "ModelCode", "error",
                    $"`{MessageCode.Display(send.Type, send.Member)}` {link.Verb} `{name}` ({send.Call.At.File}:{send.Call.At.Line}), which the diagram doesn't show. {text}",
                    new Anchor(File: send.Call.At.File, Line: send.Call.At.Line),
                    Against: fix.Against is { } against ? [new Anchor(Element: against.Id)] : null)
                {
                    // Only the link from a source the diagram already has to a message it already has: modelling an operation or a
                    // subscription first is a judgement of what the code is for.
                    Corrections = fix.From is { } from && send.Modelled is { } message
                        ? [new ModelCorrection(ModelCorrection.AddLink, from.Id) { Association = link.Association, Target = message.Id }]
                        : []
                };
            }
        }

        var reported = new HashSet<TypeNode>(ReferenceEqualityComparer.Instance);
        foreach (var (link, messages) in kinds)
        {
            var bases = string.Join(", ", messages.Bases.Select(x => $"`{x.Split('.')[^1]}`").Distinct(StringComparer.Ordinal));
            // A type the diagram shows as another kind of message is modelled: a request both an integration command and, by
            // what it implements, an integration event (class RunRequest : IIpcEvent, IIpcRequest<RunResponse>).
            foreach (var type in messages.Types.Where(x => x.Value is null).Select(x => x.Key).Where(x => !modelled.ContainsKey(x)))
            {
                if (context.Scope.Checks(type.At.File) && !asked.Contains(type) && reported.Add(type))
                {
                    yield return new Finding("messaging/unmodelled.message", link.Designer, "ModelCode", "error",
                        $"`{type.Name}` ({type.At.File}:{type.At.Line}) is {(link.What[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an" : "a")} {link.What} the diagram doesn't show: it has what every modelled {link.What} has ({bases}). Model the {link.Message} `{type.Name}`.",
                        new Anchor(File: type.At.File, Line: type.At.Line));
                }
            }
        }
    }

    /// <summary>Each call in checked code that hands a message on, new or typed as one, which no link claim covered.</summary>
    /// <summary>The calls that hand on a message of the link's kind and no link covers (<see cref="Unshown"/>).</summary>
    private static List<Send> Sends(RuleContext context, MessageLink link, IReadOnlyDictionary<TypeNode, IElement?> messages, IReadOnlySet<CallNode> covered)
    {
        var sends = new List<Send>();
        var seen = new HashSet<(CallNode, TypeNode)>();
        foreach (var type in context.Code.Types.Where(x => context.Scope.Checks(x.At.File)))
        {
            foreach (var member in type.Members)
            {
                foreach (var call in member.Calls.Where(x => !covered.Contains(x) && Unshown(context.Code, type, x, link, covered)))
                {
                    for (var i = 0; i < call.Arguments.Count; i++)
                    {
                        foreach (var sent in MessageCode.MessagesOf(context.Code, type, call.Arguments[i]))
                        {
                            if (MessageCode.Resolve(context.Code, sent, type, messages.Keys) is { } message
                                && !seen.Contains((call, message))
                                && MessageCode.HandsOn(context.Code, type, member, call, i, sent)
                                && seen.Add((call, message)))
                            {
                                sends.Add(new Send(type, member, call, message, messages[message]));
                            }
                        }
                    }
                }
            }
        }

        return sends;
    }

    /// <summary>
    /// Whether a call is a raise of the link's kind the diagram may not show (2026-11-24, from ClientB's API application's
    /// move onto the engine). Not when its message reaches a call a link covers: the diagram shows it at the method the link starts from,
    /// as a modelled operation that calls the modelled one that publishes. For a publish or a send, only when what it ends in
    /// (<see cref="MessageCode.Ends"/>) hands the message to a transport, or it ends in the code's own keeping, as an
    /// outbox's entry: a serializer's <c>SerializeObject(message)</c>, a list's <c>Add</c> or a log line hands it to none.
    /// A transport's method is named with the link's word, or with a word that says neither publish nor send
    /// (<see cref="MessageCode.TransportWords"/>), whose link the message's kind decides; never with the other link's word.
    /// </summary>
    private static bool Unshown(CodeGraph code, TypeNode type, CallNode call, MessageLink link, IReadOnlySet<CallNode> covered)
    {
        if (MessageCode.HandedTo(code, type, call).Any(x => covered.Contains(x.Call)))
        {
            return false;
        }

        if (link.Own is not { } own)
        {
            return true;
        }

        var ends = MessageCode.Ends(code, type, call).Select(Interactions.Reach.Words).ToList();
        return ends.Count == 0
               || ends.Any(x => x.Contains(own))
               || ends.Any(x => x.Any(MessageCode.TransportWords.Contains)) && (link.Other is not { } other || !ends.Any(x => x.Contains(other)));
    }

    /// <summary>
    /// Which modelled source's code reaches each send, the nearest: a source's own method first, then the code's own methods
    /// it calls, its class's and its collaborators', and those a library calls back (<see cref="MessageCode.Runs"/>), so a
    /// helper's send is the handler's that calls it. Whether the source's own method makes the call.
    /// </summary>
    private static Dictionary<CallNode, (IElement Source, bool Own)> Reach(RuleContext context, MessageLink link, HashSet<CallNode> sends)
    {
        var reached = new Dictionary<CallNode, (IElement Source, bool Own)>(ReferenceEqualityComparer.Instance);
        var seen = new HashSet<MemberNode>();
        var queue = new Queue<(IElement Source, TypeNode Type, MemberNode Member, bool Own)>();
        foreach (var source in Sources(context, link))
        {
            foreach (var unit in MessageCode.Units(context.Code, source, x => context.MemberOf(link.Designer, x), x => context.TypeOf(link.Designer, x), context.Model.Owner,
                         x => MessageCode.NamesOf(context.Model, x)))
            {
                if (seen.Add(unit.Member))
                {
                    queue.Enqueue((source, unit.Type, unit.Member, true));
                }
            }
        }

        while (reached.Count < sends.Count && queue.TryDequeue(out var current))
        {
            foreach (var call in current.Member.Calls)
            {
                if (sends.Contains(call))
                {
                    reached.TryAdd(call, (current.Source, current.Own));
                }

                // A method passed by name (session.OnUpdate(HandleUpdate)) runs when something else calls it back, not as part of
                // the operation that registers it, so what it raises is never asked of that operation. A modelled link from the
                // operation is still verified through it (Handings).
                if (call.IsReference)
                {
                    continue;
                }

                foreach (var body in MessageCode.Runs(context.Code, current.Type, call).Where(x => seen.Add(x.Member)))
                {
                    queue.Enqueue((current.Source, body.Type, body.Member, false));
                }
            }
        }

        return reached;
    }

    /// <summary>
    /// What the diagram draws the link's kind from: constructors, operations, commands and queries, and handlers'
    /// subscriptions, the target ends of their associations to a message, other than the message links themselves.
    /// </summary>
    private static IEnumerable<IElement> Sources(RuleContext context, MessageLink link)
    {
        var links = MessageLink.All.Select(x => x.Association).ToHashSet(StringComparer.Ordinal);
        var messages = MessageLink.All.Select(x => x.Message).ToHashSet(StringComparer.Ordinal);
        foreach (var element in context.Model.Elements(link.Designer))
        {
            if (element.SpecializationType is "Operation" or "Class Constructor" or "Command" or "Query")
            {
                yield return element;
            }

            foreach (var end in (element.AssociatedElements ?? []).Where(x => x.Association?.TargetEnd?.Id == x.Id
                         && !links.Contains(x.Association.SpecializationType)
                         && x.TypeReference.Target() is IElement { } target && messages.Contains(target.SpecializationType)))
            {
                yield return end;
            }
        }
    }

    /// <summary>
    /// Where the diagram would show the send: the fix, the element it is against, and the modelled source the link would start
    /// from, when there is one. Null when the code is nothing the diagram can show, so the send is no drift.
    /// </summary>
    private static (string Text, IElement? Against, IElement? From)? Fix(RuleContext context, MessageLink link, Send send, Dictionary<CallNode, (IElement Source, bool Own)> reach, IReadOnlyDictionary<TypeNode, IElement> modelled)
    {
        var name = send.Message.Name;
        if (reach.TryGetValue(send.Call, out var reached))
        {
            return ($"Add a {link.Link} link to `{name}` from {Name(context, reached.Source)}{(reached.Own ? "" : ", whose code calls this")}.",
                reached.Source is IAssociationEnd ? context.Model.Owner(reached.Source) : reached.Source, reached.Source);
        }

        if (context.ElementOf(send.Type) is { } owner && owner.Designer == link.Designer && owner.Element.SpecializationType is "Class" or "Service")
        {
            var member = send.Member.Kind == "constructor" ? "the constructor" : $"`{send.Member.Name}`";
            return ($"Model {member} on `{owner.Element.Name}`, then add a {link.Link} link from it to `{name}`.", owner.Element, null);
        }

        // A type another designer's element models (a User Interface store a TypeScript renderer is) is that designer's to state,
        // so this designer is never asked to model it as a handler.
        var elsewhere = context.ElementOf(send.Type) is { } located && located.Designer != link.Designer;
        if (link.Designer == "Services" && !elsewhere
            && send.Member.Parameters.Select(x => x.Type is { } type ? context.Code.TypeFor(type, send.Type) : null).FirstOrDefault(x => x is not null && modelled.ContainsKey(x)) is { } handled)
        {
            return ($"Model `{send.Type.Name}` as a handler of `{handled.Name}`, then add a {link.Link} link to `{name}` from its subscription.", modelled[handled], null);
        }

        return null;
    }

    /// <summary>A link source as a finding names it.</summary>
    private static string Name(RuleContext context, IElement source) => source switch
    {
        IAssociationEnd => MessageCode.Describe(source),
        { SpecializationType: "Class Constructor" } => $"`{context.Model.Owner(source)?.Name}`'s constructor",
        { SpecializationType: "Operation" } => $"`{context.Model.Owner(source)?.Name}.{source.Name}`",
        _ => $"`{source.Name}`"
    };
}

/// <summary>The calls a link claim read as raising its message, so the rule for unmodelled ones passes over them.</summary>
internal sealed class CoveredCalls
{
    public HashSet<CallNode> Calls { get; } = new(ReferenceEqualityComparer.Instance);
}

/// <summary>
/// The types of the code that are messages of a kind of link, each with its modelled element, or null for one the model
/// doesn't have; and what every modelled one derives from or implements, which made the others messages.
/// </summary>
internal sealed record MessageTypes(IReadOnlyDictionary<TypeNode, IElement?> Types, IReadOnlyCollection<string> Bases);

/// <summary>
/// The code's own methods each call reaches (<see cref="MessageCode.Bodies"/>) and runs (<see cref="MessageCode.Runs"/>),
/// and the calls its arguments are handed to (<see cref="MessageCode.HandedTo"/>) and end in (<see cref="MessageCode.Ends"/>):
/// each is the code's alone, found once and kept with the read.
/// </summary>
internal sealed class BodiesOf : IKeptWithCode
{
    public Dictionary<CallNode, IReadOnlyList<(TypeNode Type, MemberNode Member)>> Calls { get; } = new(ReferenceEqualityComparer.Instance);

    public Dictionary<CallNode, IReadOnlyList<(TypeNode Type, MemberNode Member)>> Runs { get; } = new(ReferenceEqualityComparer.Instance);

    public Dictionary<CallNode, IReadOnlyList<(TypeNode Type, CallNode Call)>> HandedTo { get; } = new(ReferenceEqualityComparer.Instance);

    public Dictionary<CallNode, IReadOnlyList<string>> Ends { get; } = new(ReferenceEqualityComparer.Instance);
}

/// <summary>Reading the code for messages, shared by the claims and the rule.</summary>
internal static class MessageCode
{
    /// <summary>
    /// The code a link starts from: a constructor's or operation's located member; for a command or query, the methods that
    /// take it; for a handler's subscription, the handler's methods that take what it subscribes to.
    /// </summary>
    /// <param name="memberOf">The member an element's existence claim located.</param>
    /// <param name="typeOf">The type an element's existence claim located.</param>
    /// <param name="owner">What an element is a member of: for a subscription, its handler.</param>
    /// <param name="names">The names a subscribed message's type may have (<see cref="NamesOf"/>); its own name alone when null.</param>
    public static IReadOnlyList<(TypeNode Type, MemberNode Member)> Units(CodeGraph code, IElement source, Func<IElement, MemberNode?> memberOf, Func<IElement, TypeNode?> typeOf, Func<IElement, IElement?> owner,
        Func<IElement, IReadOnlyCollection<string>>? names = null)
    {
        if (source is IAssociationEnd subscription)
        {
            return subscription.TypeReference.Target() is IElement handled
                ? Handlers(code, owner(subscription) is { } handler ? typeOf(handler) : null, owner(subscription)?.Name, names?.Invoke(handled) ?? [handled.Name])
                : [];
        }

        if (source.SpecializationType is "Command" or "Query")
        {
            return Handlers(code, null, null, [typeOf(source)?.Name ?? source.Name]);
        }

        // A Minimal API lambda is no type's member: it runs in its router's, the type its service located.
        return memberOf(source) is { } member && (Declaring(code, member) ?? (owner(source) is { } service ? typeOf(service) : null)) is { } type ? [(type, member)] : [];
    }

    /// <summary>
    /// The methods that take a message: in the handler's type the model's handler located, else in a type of its name (several
    /// services may each have an OrderStatusChangedToPaidIntegrationEventHandler), otherwise anywhere. A located handler's
    /// code is its own type: with no method there taking the message, the ones that make it from what the handler receives
    /// (<see cref="Makes"/>), and none elsewhere. A method elsewhere that takes a type of the message's name is other code: a
    /// migrated application's data service took its entity of a library message's name, and the move removed the handler's
    /// true sends as missing from it.
    /// </summary>
    private static IReadOnlyList<(TypeNode Type, MemberNode Member)> Handlers(CodeGraph code, TypeNode? located, string? handler, IReadOnlyCollection<string> message)
    {
        if (located is not null)
        {
            var taking = located.Members.Where(m => m.Kind == "method" && m.Parameters.Any(p => p.Type is { } x && Mentions(x, message))).ToList();
            return (taking.Count > 0 ? taking : located.Members.Where(m => Makes(m, x => message.Contains(x.Name))).ToList()).Select(m => (located, m)).ToList();
        }

        var all = code.Types
            .SelectMany(t => t.Members.Where(m => m.Kind == "method" && m.Parameters.Any(p => p.Type is { } x && Mentions(x, message))).Select(m => (Type: t, Member: m)))
            .ToList();
        var own = all.Where(x => x.Type == located).ToList();
        if (own.Count == 0)
        {
            own = all.Where(x => x.Type.Name == handler).ToList();
        }

        return own.Count > 0 ? own : all;
    }

    private static bool Mentions(TypeRefNode type, IReadOnlyCollection<string> names) => names.Contains(type.Name) || type.Arguments.Any(x => Mentions(x, names));

    /// <summary>
    /// The names a message's type may have in the code: its own, then with each suffix the Services (or, for a Domain Event,
    /// Domain) conventions give its kind (<see cref="ModelContext.CodeNames"/>): Message <c>CustomerCreated</c> is
    /// <c>CustomerCreatedEvent</c> in an application whose code names its kind.
    /// </summary>
    public static IReadOnlyList<string> NamesOf(ModelContext model, IElement message) =>
        model.CodeNames(message.SpecializationType == "Domain Event" ? "Domain" : Subscription.Designer, message);

    /// <summary>
    /// A method that makes the message from what it receives, by a call given it as a type argument: a deserializer's
    /// (<c>JsonConvert.DeserializeObject&lt;ApplicationPack&gt;(json)</c>, <c>args.Message.Body.ToObjectFromJson&lt;T&gt;()</c>), as a
    /// queue consumer that the framework hands only the raw message does; or one whose result the code declares as the message
    /// (a service worker's push handler: <c>const payload: PushPayload = event.data!.json()</c>). A call handed the message's
    /// class as a value (<see cref="ClassNamed"/>) names it as a type argument does: an event aggregator's
    /// <c>hub.subscribe(PlaceOrder, () =&gt; ...)</c> in TypeScript or Python, Java's <c>bus.subscribe(PlaceOrder.class, ...)</c>,
    /// C#'s <c>Subscribe(typeof(PlaceOrder), ...)</c>.
    /// </summary>
    public static bool Makes(MemberNode member, Func<TypeRefNode, bool> isMessage) =>
        member.Kind is "method" or "constructor" && member.Calls.Any(c => c.TypeArguments.Any(isMessage) || c.Declared is { } declared && isMessage(declared)
            || c.Arguments.Any(a => ClassNamed(a) is { } named && isMessage(named)));

    /// <summary>
    /// The class a value names as a value, not an instance of it: C#'s <c>typeof(PlaceOrder)</c> and Java's
    /// <c>PlaceOrder.class</c> (their readers' type literal), TypeScript's and Python's bare <c>PlaceOrder</c> or
    /// <c>Events.PlaceOrder</c>. Null for anything else, a local, parameter, other literal, call or lambda included.
    /// </summary>
    private static TypeRefNode? ClassNamed(ValueNode value)
    {
        if (value.Literal is { Kind: "type", Type: { } type })
        {
            return type;
        }

        if (value.Literal is not null || value.Call is not null || value.Function is not null || value.Local is not null || value.Parameter is not null
            || value.Creations.Count > 0)
        {
            return null;
        }

        var text = value.Text;
        var parts = text.Split('.');
        if (parts.Any(x => x.Length == 0 || !(char.IsLetter(x[0]) || x[0] is '_' or '$') || !x.All(c => char.IsLetterOrDigit(c) || c is '_' or '$'))
            || !char.IsUpper(parts[^1][0]))
        {
            return null;
        }

        return new TypeRefNode { Text = text, Name = parts[^1], QualifiedName = text };
    }

    /// <summary>
    /// Each member's type: the first in the graph whose members include it, by the record's equality as a list's
    /// <c>Contains</c> finds it, found once per run rather than by scanning every type's members for each element.
    /// </summary>
    private sealed class DeclaringTypes : IKeptWithCode
    {
        public required Dictionary<MemberNode, TypeNode> Of { get; init; }
    }

    private static TypeNode? Declaring(CodeGraph code, MemberNode member)
    {
        if (code.Get<DeclaringTypes>() is not { } known)
        {
            var of = new Dictionary<MemberNode, TypeNode>();
            foreach (var type in code.Types)
            {
                foreach (var each in type.Members)
                {
                    of.TryAdd(each, type);
                }
            }

            code.Set(known = new DeclaringTypes { Of = of });
        }

        return known.Of.GetValueOrDefault(member);
    }

    public static string NotFound(ClaimContext context, IElement source, MessageLink link) => source is IAssociationEnd subscription
        ? $"No method takes `{subscription.TypeReference.Target()?.Name}`, so what `{context.Owner(subscription)?.Name}` {link.Verb} can't be read."
        : $"No method takes `{source.Name}`, so what its handler {link.Verb} can't be read.";

    /// <summary>
    /// The calls in the method, or in the code's own methods it calls (transitively), that hand a message on (<see cref="MessagesOf"/>),
    /// each with the method's own call that leads to it: itself, or its call of the method that does. A method does what the
    /// methods it delegates to do, its type's and its collaborators' alike, and those a library it hands an object to calls
    /// back (<see cref="Runs"/>): a handler that has a helper send.
    /// The method itself hands on a message it takes, as a parameter, from outside the code: an action's request body passed to
    /// the logic that sends it (<c>_orderLogic.SubmitOrderAsync(order)</c>). A method it calls doesn't: its caller handed it in,
    /// and the caller's call is the one that hands it on (<see cref="HandsOn(CodeGraph, TypeNode, MemberNode, CallNode, int, TypeRefNode)"/>).
    /// </summary>
    /// <returns>Each raising call, the call in the member that leads to it, and the type whose method makes it.</returns>
    public static IEnumerable<(CallNode Root, CallNode Call, TypeNode In)> Raising(CodeGraph code, TypeNode type, MemberNode member, Func<TypeRefNode, bool> isMessage)
    {
        foreach (var handing in Handings(code, type, member))
        {
            if (handing.Arguments.Any(a => a.Messages.Any(c => isMessage(c) && HandsOn(code, handing.In, handing.Member, handing.Call, a.Index, c))))
            {
                yield return (handing.Root, handing.Call, handing.In);
            }
        }
    }

    /// <summary>
    /// A call in what a unit reaches that hands an argument which may be a message on (<see cref="MessagesOf"/>), with the
    /// unit's own call that leads to it, the type and method it is in, and each such argument's place and the messages it may be.
    /// </summary>
    private sealed record Handing(CallNode Root, CallNode Call, TypeNode In, MemberNode Member, IReadOnlyList<(int Index, IReadOnlyList<TypeRefNode> Messages)> Arguments);

    /// <summary>Each unit's <see cref="Handing"/>s, in the order <see cref="Raising"/> meets them, found once per run.</summary>
    private sealed class HandingsOf : IKeptWithCode
    {
        public Dictionary<(TypeNode Type, MemberNode Member), IReadOnlyList<Handing>> Of { get; } = [];
    }

    /// <summary>
    /// What the method, and the code's own methods it calls in turn, hand on that may be a message, nearest first: the walk
    /// and the types each argument may be are the same whatever message a link names, so they are worked out once per unit and
    /// run, and each link only tests its message against them. A handler's code reached by a hundred links is walked once.
    /// </summary>
    private static IReadOnlyList<Handing> Handings(CodeGraph code, TypeNode type, MemberNode member)
    {
        if (code.Get<HandingsOf>() is not { } known)
        {
            code.Set(known = new HandingsOf());
        }

        if (known.Of.TryGetValue((type, member), out var found))
        {
            return found;
        }

        var handings = new List<Handing>();
        // A method is walked once for each object it runs on (Self): an inherited method runs the overrides of each type that inherits it.
        var seen = new HashSet<(MemberNode, TypeNode)> { (member, type) };
        var queue = new Queue<(TypeNode Type, MemberNode Member, CallNode? Root, TypeNode Self)>([(type, member, null, type)]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var call in current.Member.Calls)
            {
                var root = current.Root ?? call;
                var own = current.Root is null;
                var arguments = call.Arguments.Select((x, i) => (Index: i, Messages: (IReadOnlyList<TypeRefNode>)MessagesOf(code, current.Type, x, own).ToList()))
                    .Where(x => x.Messages.Count > 0)
                    .ToList();
                if (arguments.Count > 0)
                {
                    handings.Add(new Handing(root, call, current.Type, current.Member, arguments));
                }

                foreach (var reached in Runs(code, current.Type, call))
                {
                    var self = SelfOf(code, current.Type, current.Self, call, reached.Type);
                    // A call on the object itself, not through base, runs the object's own override: an inherited SaveIfChanged
                    // calling OnSaved runs Order's OnSaved when the object is an Order.
                    var body = call.Receiver is null or "this" ? Dispatched(code, self, reached) : reached;
                    if (seen.Add((body.Member, self)))
                    {
                        queue.Enqueue((body.Type, body.Member, root, self));
                    }
                }
            }
        }

        return known.Of[(type, member)] = handings;
    }

    /// <summary>
    /// The object a reached method runs on, as a type: the walk's own object for a call on itself (unqualified, <c>this.</c>,
    /// or C#'s <c>base.</c> and Java's and TypeScript's <c>super.</c>) when the method is its type's or inherited by it; for a
    /// call on another object, that object's type when the code gives it and the method is its or inherited by it; else the
    /// type declaring the method.
    /// </summary>
    private static TypeNode SelfOf(CodeGraph code, TypeNode from, TypeNode self, CallNode call, TypeNode declaring)
    {
        if (call.Receiver is null or "this" or "base" or "super")
        {
            return Inherits(code, self, declaring) ? self : declaring;
        }

        return call.ReceiverType is { } written && code.TypeFor(written, from) is { } receiver && Inherits(code, receiver, declaring) ? receiver : declaring;
    }

    /// <summary>The type is the other, or derives from it.</summary>
    private static bool Inherits(CodeGraph code, TypeNode type, TypeNode other) => type == other || code.Bases(type).Contains(other);

    /// <summary>
    /// The method a virtual call runs on an object of type <paramref name="self"/>: the override nearest that type, of the
    /// reached method's name and parameter count, with a body; the reached method itself when none overrides it.
    /// </summary>
    private static (TypeNode Type, MemberNode Member) Dispatched(CodeGraph code, TypeNode self, (TypeNode Type, MemberNode Member) reached)
    {
        if (self == reached.Type)
        {
            return reached;
        }

        foreach (var type in new[] { self }.Concat(code.Bases(self)))
        {
            if (type == reached.Type)
            {
                break;
            }

            if (type.Members.FirstOrDefault(x => x.Kind == "method" && x.Name == reached.Member.Name && x.Parameters.Count == reached.Member.Parameters.Count
                                                 && x.Modifiers.Contains("override") && HasBody(type, x)) is { } overriding)
            {
                return (type, overriding);
            }
        }

        return reached;
    }

    /// <summary>
    /// The messages a value can be, as types: what it creates (<see cref="Created"/>), and the type the code gives it, unless it
    /// is the method's own parameter, whose message its caller handed in. <c>context.SendLocal(nextMessage)</c> sends what
    /// <c>var nextMessage = await router.NextAsync(...)</c> types it as, <c>context.SendLocal(outputs.SendEmail)</c> the
    /// property's type.
    /// </summary>
    /// <param name="parameters">
    /// A parameter is the type it is declared as, too: the method takes its message from outside the code, so no caller of the
    /// code's own hands it in (<see cref="Raising"/>).
    /// </param>
    public static IEnumerable<TypeRefNode> MessagesOf(CodeGraph code, TypeNode from, ValueNode value, bool parameters = false)
    {
        var seen = new HashSet<TypeRefNode>(ReferenceEqualityComparer.Instance);
        foreach (var creation in Created(code, from, value))
        {
            if (seen.Add(creation.Type))
            {
                yield return creation.Type;
            }
        }

        if (!value.IsKnown || !parameters && FromParameter(value, 0))
        {
            yield break;
        }

        foreach (var type in value.Types.Where(seen.Add))
        {
            yield return type;
        }
    }

    /// <summary>The value is a parameter of its unit, or a local given one.</summary>
    private static bool FromParameter(ValueNode value, int depth) =>
        value.Parameter is not null || depth < 3 && value.Given.Any(x => FromParameter(x, depth + 1));

    /// <summary>
    /// The messages a value creates: a creation, each message the code's own method it is the result of can return, through
    /// the methods that method returns the result of in turn, and what a local is given. <c>AddDomainEvent(StatusChanged())</c>
    /// raises each event <c>StatusChanged()</c> returns, whichever branch returns it: a link says what the code can do, not
    /// what it always does.
    /// </summary>
    public static IEnumerable<CreationNode> Created(CodeGraph code, TypeNode from, ValueNode value) => Created(code, from, value, 0);

    private static IEnumerable<CreationNode> Created(CodeGraph code, TypeNode from, ValueNode value, int depth)
    {
        foreach (var creation in value.Creations)
        {
            yield return creation;
        }

        if (depth >= 3)
        {
            yield break;
        }

        if (value.Call is not { } call)
        {
            // A local, or a conditional: what each of its values creates (var next = await router.NextAsync(message)).
            foreach (var creation in value.Given.SelectMany(x => Created(code, from, x, depth + 1)))
            {
                yield return creation;
            }

            yield break;
        }

        foreach (var body in Bodies(code, from, call))
        {
            foreach (var creation in (body.Member.Body?.Returns ?? []).SelectMany(x => Created(code, body.Type, x, depth + 1)))
            {
                yield return creation;
            }
        }
    }

    /// <summary>
    /// The value may be a message the code doesn't say: a type the code doesn't give, or one the message derives from or
    /// implements, such as a library factory's <c>INotification</c>. The result of the code's own method is what that
    /// method returns (<see cref="Created"/>), so a helper that returns other messages says it isn't this one; a local is
    /// what it is given.
    /// </summary>
    /// <param name="supertypes">What the message derives from or implements (<see cref="CodeGraph.Supertypes"/>).</param>
    public static bool Untyped(CodeGraph code, TypeNode from, ValueNode value, IReadOnlyCollection<string> supertypes) => Untyped(code, from, value, supertypes, 0);

    private static bool Untyped(CodeGraph code, TypeNode from, ValueNode value, IReadOnlyCollection<string> supertypes, int depth)
    {
        if (depth < 3 && value.Call is { } call && Bodies(code, from, call) is { Count: > 0 } bodies)
        {
            return bodies.Any(x => (x.Member.Body?.Returns ?? []).Any(r => Untyped(code, x.Type, r, supertypes, depth + 1)));
        }

        if (depth < 3 && value.Call is null && value.Creations.Count == 0 && value.Given.Count > 0)
        {
            return value.Given.Any(x => Untyped(code, from, x, supertypes, depth + 1));
        }

        return !value.IsKnown || value.Types.Any(x => code.TypeFor(x, from) is { } type
            ? supertypes.Contains(type.Namespace.Length > 0 ? $"{type.Namespace}.{type.Name}" : type.Name)
            : supertypes.Contains(x.QualifiedName) || supertypes.Contains(x.Name));
    }

    /// <summary>
    /// The call hands the message it is given as an argument on, out of the code. A library's method (a bus, an outbox, the
    /// list behind an entity base's <c>AddDomainEvent</c>) takes it. A method of the code takes it on only when its body does
    /// with the parameter it binds to (<see cref="Passes"/>): one that only reads it processes it in place
    /// (<c>Archive(new OrderShipped(id))</c> that logs its fields), and is no raise. Nor is a call in what a method
    /// returns when the method returns the message: it builds it for its caller (<c>return Task.FromResult(message)</c>).
    /// </summary>
    public static bool HandsOn(CodeGraph code, TypeNode type, MemberNode member, CallNode call, int argument, TypeRefNode message) =>
        HandsOn(code, type, member, call, argument, [message.Name]);

    /// <inheritdoc cref="HandsOn(CodeGraph, TypeNode, MemberNode, CallNode, int, TypeRefNode)"/>
    /// <param name="message">The names the message's type may have (<see cref="NamesOf"/>).</param>
    public static bool HandsOn(CodeGraph code, TypeNode type, MemberNode member, CallNode call, int argument, IReadOnlyCollection<string> message) =>
        HandsOn(code, type, member, call, argument, message, new HashSet<MemberNode>(ReferenceEqualityComparer.Instance));

    private static bool HandsOn(CodeGraph code, TypeNode type, MemberNode member, CallNode call, int argument, IReadOnlyCollection<string> message, HashSet<MemberNode> seen)
    {
        if (member.Type is { } returns && Mentions(returns, message) && (member.Body?.Returns ?? []).Any(x => x.At.Contains(call.At)))
        {
            return false;
        }

        var bodies = Bodies(code, type, call).ToList();
        return bodies.Count == 0 || bodies.Any(x => seen.Add(x.Member) && ParameterAt(x.Member, argument) is { } parameter && Passes(code, x.Type, x.Member, parameter, message, seen));
    }

    /// <summary>
    /// The method hands its parameter on: to a call that hands it on, into something it creates, such as an outbox's entry
    /// (<c>new IntegrationEventLogEntry(@event, transactionId)</c>), or into what it keeps (<c>_events = [.._events, item]</c>).
    /// </summary>
    private static bool Passes(CodeGraph code, TypeNode type, MemberNode member, ParameterNode parameter, IReadOnlyCollection<string> message, HashSet<MemberNode> seen) =>
        member.Creations.Any(x => x.Arguments.Concat(x.Initializers.Select(i => i.Value)).Any(v => Names(v, parameter, 0)))
        || (member.Body?.Assignments ?? []).Any(x => Names(x.Value, parameter, 0))
        || member.Calls.Any(call => call.Arguments.Select((x, i) => (Value: x, Index: i)).Any(a => Names(a.Value, parameter, 0) && HandsOn(code, type, member, call, a.Index, message, seen)));

    /// <summary>The value is the parameter, a local given it, or a collection of it.</summary>
    private static bool Names(ValueNode value, ParameterNode parameter, int depth) =>
        ReferenceEquals(value.Parameter, parameter)
        || depth < 3 && value.Given.Concat(value.Items).Any(x => Names(x, parameter, depth + 1));

    /// <summary>The parameter an argument binds to, by position; the last takes any after it (<c>params</c>).</summary>
    private static ParameterNode? ParameterAt(MemberNode member, int argument)
    {
        var parameters = member.Body?.Parameters is { Count: > 0 } own ? own : member.Parameters;
        return argument < parameters.Count ? parameters[argument] : parameters.Count > 0 && parameters[^1].Type is { IsArray: true } ? parameters[^1] : null;
    }

    /// <summary>
    /// The code's own methods a call reaches, with their bodies: its type's, inherited ones included, or, through what it is
    /// called on, a collaborator's (<c>_packer.Pack(...)</c>). A method an interface or abstract method stands for is each
    /// implementation's the code has. None for a library's method. A method passed on as a value (<c>GetCacheData(key,
    /// gradeBO.GetGradeDifferences)</c>) is one that runs, as <c>CallsFrom</c> has it, so a reference reaches its method too.
    /// Found once per call and run.
    /// </summary>
    public static IReadOnlyList<(TypeNode Type, MemberNode Member)> Bodies(CodeGraph code, TypeNode from, CallNode call)
    {
        if (code.Get<BodiesOf>() is not { } known)
        {
            code.Set(known = new BodiesOf());
        }

        if (!known.Calls.TryGetValue(call, out var bodies))
        {
            known.Calls[call] = bodies = FindBodies(code, from, call).ToList();
        }

        return bodies;
    }

    /// <summary>
    /// The code's own methods a call runs: the ones it reaches (<see cref="Bodies"/>), and for a library's call, the ones the
    /// library can call back on what it is handed (2026-11-25, from a migrated NServiceBus application clean under
    /// Common.Drift v1). A library calls back an object only through a type it knows, so of each code type an argument is,
    /// those are its explicit implementations of an interface the code doesn't declare (<see cref="MemberNode.Implements"/>):
    /// <c>sync.SyncDirectory(uri, path, this)</c> runs the class's <c>IProgress&lt;FileSyncProgress&gt;.Report</c>,
    /// as <c>Task.Run(() =&gt; Download())</c> runs <c>Download</c>. For what a method does, not what a call gives back, so a
    /// call's result (<see cref="Created"/>) and where it ends (<see cref="Ends"/>) stay with <see cref="Bodies"/>.
    /// </summary>
    public static IReadOnlyList<(TypeNode Type, MemberNode Member)> Runs(CodeGraph code, TypeNode from, CallNode call)
    {
        var bodies = Bodies(code, from, call);
        if (bodies.Count > 0 || call.IsReference || call.Arguments.Count == 0)
        {
            return bodies;
        }

        var known = code.Get<BodiesOf>()!;
        if (!known.Runs.TryGetValue(call, out var callbacks))
        {
            known.Runs[call] = callbacks = Callbacks(code, from, call).Distinct().ToList();
        }

        return callbacks;
    }

    private static IEnumerable<(TypeNode Type, MemberNode Member)> Callbacks(CodeGraph code, TypeNode from, CallNode call)
    {
        foreach (var handed in call.Arguments.SelectMany(x => x.Types).Select(x => code.TypeFor(x, from)).OfType<TypeNode>())
        {
            foreach (var type in new[] { handed }.Concat(code.Bases(handed)))
            {
                foreach (var member in type.Members.Where(x => x.Kind == "method" && x.Implements is { } implements && code.TypeFor(implements, type) is null && HasBody(type, x)))
                {
                    yield return (type, member);
                }
            }
        }
    }

    private static IEnumerable<(TypeNode Type, MemberNode Member)> FindBodies(CodeGraph code, TypeNode from, CallNode call)
    {
        // A reference has no arguments of its own: it reaches any overload.
        IReadOnlyList<CallTarget> targets = code.Targets(call.Name, call.Receiver, call.ReceiverType, call.IsReference ? null : call.Arguments.Count, from);
        // A TypeScript interface's property typed by a function (send: (message: Message) => void) is a method to call too.
        if (targets.Count == 0 && call.ReceiverType is { } receiver && code.TypeFor(receiver, from) is { } on
            && code.MembersOf(on).FirstOrDefault(x => x.Name == call.Name && x.Kind is "property" or "field" && x.Type is { IsFunction: true }) is { } signature)
        {
            targets = [new CallTarget(on, signature)];
        }

        foreach (var target in targets)
        {
            if (HasBody(target.Type, target.Member))
            {
                yield return (target.Type, target.Member);
                continue;
            }

            // Each implementation's method, its own or one it inherits from a base of the code's own.
            var method = target.Member.Kind == "method";
            foreach (var implementation in Implementations(code, target.Type))
            {
                foreach (var (type, member) in new[] { implementation }.Concat(code.Bases(implementation))
                             .SelectMany(t => t.Members.Where(x => x.Name == target.Member.Name && HasBody(t, x)
                                                                  && (method ? x.Kind == "method" && x.Parameters.Count == target.Member.Parameters.Count : x.Kind is "method" or "property" or "field"))
                                 .Select(x => (t, x)))
                             .Take(1))
                {
                    yield return (type, member);
                }
            }
        }
    }

    /// <summary>
    /// The words a transport's method is named with that hand a message on without saying whether it publishes or sends
    /// (user decision, 2026-11-24): Kafka's <c>Produce</c>, Azure Service Bus's <c>ScheduleMessageAsync</c>, a house bus's
    /// <c>Dispatch</c>. Which link it is comes from the message: an integration event's is a publish, a command's a send.
    /// </summary>
    public static readonly IReadOnlyCollection<string> TransportWords = new HashSet<string>(StringComparer.Ordinal) { "produce", "schedule", "dispatch" };

    /// <summary>
    /// Whether a raise is the other kind of link's, by the library calls it ends in (<see cref="Ends"/>): one named with the
    /// other link's word (<c>Publish</c> for a send) and none with this link's. A call through the code's own wrapper is what
    /// the wrapper does: ClientB's <c>_sender.SendAsync(message, session)</c> publishes, as its body is
    /// <c>session.Publish(message)</c>.
    /// </summary>
    public static bool IsOther(CodeGraph code, TypeNode type, CallNode call, MessageLink link)
    {
        if (link.Other is not { } other)
        {
            return false;
        }

        var ends = Ends(code, type, call).Select(Interactions.Reach.Words).ToList();
        return ends.Any(x => x.Contains(other)) && (link.Own is not { } own || !ends.Any(x => x.Contains(own)));
    }

    /// <summary>
    /// The names of the library calls a call's arguments end in: the call itself when it is a library's, else those of
    /// <see cref="HandedTo"/>. None when the code's own methods keep what they are given rather than call a library with it,
    /// as an outbox's entry is kept. Found once per call, as <see cref="Bodies"/> is.
    /// </summary>
    public static IReadOnlyList<string> Ends(CodeGraph code, TypeNode type, CallNode call)
    {
        var known = Known(code);
        if (!known.Ends.TryGetValue(call, out var ends))
        {
            known.Ends[call] = ends = Bodies(code, type, call).Count == 0
                ? [call.Name]
                : HandedTo(code, type, call).Where(x => Bodies(code, x.Type, x.Call).Count == 0).Select(x => x.Call.Name).Distinct(StringComparer.Ordinal).ToList();
        }

        return ends;
    }

    /// <summary>
    /// The calls a call's arguments are handed to through the code's own methods it reaches, at any depth, each with the type
    /// whose method makes it: <c>Submit(message)</c> reaches the <c>session.Publish(message)</c> in <c>Submit</c>. Found once
    /// per call, as <see cref="Bodies"/> is.
    /// </summary>
    public static IReadOnlyList<(TypeNode Type, CallNode Call)> HandedTo(CodeGraph code, TypeNode type, CallNode call)
    {
        var known = Known(code);
        if (!known.HandedTo.TryGetValue(call, out var handed))
        {
            known.HandedTo[call] = handed = FindHandedTo(code, type, call);
        }

        return handed;
    }

    private static BodiesOf Known(CodeGraph code)
    {
        if (code.Get<BodiesOf>() is not { } known)
        {
            code.Set(known = new BodiesOf());
        }

        return known;
    }

    private static List<(TypeNode Type, CallNode Call)> FindHandedTo(CodeGraph code, TypeNode type, CallNode call)
    {
        var found = new List<(TypeNode Type, CallNode Call)>();
        var seen = new HashSet<MemberNode>(ReferenceEqualityComparer.Instance);
        var queue = new Queue<(TypeNode Type, CallNode Call)>([(type, call)]);
        while (queue.TryDequeue(out var current))
        {
            foreach (var body in Bodies(code, current.Type, current.Call).Where(x => seen.Add(x.Member)))
            {
                var parameters = (body.Member.Body?.Parameters is { Count: > 0 } own ? own : body.Member.Parameters).ToList();
                foreach (var inner in body.Member.Calls.Where(x => x.Arguments.Any(a => parameters.Any(p => Names(a, p, 0)))))
                {
                    found.Add((body.Type, inner));
                    queue.Enqueue((body.Type, inner));
                }
            }
        }

        return found;
    }

    /// <summary>An interface's or an abstract method has no body of its own, whatever unit the reader gives it.</summary>
    private static bool HasBody(TypeNode type, MemberNode member) =>
        member.Body is not null && type.Kind != "interface" && !member.Modifiers.Contains("abstract");

    private static IEnumerable<TypeNode> Implementations(CodeGraph code, TypeNode type) => code.ImplementationsOf(type).Where(x => x.Kind is not "interface");

    public static void Cover(CodeGraph code, IEnumerable<CallNode> calls)
    {
        if (code.Get<CoveredCalls>() is not { } covered)
        {
            code.Set(covered = new CoveredCalls());
        }

        covered.Calls.UnionWith(calls);
    }

    /// <summary>
    /// The type handed on is the message: the type the model's element is in the code, or one of its names (<see cref="NamesOf"/>).
    /// Services each keep their own copy of a message they share, so a copy of the name is the message too.
    /// </summary>
    public static bool Is(CodeGraph code, TypeRefNode sent, TypeNode from, TypeNode? message, IReadOnlyCollection<string> names) =>
        Resolved(code, sent, from) is { } type ? type == message || names.Contains(type.Name) : names.Contains(sent.Name);

    /// <summary>
    /// The code's type a type handed on is, from where it is handed on, resolved once per run: every link of a kind tests the
    /// same handings (<see cref="Handings"/>), so each would resolve the same types again.
    /// </summary>
    private static TypeNode? Resolved(CodeGraph code, TypeRefNode sent, TypeNode from)
    {
        if (code.Get<ResolvedSent>() is not { } known)
        {
            code.Set(known = new ResolvedSent());
        }

        if (!known.Of.TryGetValue((sent, from), out var type))
        {
            known.Of[(sent, from)] = type = code.TypeFor(sent, from);
        }

        return type;
    }

    private sealed class ResolvedSent : IKeptWithCode
    {
        public Dictionary<(TypeRefNode Sent, TypeNode From), TypeNode?> Of { get; } = new(SentFrom.Instance);
    }

    /// <summary>Compares the nodes by reference, as the graph's nodes are compared.</summary>
    private sealed class SentFrom : IEqualityComparer<(TypeRefNode Sent, TypeNode From)>
    {
        public static readonly SentFrom Instance = new();

        public bool Equals((TypeRefNode Sent, TypeNode From) x, (TypeRefNode Sent, TypeNode From) y) => ReferenceEquals(x.Sent, y.Sent) && ReferenceEquals(x.From, y.From);

        public int GetHashCode((TypeRefNode Sent, TypeNode From) key) =>
            HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.Sent), System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key.From));
    }

    /// <summary>
    /// The messages the code can raise for a kind of link: each modelled one, as its existence claim located it or by name,
    /// and every other type of the code that has what all the modelled ones derive from or implement, such as
    /// <c>INotification</c>, with what that is. With no modelled message there is nothing to learn from, and none.
    /// </summary>
    public static MessageTypes Messages(RuleContext context, MessageLink link)
    {
        var messages = new Dictionary<TypeNode, IElement?>(ReferenceEqualityComparer.Instance);
        // Another application's messages: its referenced package's, and those this application's subscriptions, publishes and
        // sends reach (from an element, or a handler's subscription), which is all the Software Factory gives of them when it
        // doesn't hand the package over. A subscriber's copy is then its message.
        var subscribed = new List<IElement>();
        if (context.Model.Designers.Contains(Subscription.Designer))
        {
            var raises = MessageLink.All.Where(x => x.Designer == Subscription.Designer).Select(x => x.Association).ToList();
            foreach (var element in context.Model.Elements(Subscription.Designer))
            {
                foreach (var subscription in Subscription.Associations.SelectMany(a => context.Model.Links(element, a)))
                {
                    subscribed.Add(subscription.Target);
                    subscribed.AddRange(raises.SelectMany(a => context.Model.Links(subscription.End, a)).Select(x => x.Target));
                }

                subscribed.AddRange(raises.SelectMany(a => context.Model.Links(element, a)).Select(x => x.Target));
            }
        }
        foreach (var element in context.Model.Elements(link.Designer, link.Message)
                     .Concat(context.Model.ReferencedElements(link.Designer).Concat(subscribed).Where(x => x.SpecializationType == link.Message)))
        {
            if (TypeOf(context.Code, (designer, x) => context.LocatedOf(designer, x, "type.exists") as TypeNode, link, element, NamesOf(context.Model, element)) is { } type)
            {
                messages.TryAdd(type, element);
            }
        }

        var bases = messages.Keys.Select(x => context.Code.Supertypes(x).ToHashSet(StringComparer.Ordinal)).Aggregate((HashSet<string>?)null, (all, x) =>
        {
            if (all is null)
            {
                return x;
            }

            all.IntersectWith(x);
            return all;
        }) ?? [];
        if (bases.Count > 0)
        {
            // Another service's copy of a modelled message, of its name, is that message.
            var byName = messages.GroupBy(x => x.Key.Name).ToDictionary(x => x.Key, x => x.First().Value);
            foreach (var type in context.Code.Types.Where(x => x.Kind is "class" or "record" && !x.IsAbstract && context.Code.Supertypes(x).Any(bases.Contains)))
            {
                messages.TryAdd(type, byName.GetValueOrDefault(type.Name));
            }
        }

        return new MessageTypes(messages, bases);
    }

    /// <summary>
    /// The type a message element is in the code: where its existence claim located it, or the type of the first of its names
    /// (<see cref="NamesOf"/>) the code has.
    /// </summary>
    public static TypeNode? TypeOf(CodeGraph code, Func<string, IElement, TypeNode?> located, MessageLink link, IElement element, IReadOnlyList<string> names) =>
        located(link.Designer, element)
        ?? names.Select(name => code.Types.FirstOrDefault(x => x.Name == name && x.Kind is "class" or "record")).FirstOrDefault(x => x is not null);

    public static TypeNode? Resolve(CodeGraph code, TypeRefNode sent, TypeNode from, IEnumerable<TypeNode> messages) =>
        code.TypeFor(sent, from) is { } type && messages.Contains(type) ? type : null;

    /// <summary>A method as a finding names it: <c>Order.SetShippedStatus</c>, a constructor by its type's name.</summary>
    public static string Display(TypeNode type, MemberNode member) => member.Kind == "constructor" ? $"{type.Name}.{type.Name}" : $"{type.Name}.{member.Name}";

    /// <summary>Where a link starts, as a finding words it.</summary>
    public static string Describe(IElement source) => source is IAssociationEnd subscription
        ? $"`{subscription.OtherEnd()?.TypeReference.Target()?.Name}`'s handling of `{subscription.TypeReference.Target()?.Name}`"
        : $"`{source.Name}`";
}
