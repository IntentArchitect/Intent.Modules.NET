using System.Globalization;
using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks.Constraints;

namespace Intent.Modules.Common.DriftEngine.Stacks.FluentValidation;

/// <summary>
/// FluentValidation's validators: an <c>AbstractValidator&lt;T&gt;</c>'s <c>RuleFor(x =&gt; x.Member)</c> and
/// <c>RuleForEach</c> chains, read from the C# graph. They state a Services field's Validations stereotype (its own pack), read
/// from the validator of the field's own type, and a Domain attribute's constraints (<c>intent.constraints</c>) where the
/// entity has a validator of its own. Nothing else ties a validator to an element: a command's validator is the command's.
/// </summary>
public sealed class FluentValidationExtension : IDriftExtension
{
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    public string Id => "intent.fluentvalidation";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["csharp"];

    public IEnumerable<Pack> Packs { get; } = [StockExtensions.LoadPack("intent.fluentvalidation")];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new FieldValidations(), new EntityConstraints()];

    public IEnumerable<ICodeReader> Readers { get; } = [new ValidatorsStatedByOwner()];

    // An expression the model writes as the code would (an Equal's value, a predicate), compared without its whitespace.
    public IEnumerable<IValueComparer> Comparers { get; } =
    [
        new ValueComparer("intent.fluentvalidation/expression", (expected, actual) => Whitespace.Replace(expected, "") == Whitespace.Replace(actual, ""))
    ];
}

/// <summary>
/// A validator is the code of the type it validates (<see cref="CodeGraph.StatedByOwner"/>): a command's
/// <c>AbstractValidator&lt;CreateProductCommand&gt;</c> holds what the command's fields state (their Validations), so
/// <c>unmodelled.type</c> doesn't ask for an element of its own, whether or not the model sets any validation. The validated
/// type is asked for in its own right.
/// </summary>
internal sealed class ValidatorsStatedByOwner : ICodeReader
{
    public void Read(CodeGraph graph)
    {
        foreach (var type in graph.Types.Where(x => x.Kind is "class" or "record"))
        {
            if (type.BaseTypes.FirstOrDefault(x => x is { Name: "AbstractValidator", Arguments.Count: 1 }) is { } validator
                && graph.TypeFor(validator.Arguments[0], type) is { } validated && validated != type)
            {
                graph.StatedByOwner.TryAdd(type, $"it is `{validated.Name}`'s validator, which `{validated.Name}`'s fields state");
            }
        }
    }
}

/// <summary>One <c>RuleFor</c> or <c>RuleForEach</c> of a validator: the member it selects and what is chained on it, in order.</summary>
/// <param name="Items">The rules a <c>ForEach(x =&gt; ...)</c> in the chain gives each item of a collection.</param>
internal sealed record FluentRule(TypeNode Validator, string Member, bool Each, IReadOnlyList<CallNode> Calls, IReadOnlyList<CallNode> Items, Span At);

/// <summary>The in-scope code's validators, by the type each validates, found once per graph.</summary>
internal sealed class FluentValidators
{
    /// <summary>The member a rule selects: <c>v =&gt; v.FirstName</c>.</summary>
    private static readonly Regex Selector = new(@"^\s*\(?\s*(?<p>[A-Za-z_]\w*)\s*\)?\s*=>\s*\k<p>\s*\.\s*(?<m>[A-Za-z_]\w*)\s*$", RegexOptions.CultureInvariant);

    private readonly Dictionary<TypeNode, List<TypeNode>> _validators = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<TypeNode, List<FluentRule>> _rules = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether the code validates anything with FluentValidation.</summary>
    public bool Any => _validators.Count > 0;

    public static FluentValidators Of(CodeGraph code)
    {
        if (code.Get<FluentValidators>() is { } known)
        {
            return known;
        }

        var validators = new FluentValidators();
        foreach (var type in code.Types.Where(x => x.Kind is "class" or "record"))
        {
            if (type.BaseTypes.FirstOrDefault(x => x is { Name: "AbstractValidator", Arguments.Count: 1 }) is not { } validator
                || code.TypeFor(validator.Arguments[0], type) is not { } validated)
            {
                continue;
            }

            if (!validators._validators.TryGetValue(validated, out var list))
            {
                validators._validators[validated] = list = [];
            }

            list.Add(type);
            validators._rules[type] = Rules(type).ToList();
        }

        code.Set(validators);
        return validators;
    }

    /// <summary>The validators of a type.</summary>
    public IReadOnlyList<TypeNode> ValidatorsOf(TypeNode type) => _validators.GetValueOrDefault(type) ?? [];

