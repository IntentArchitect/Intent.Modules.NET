using System.Globalization;

namespace Intent.Modules.Common.DriftEngine.Code;

/// <summary>
/// What a method of the code returns, run step by step (<see cref="FunctionNode.Steps"/>), for a string its returns alone
/// leave a hole in: a local given several values, as a URI helper builds one in a loop over the parts it is given
/// (<c>UriHelper.CombineUri(base, "api/orders")</c>). It follows locals, branches and loops as the code runs them, with the
/// call's arguments bound, a <c>params</c> array's included, so a loop runs once per part. Conservative, as the rest of the
/// evaluation: a branch whose condition it can't tell is followed both ways and known only when they agree, a loop runs only
/// while it can tell its condition (and at most <see cref="MaxIterations"/> times), a number is never text, and anything else
/// is a hole.
/// </summary>
internal static partial class StringValues
{
    /// <summary>How many times a loop runs at most; a URI helper loops once per part.</summary>
    private const int MaxIterations = 64;

    /// <summary>How many ways through a unit's branches are followed at once.</summary>
    private const int MaxPaths = 32;

    /// <summary>How many steps and values one run reads at most.</summary>
    private const int MaxWork = 20_000;

    /// <summary>What a value is while a unit runs: text (holes where the code doesn't say), a number, a bool, null, an array, or unknown.</summary>
    private abstract record Val;

    /// <param name="NotNull">The code makes it text (a literal, an interpolation, a join, a trim), so it isn't null.</param>
    private sealed record TextVal(List<Part> Parts, bool NotNull) : Val;

    private sealed record NumberVal(long Value) : Val;

    private sealed record BoolVal(bool Value) : Val;

    private sealed record NullVal : Val;

    private sealed record ArrayVal(IReadOnlyList<Val> Items) : Val;

    /// <param name="Value">The value the code doesn't say; null for one it gives none (a local declared with no value).</param>
    private sealed record UnknownVal(ValueNode? Value) : Val;

    private static readonly NullVal Null = new();

    /// <summary>One way through a unit: its locals (and parameters given a value) by name, its parameters, and how it ended.</summary>
    private sealed class Path(Dictionary<string, Val> locals, Dictionary<ParameterNode, Val> parameters)
    {
        public Dictionary<string, Val> Locals { get; } = locals;

        public Dictionary<ParameterNode, Val> Parameters { get; } = parameters;

        /// <summary>What it returned; null for nothing (a throw, or a return without a value).</summary>
        public Val? Returned { get; set; }

        public bool Ended { get; set; }

        public Path Copy() => new(new Dictionary<string, Val>(Locals, StringComparer.Ordinal), new Dictionary<ParameterNode, Val>(Parameters)) { Returned = Returned, Ended = Ended };
    }

    private sealed class Work
    {
        private int _done;

        public bool Spend() => ++_done <= MaxWork;
    }

    /// <summary>What an argument is where the call is made: text as <see cref="Evaluate"/> reads it, a number, a bool or null as written.</summary>
    private static Val Argument(ValueNode value, IReadOnlyDictionary<ParameterNode, List<Part>> bindings, int depth) =>
        Scalar(value) ?? new TextVal(Evaluate(value, bindings, depth), IsText(value));