    /// <summary>The rules a type's validators give one of its members, in declaration order.</summary>
    public IReadOnlyList<FluentRule> RulesFor(TypeNode type, string member) =>
        ValidatorsOf(type).SelectMany(x => _rules.GetValueOrDefault(x) ?? []).Where(x => x.Member == member).ToList();

    /// <summary>A validator's rules: every chain its methods and constructors make, in lambdas too (<c>When(..., () =&gt; { ... })</c>), that starts with its own <c>RuleFor</c>.</summary>
    private static IEnumerable<FluentRule> Rules(TypeNode validator)
    {
        foreach (var member in validator.Members.Where(x => x.Body is not null))
        {
            foreach (var chain in Chains(Calls(member.Body!.Calls)))
            {
                if (chain[0] is { Name: "RuleFor" or "RuleForEach", Receiver: null or "this", Arguments: [var selector] } root
                    && Selector.Match(selector.Text) is { Success: true } selected)
                {
                    var items = chain.Where(x => x.Name == "ForEach").SelectMany(x => x.Arguments)
                        .Select(x => x.Function).OfType<FunctionNode>()
                        .SelectMany(x => Chains(Calls(x.Calls)).Where(c => c[0].Receiver == x.Parameters.FirstOrDefault()?.Name).SelectMany(c => c))
                        .ToList();
                    yield return new FluentRule(validator, selected.Groups["m"].Value, root.Name == "RuleForEach", chain.Skip(1).ToList(), items, root.At);
                }
            }
        }
    }

    /// <summary>The calls, and those of the lambdas they are given, which run as part of the method.</summary>
    private static List<CallNode> Calls(IEnumerable<CallNode> calls)
    {
        var all = new List<CallNode>();
        foreach (var call in calls)
        {
            all.Add(call);
            // A ForEach's lambda gives each item's rules, which its rule reads as items, not as rules of their own.
            if (call.Name != "ForEach")
            {
                all.AddRange(Calls(call.Arguments.Select(x => x.Function).OfType<FunctionNode>().SelectMany(x => x.Calls)));
            }
        }

        return all;
    }

    /// <summary>Each fluent chain, first call first: the calls nothing else is made on, back through what each is made on.</summary>
    private static IEnumerable<IReadOnlyList<CallNode>> Chains(IReadOnlyList<CallNode> calls)
    {
        var on = calls.Select(x => x.On).OfType<CallNode>().ToHashSet(ReferenceEqualityComparer.Instance);
        foreach (var tail in calls.Where(x => !on.Contains(x)))
        {
            var chain = new List<CallNode>();
            for (var call = tail; call is not null; call = call.On)
            {
                chain.Insert(0, call);
            }

            yield return chain;
        }
    }
}

/// <summary>
/// What a member's rules state, as FluentValidation writes it. A rule on the member itself states what is true of it (Not
/// Empty, Equal, a predicate, Must and Custom validation, its cascade mode); what is true of a collection's each item (a
/// length, a bound, a pattern, an email address) is its <c>RuleForEach</c> or <c>ForEach</c>.
/// </summary>
internal static class FluentReading
{
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    /// <summary>What configures the validator before it, rather than being one: <c>WithMessage</c>, <c>When</c>, <c>OverridePropertyName</c>.</summary>
    private static bool Configures(CallNode call) => call.Name.StartsWith("With", StringComparison.Ordinal) || call.Name is "When" or "WhenAsync" or "Unless" or "UnlessAsync" or "OverridePropertyName";

    /// <param name="what">What to read: <c>required</c>, <c>notEmpty</c>, <c>minLength</c>, <c>maxLength</c>, <c>min</c>, <c>max</c>, <c>minExclusive</c>,
    /// <c>maxExclusive</c>, <c>equal</c>, <c>notEqual</c>, <c>pattern</c>, <c>patternMessage</c>, <c>patternTimeout</c>, <c>email</c>,
    /// <c>predicate</c>, <c>predicateMessage</c>, <c>must</c>, <c>mustMessage</c>, <c>custom</c> or <c>cascade</c>.</param>
    /// <param name="where">Where the code would state it: the member's first rule, else its validator, else the member.</param>
    public static ClaimReading? Read(ClaimContext context, string what, IReadOnlyList<FluentRule> rules, bool collection, Span where)
    {
        var own = rules.Where(x => !x.Each).SelectMany(x => Steps(x, x.Calls)).ToList();
        var items = collection ? rules.SelectMany(x => x.Each ? Steps(x, x.Calls) : Steps(x, x.Items)).ToList() : own;
        return what switch
        {
            "required" => Marker(own, where, "NotNull", "NotEmpty"),
            "notEmpty" => Marker(own, where, "NotEmpty"),
            "email" => Marker(items, where, "EmailAddress"),
            "must" => Marker(own, where, "Must", "MustAsync"),
            "custom" => Marker(own, where, "Custom", "CustomAsync"),
            // Length(n) is an exact length, both bounds; Length(min, max) gives each.
            "minLength" => Bound(context, items, where, x => x.Name switch
            {
                "MinimumLength" or "Length" => x.Arguments.ElementAtOrDefault(0),
                _ => null
            }),
            "maxLength" => Bound(context, items, where, x => x.Name switch
            {
                "MaximumLength" => x.Arguments.ElementAtOrDefault(0),
                "Length" => x.Arguments.Count == 1 ? x.Arguments[0] : x.Arguments.ElementAtOrDefault(1),
                _ => null
            }),
            "min" => Bound(context, items, where, x => x.Name switch
            {
                "GreaterThanOrEqualTo" or "GreaterThan" or "InclusiveBetween" or "ExclusiveBetween" => x.Arguments.ElementAtOrDefault(0),
                _ => null
            }),
            "max" => Bound(context, items, where, x => x.Name switch
            {
                "LessThanOrEqualTo" or "LessThan" => x.Arguments.ElementAtOrDefault(0),
                "InclusiveBetween" or "ExclusiveBetween" => x.Arguments.ElementAtOrDefault(1),
                _ => null
            }),
            "minExclusive" => Exclusive(items, where, ["GreaterThan", "ExclusiveBetween"], ["GreaterThanOrEqualTo", "InclusiveBetween"]),
            "maxExclusive" => Exclusive(items, where, ["LessThan", "ExclusiveBetween"], ["LessThanOrEqualTo", "InclusiveBetween"]),
            "equal" => Written(own, where, "Equal"),
            "notEqual" => Written(own, where, "NotEqual"),
            "pattern" => Find(items, "Matches") is { } matches ? Pattern(context, matches) : ClaimReading.Absent(where),
            "patternMessage" => Message(context, items, where, "Matches"),
            "patternTimeout" => Find(items, "Matches") is { } timed ? Timeout(context, timed) : ClaimReading.Absent(where),
            "predicate" => Predicate(own, context.Expected) is { } must ? ClaimReading.Stated(must.Call.Arguments[0].Text, must.Call.At) : ClaimReading.Absent(where),
            "predicateMessage" => Predicate(own, context.ClaimOn(context.Element, "validation.predicate")?.Expected ?? "") is { } predicate
                ? Message(context, own.Skip(own.IndexOf(predicate)).ToList(), where, "Must")
                : ClaimReading.Absent(where),
            "mustMessage" => Message(context, own, where, "MustAsync", "Must"),
            "cascade" => Find(own, "Cascade") is { Call.Arguments: [var mode, ..] } cascade
                ? ClaimReading.Stated(mode.Text.Split('.')[^1], cascade.Call.At)
                : ClaimReading.Absent(where, "Continue"),
            _ => null
        };
    }

    /// <summary>A call of a rule, with the validator whose code it is, to read its constants and fields.</summary>
    private sealed record Step(TypeNode Validator, CallNode Call);

    private static IEnumerable<Step> Steps(FluentRule rule, IEnumerable<CallNode> calls) => calls.Select(x => new Step(rule.Validator, x));

    private static Step? Find(IReadOnlyList<Step> steps, params string[] names) => steps.FirstOrDefault(x => names.Contains(x.Call.Name));

    /// <summary>A validation stated by a call's presence: without one, the code states <c>false</c>.</summary>
    private static ClaimReading Marker(IReadOnlyList<Step> steps, Span where, params string[] names) =>
        Find(steps, names) is { } found ? ClaimReading.Stated("true", found.Call.At) : ClaimReading.Absent(where, "false");

    /// <summary>The bound the first call that gives one gives: <c>MaximumLength(100)</c>'s 100, <c>Length(2, 50)</c>'s 50.</summary>
    private static ClaimReading Bound(ClaimContext context, IReadOnlyList<Step> steps, Span where, Func<CallNode, ValueNode?> bound) =>
        steps.Select(x => (Step: x, Value: bound(x.Call))).FirstOrDefault(x => x.Value is not null) is { Value: { } value } found
            ? Number(context, found.Step, value)
            : ClaimReading.Absent(where);