    /// <summary>A number, bool or null literal; null for anything else.</summary>
    private static Val? Scalar(ValueNode value) => value.Literal switch
    {
        { Kind: "number", Value: { } number } when long.TryParse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole) => new NumberVal(whole),
        { Kind: "boolean", Value: { } flag } => new BoolVal(flag == "true"),
        { Kind: "null" } => Null,
        _ => null
    };

    /// <summary>The code makes the value text, so it isn't null: a string literal, an interpolation, a join or a trim.</summary>
    private static bool IsText(ValueNode value) =>
        value.Literal is { Kind: "string" or "char" or "interpolated" } || value.Joined.Count > 0 || value.Trimmed is not null;

    /// <summary>
    /// The text a value is, for a binding or a join: text as it is; null, a number, a bool, an array or an unknown value a hole,
    /// as <see cref="Evaluate"/> has it.
    /// </summary>
    private static List<Part> ToParts(Val value, ValueNode at) => value switch
    {
        TextVal text => text.Parts,
        UnknownVal { Value: { } unknown } => [Hole(unknown)],
        _ => [Hole(at)]
    };

    /// <summary>
    /// What the method returns run step by step with the call's arguments, when every way through it that returns gives the
    /// same text; null when it has no steps, a way can't be followed, or the ways disagree.
    /// </summary>
    private static List<Part>? Stepped(FunctionNode body, IReadOnlyList<(ValueNode Node, Val Value)> arguments, int depth)
    {
        if (depth > MaxDepth || body.Steps is not { } steps)
        {
            return null;
        }

        var work = new Work();
        var paths = Run(steps, [new Path(new Dictionary<string, Val>(StringComparer.Ordinal), BindValues(body.Parameters, arguments))], work, depth);
        if (paths is null || paths.Any(x => !x.Ended))
        {
            return null;
        }

        var returned = paths.Select(x => x.Returned).OfType<TextVal>().Select(x => x.Parts).ToList();
        return returned.Count == paths.Count(x => x.Returned is not null) ? Agreed(returned) : null;
    }

    /// <summary>
    /// A call's arguments bound to its method's parameters, as <see cref="Bind"/> binds them, with a last array parameter given
    /// the arguments from its place on as one array (C#'s <c>params</c>, Java's varargs), unless one argument the code types as
    /// an array is handed to it.
    /// </summary>
    private static Dictionary<ParameterNode, Val> BindValues(IReadOnlyList<ParameterNode> parameters, IReadOnlyList<(ValueNode Node, Val Value)> arguments)
    {
        var bound = new Dictionary<ParameterNode, Val>();
        var spread = parameters.Count > 0 && parameters[^1].Type?.IsArray == true ? parameters[^1] : null;
        var positional = arguments.Where(x => x.Node.Name is null).ToList();
        for (var i = 0; i < positional.Count; i++)
        {
            if (spread is not null && i == parameters.Count - 1)
            {
                var rest = positional.Skip(i).ToList();
                bound[spread] = rest switch
                {
                    [var only] when only.Node.Types.Any(x => x.IsArray) => only.Value,
                    [var only] when !only.Node.IsKnown => new UnknownVal(only.Node),
                    _ => new ArrayVal(rest.Select(x => x.Value).ToList())
                };
                break;
            }

            if (i < parameters.Count)
            {
                bound[parameters[i]] = positional[i].Value;
            }
        }

        foreach (var (node, value) in arguments.Where(x => x.Node.Name is not null))
        {
            if (parameters.FirstOrDefault(x => x.Name == node.Name) is { } parameter)
            {
                bound[parameter] = value;
            }
        }

        if (spread is not null && !bound.ContainsKey(spread) && arguments.All(x => x.Node.Name is null))
        {
            bound[spread] = new ArrayVal([]);
        }

        return bound;
    }

    /// <summary>The steps run on each way through, which a branch it can't tell splits; null when a step can't be followed.</summary>
    private static List<Path>? Run(IReadOnlyList<StepNode> steps, List<Path> paths, Work work, int depth)
    {
        foreach (var step in steps)
        {
            var next = new List<Path>();
            foreach (var path in paths)
            {
                if (path.Ended)
                {
                    next.Add(path);
                    continue;
                }

                if (!work.Spend())
                {
                    return null;
                }

                switch (step)
                {
                    case SetStep set:
                        path.Locals[set.Local] = set.Value is null ? new UnknownVal(null) : Eval(set.Value, path, work, depth);
                        next.Add(path);
                        break;
                    case TouchStep touch:
                        // What it is handed may change, unless it can't: text, numbers, bools and null don't.
                        foreach (var name in touch.Touched)
                        {
                            if (path.Locals.TryGetValue(name, out var held) ? held is ArrayVal or UnknownVal : path.Parameters.Any(x => x.Key.Name == name && x.Value is ArrayVal))
                            {
                                path.Locals[name] = new UnknownVal(null);
                            }
                        }

                        next.Add(path);
                        break;
                    case ReturnStep returned:
                        path.Returned = returned.Value is null ? null : Eval(returned.Value, path, work, depth);
                        path.Ended = true;
                        next.Add(path);
                        break;
                    case ThrowStep:
                        path.Ended = true;
                        next.Add(path);
                        break;
                    case IfStep branch:
                    {
                        var taken = Eval(branch.Condition, path, work, depth) is BoolVal holds
                            ? Run(holds.Value ? branch.Then : branch.Else, [path], work, depth)
                            : Both(Run(branch.Then, [path.Copy()], work, depth), Run(branch.Else, [path], work, depth));
                        if (taken is null)
                        {
                            return null;
                        }

                        next.AddRange(taken);
                        break;
                    }
                    case LoopStep loop:
                    {
                        if (Loop(loop, path, work, depth) is not { } looped)
                        {
                            return null;
                        }

                        next.AddRange(looped);
                        break;
                    }
                    case EachStep each:
                    {
                        if (Eval(each.Items, path, work, depth) is not ArrayVal items)
                        {
                            return null;
                        }

                        List<Path>? current = [path];
                        foreach (var item in items.Items)
                        {
                            foreach (var running in current.Where(x => !x.Ended))
                            {
                                running.Locals[each.Item] = item;
                            }

                            current = Run(each.Body, current, work, depth);
                            if (current is null)
                            {
                                return null;
                            }
                        }

                        next.AddRange(current);
                        break;
                    }
                    default:
                        return null;
                }
            }

            if (next.Count > MaxPaths)
            {
                return null;
            }

            paths = next;
        }

        return paths;
    }

    private static List<Path>? Both(List<Path>? first, List<Path>? second) => first is null || second is null ? null : [.. first, .. second];

    /// <summary>A loop on one way through: its body and next steps while its condition holds; null when it can't tell the condition, or it runs too long.</summary>
    private static List<Path>? Loop(LoopStep loop, Path start, Work work, int depth)
    {
        var done = new List<Path>();
        var running = new List<Path> { start };
        for (var i = 0; running.Count > 0; i++)
        {
            if (i > MaxIterations)
            {
                return null;
            }

            var again = new List<Path>();
            foreach (var path in running)
            {
                if (path.Ended)
                {
                    done.Add(path);
                    continue;
                }

                if (Eval(loop.Condition, path, work, depth) is not BoolVal holds)
                {
                    return null;
                }

                if (!holds.Value)
                {
                    done.Add(path);
                    continue;
                }

                var ran = Run(loop.Body, [path], work, depth);
                ran = ran is null ? null : Run(loop.Next, ran, work, depth);
                if (ran is null)
                {
                    return null;
                }

                again.AddRange(ran);
            }

            if (again.Count + done.Count > MaxPaths)
            {
                return null;
            }

            running = again;
        }

        return done;
    }

    /// <summary>What a value is on a way through: its locals and parameters as that way has them, else as <see cref="Evaluate"/> reads it.</summary>
    private static Val Eval(ValueNode value, Path path, Work work, int depth)
    {
        if (depth > MaxDepth || !work.Spend())
        {
            return new UnknownVal(value);
        }

        if (value.Local is { } local)
        {
            return path.Locals.TryGetValue(local, out var held) ? held : new UnknownVal(value);
        }

        if (value.Parameter is { } parameter)
        {
            return path.Locals.TryGetValue(parameter.Name, out var assigned) ? assigned
                : path.Parameters.TryGetValue(parameter, out var bound) ? bound
                : new UnknownVal(value);
        }

        if (Scalar(value) is { } scalar)
        {
            return scalar;
        }

        switch (value.Literal)
        {
            case { Kind: "string" or "char" } text:
                return new TextVal([new Part(text.Value ?? "", null, value.At)], true);
            case { Kind: "interpolated" } interpolated:
                return new TextVal(Merge(interpolated.Parts.SelectMany(x => Interpolated(Eval(x, path, work, depth + 1), x))), true);
            case not null:
                return new UnknownVal(value);
        }

        if (value.Operation is { } operation)
        {
            return Operate(operation, value, path, work, depth);
        }

        if (value.Coalesced is { } coalesced)
        {
            var first = Eval(coalesced.Value, path, work, depth + 1);
            if (first is NullVal)
            {
                return Eval(coalesced.Otherwise, path, work, depth + 1);
            }

            if (NeverNull(first))
            {
                return first;
            }

            return first is TextVal text && Eval(coalesced.Otherwise, path, work, depth + 1) is TextVal otherwise && Same(text.Parts, otherwise.Parts)
                ? text
                : new UnknownVal(value);
        }

        if (value.Conditional is { } conditional)
        {
            if (Eval(conditional.Condition, path, work, depth + 1) is BoolVal holds)
            {
                return Eval(holds.Value ? conditional.WhenTrue : conditional.WhenFalse, path, work, depth + 1);
            }

            return Agreed([ToParts(Eval(conditional.WhenTrue, path, work, depth + 1), conditional.WhenTrue), ToParts(Eval(conditional.WhenFalse, path, work, depth + 1), conditional.WhenFalse)]) is { } either
                ? new TextVal(either, false)
                : new UnknownVal(value);
        }

        if (value.Indexed is { } indexed)
        {
            return Eval(indexed.Of, path, work, depth + 1) is ArrayVal array && Eval(indexed.Index, path, work, depth + 1) is NumberVal { Value: >= 0 } index && index.Value < array.Items.Count
                ? array.Items[(int)index.Value]
                : new UnknownVal(value);
        }

        if (value.LengthOf is { } counted)
        {
            return Eval(counted, path, work, depth + 1) switch
            {
                ArrayVal array => new NumberVal(array.Items.Count),
                TextVal text when text.Parts.All(x => x.Hole is null) => new NumberVal(string.Concat(text.Parts.Select(x => x.Text)).Length),
                _ => new UnknownVal(value)
            };
        }

        if (value.Joined.Count > 0)
        {
            // As C# adds left to right: numbers add; anything joined with text is text, null joining as nothing.
            var result = Eval(value.Joined[0], path, work, depth + 1);
            foreach (var operand in value.Joined.Skip(1))
            {
                var right = Eval(operand, path, work, depth + 1);
                result = result is NumberVal a && right is NumberVal b
                    ? new NumberVal(a.Value + b.Value)
                    : new TextVal(Merge(Interpolated(result, value.Joined[0]).Concat(Interpolated(right, operand))), true);
            }

            return result;
        }

        if (value.Trimmed is { } trim)
        {
            return new TextVal(Trim(ToParts(Eval(trim.Value, path, work, depth + 1), trim.Value), trim), true);
        }

        if (value.Call is { Target: not null } call && Returned(call, x => Eval(x, path, work, depth + 1), depth + 1) is { } returned)
        {
            return new TextVal(returned, false);
        }

        if (value.Given.Count > 0 && value.Field is null && value.Call?.Target is null
            && Agreed(value.Given.Select(x => ToParts(Eval(x, path, work, depth + 1), x)).ToList()) is { } given)
        {
            return new TextVal(given, false);
        }

        // Fields, a library's calls, members read off objects: as the rest of the evaluation reads them, the parameters as this way has them.
        var bindings = path.Parameters.Where(x => x.Value is TextVal).ToDictionary(x => x.Key, x => ((TextVal)x.Value).Parts);
        var parts = Evaluate(value, bindings, depth + 1);
        return parts is [{ Hole: { } hole }] && ReferenceEquals(hole, value) ? new UnknownVal(value) : new TextVal(parts, false);
    }

    /// <summary>
    /// The value can't be null: text the code makes, or gives all of (text is never null: a null is a hole until it is joined),
    /// a number, a bool or an array.
    /// </summary>
    private static bool NeverNull(Val value) =>
        value is TextVal { NotNull: true } or NumberVal or BoolVal or ArrayVal || value is TextVal text && text.Parts.All(x => x.Hole is null);

    /// <summary>A value's text where it is joined or interpolated: null is nothing, as C# writes it; anything not text a hole.</summary>
    private static List<Part> Interpolated(Val value, ValueNode at) => value is NullVal ? [] : ToParts(value, at);

    /// <summary>An operator's result, where its operands say it; unknown otherwise.</summary>
    private static Val Operate(OperationNode operation, ValueNode value, Path path, Work work, int depth)
    {
        Val Operand(int i) => i < operation.Operands.Count ? Eval(operation.Operands[i], path, work, depth + 1) : new UnknownVal(value);

        switch (operation.Operator)
        {
            case "!":
                return Operand(0) is BoolVal not ? new BoolVal(!not.Value) : new UnknownVal(value);
            case "&&" or "||":
            {
                var and = operation.Operator == "&&";
                var left = Operand(0);
                if (left is BoolVal { } decided && decided.Value != and)
                {
                    return decided; // false && x, true || x
                }

                var right = Operand(1);
                if (right is BoolVal { } settles && settles.Value != and)
                {
                    return settles;
                }

                return left is BoolVal && right is BoolVal both ? both : new UnknownVal(value);
            }
            case "==" or "!=":
                return Equal(Operand(0), Operand(1)) is { } equal ? new BoolVal(equal == (operation.Operator == "==")) : new UnknownVal(value);
            default:
            {
                if (Operand(0) is not NumberVal a || Operand(1) is not NumberVal b)
                {
                    return new UnknownVal(value);
                }

                return operation.Operator switch
                {
                    "<" => new BoolVal(a.Value < b.Value),
                    "<=" => new BoolVal(a.Value <= b.Value),
                    ">" => new BoolVal(a.Value > b.Value),
                    ">=" => new BoolVal(a.Value >= b.Value),
                    "-" => new NumberVal(a.Value - b.Value),
                    _ => new UnknownVal(value)
                };
            }
        }
    }

    /// <summary>Whether two values are equal, where they say it: null against null or what can't be null, numbers, bools, text the code gives all of.</summary>
    private static bool? Equal(Val left, Val right)
    {
        return (left, right) switch
        {
            (NullVal, NullVal) => true,
            (NullVal, var other) when NeverNull(other) => false,
            (var other, NullVal) when NeverNull(other) => false,
            (NumberVal a, NumberVal b) => a.Value == b.Value,
            (BoolVal a, BoolVal b) => a.Value == b.Value,
            (TextVal a, TextVal b) when a.Parts.All(x => x.Hole is null) && b.Parts.All(x => x.Hole is null) =>
                string.Concat(a.Parts.Select(x => x.Text)) == string.Concat(b.Parts.Select(x => x.Text)),
            _ => null
        };
    }
}