    /// <summary>Whether a bound excludes its value: <c>GreaterThan(0)</c> does, <c>GreaterThanOrEqualTo(0)</c> doesn't.</summary>
    private static ClaimReading Exclusive(IReadOnlyList<Step> steps, Span where, string[] exclusive, string[] inclusive) =>
        Find(steps, [.. exclusive, .. inclusive]) is { } bound
            ? ClaimReading.Stated(exclusive.Contains(bound.Call.Name) ? "true" : "false", bound.Call.At)
            : ClaimReading.Absent(where, "false");

    /// <summary>A value as the code writes it, to compare as an expression: <c>Equal(0)</c>'s <c>0</c>.</summary>
    private static ClaimReading Written(IReadOnlyList<Step> steps, Span where, string name) =>
        Find(steps, name) is { Call.Arguments: [var value, ..] } found ? ClaimReading.Stated(value.Text, found.Call.At) : ClaimReading.Absent(where);

    /// <summary>The <c>Must</c> whose predicate is the model's, else the first <c>Must</c> given one.</summary>
    private static Step? Predicate(IReadOnlyList<Step> steps, string expected)
    {
        var musts = steps.Where(x => x.Call is { Name: "Must", Arguments.Count: 1 }).ToList();
        var compact = Whitespace.Replace(expected, "");
        return musts.FirstOrDefault(x => Whitespace.Replace(x.Call.Arguments[0].Text, "") == compact) ?? musts.FirstOrDefault();
    }

    /// <summary>The <c>WithMessage</c> that configures the first validator of the names: the calls after it until the next validator.</summary>
    private static ClaimReading Message(ClaimContext context, IReadOnlyList<Step> steps, Span where, params string[] names)
    {
        var start = steps.ToList().FindIndex(x => names.Contains(x.Call.Name));
        if (start < 0)
        {
            return ClaimReading.Absent(where);
        }

        foreach (var step in steps.Skip(start + 1).TakeWhile(x => Configures(x.Call)))
        {
            if (step.Call is { Name: "WithMessage", Arguments: [var message, ..] })
            {
                return context.Code.StringOf(message) is { Kind: "string", Value: { } text }
                    ? ClaimReading.Stated(text, step.Call.At)
                    : Unreadable(step.Call, message);
            }
        }

        return ClaimReading.Absent(steps[start].Call.At);
    }

    /// <summary>
    /// The pattern a <c>Matches</c> is given: a string, or a <c>Regex</c> made with one, written in place or held by a field
    /// (<c>Matches(CountryCodeRegex)</c> for <c>static readonly Regex CountryCodeRegex = new Regex(@"^[A-Z]{2}$", ...)</c>).
    /// </summary>
    private static ClaimReading Pattern(ClaimContext context, Step matches)
    {
        if (matches.Call.Arguments is not [var given, ..])
        {
            return ClaimReading.Absent(matches.Call.At);
        }

        if (context.Code.StringOf(given) is { Kind: "string", Value: { } text })
        {
            return ClaimReading.Stated(text, matches.Call.At);
        }

        return RegexOf(context, matches, given) is { Arguments: [var pattern, ..] } && context.Code.StringOf(pattern) is { Kind: "string", Value: { } held }
            ? ClaimReading.Stated(held, matches.Call.At)
            : Unreadable(matches.Call, given);
    }

    /// <summary>How long a <c>Matches</c>' <c>Regex</c> may run, in seconds, from its <c>TimeSpan</c>: none is the regex's own default, no limit.</summary>
    private static ClaimReading Timeout(ClaimContext context, Step matches)
    {
        if (matches.Call.Arguments is not [var given, ..] || RegexOf(context, matches, given) is not { } regex)
        {
            return ClaimReading.Absent(matches.Call.At);
        }

        if (regex.Arguments.ElementAtOrDefault(2) is not { } timeout)
        {
            return ClaimReading.Absent(regex.At);
        }

        var factor = timeout.Call?.Name switch { "FromSeconds" => 1m, "FromMilliseconds" => 0.001m, "FromMinutes" => 60m, _ => (decimal?)null };
        return factor is { } scale && timeout.Call!.Arguments is [var amount] && Constraint.Number(amount.Literal?.Value ?? amount.Text) is { } number
            ? ClaimReading.Stated((decimal.Parse(number, CultureInfo.InvariantCulture) * scale).ToString(CultureInfo.InvariantCulture), regex.At)
            : Unreadable(matches.Call, timeout);
    }

    /// <summary>The <c>Regex</c> a value is: made in place, or a field's initializer.</summary>
    private static CreationNode? RegexOf(ClaimContext context, Step step, ValueNode value)
    {
        var held = value.Field?.Member.Value ?? context.Code.FieldOf(step.Validator, value.Text)?.Member.Value;
        return value.Creations.Concat(held?.Creations ?? []).FirstOrDefault(x => x.Type.Name == "Regex");
    }

    /// <summary>A number a call is given: a literal, or a constant the code declares; a type's extreme is no bound.</summary>
    private static ClaimReading Number(ClaimContext context, Step step, ValueNode value)
    {
        if (Constraint.Unbounded(value.Text))
        {
            return ClaimReading.Absent(step.Call.At);
        }

        var text = value.Literal?.Value ?? (Constraint.Number(value.Text) is not null ? value.Text : context.Code.LiteralOf(value.Text, step.Validator)?.Value);
        return Constraint.Number(text) is { } number ? ClaimReading.Stated(number, step.Call.At) : Unreadable(step.Call, value);
    }

    private static ClaimReading Unreadable(CallNode call, ValueNode value) =>
        ClaimReading.CantVerify("unreadable",
            $"`{call.Name}` gives it as `{value.Text}`, which the rule can't read without running the code: it isn't a literal or a constant the code declares.",
            call.At);
}

/// <summary>
/// A Services field's Validations stereotype, from the validators of the field's own type: <c>CreateCustomerCommand.FirstName</c>'s
/// Max Length is its <c>CreateCustomerCommandValidator</c>'s <c>RuleFor(v =&gt; v.FirstName).MaximumLength(100)</c>. With
/// FluentValidation in the code, a type no validator validates states none of its fields' validations; without it, another
/// framework's reader reads them, or none can.
/// </summary>
internal sealed class FieldValidations : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } =
    [
        "validation.notEmpty", "validation.minLength", "validation.maxLength", "validation.min", "validation.max", "validation.equal", "validation.notEqual",
        "validation.pattern", "validation.patternMessage", "validation.patternTimeout", "validation.email", "validation.predicate", "validation.predicateMessage",
        "validation.must", "validation.mustMessage", "validation.custom", "validation.cascade"
    ];

    public ClaimReading? Read(ClaimContext context)
    {
        var validators = FluentValidators.Of(context.Code);
        if (!validators.Any || context.Member is not { } member || Constraint.Declaring(context, member) is not { } owner)
        {
            return null;
        }

        var rules = validators.RulesFor(owner, member.Name);
        var where = rules.FirstOrDefault()?.At ?? validators.ValidatorsOf(owner).FirstOrDefault()?.At ?? member.At;
        return FluentReading.Read(context, context.Kind["validation.".Length..], rules, context.Element.TypeReference?.IsCollection == true, where);
    }
}

/// <summary>
/// A Domain attribute's constraints (<c>intent.constraints</c>), where the entity has a validator of its own
/// (<c>AbstractValidator&lt;Customer&gt;</c>). It answers only for such an entity: a validator of a command that sets the
/// attribute isn't the entity's code, and the model doesn't tie the command's field to the attribute. Collection limits, Url
/// and Base64, which FluentValidation states only as a predicate of the code's own, are left to another reader.
/// </summary>
internal sealed class EntityConstraints : IClaimReader
{
    private static readonly IReadOnlyDictionary<string, string> Reads = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["constraint.required"] = "required",
        ["constraint.minLength"] = "minLength",
        ["constraint.maxLength"] = "maxLength",
        ["constraint.pattern"] = "pattern",
        ["constraint.patternMessage"] = "patternMessage",
        ["constraint.email"] = "email",
        ["constraint.minValue"] = "min",
        ["constraint.maxValue"] = "max",
        ["constraint.minExclusive"] = "minExclusive",
        ["constraint.maxExclusive"] = "maxExclusive"
    };

    public IReadOnlyCollection<string> Kinds => Reads.Keys.ToList();

    public ClaimReading? Read(ClaimContext context)
    {
        var validators = FluentValidators.Of(context.Code);
        if (context.Member is not { } member || Constraint.Declaring(context, member) is not { } owner || validators.ValidatorsOf(owner) is not [var first, ..])
        {
            return null;
        }

        var rules = validators.RulesFor(owner, member.Name);
        return FluentReading.Read(context, Reads[context.Kind], rules, context.Element.TypeReference?.IsCollection == true, rules.FirstOrDefault()?.At ?? first.At);
    }
}
