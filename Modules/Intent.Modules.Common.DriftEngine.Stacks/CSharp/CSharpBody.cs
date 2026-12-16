using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Intent.Modules.Common.DriftEngine.Stacks.CSharp;

/// <summary>
/// What a method's or constructor's body, or a file's top-level statements, do, read from their syntax once every type is
/// read: each call, the type of what it is made on, the method it reaches, and what its arguments are
/// (<see cref="ValueNode"/>), as far as the code says without running it; each lambda as a unit of its own.
/// </summary>
/// <param name="roots">The member's declaration, or the file's top-level statements.</param>
/// <param name="owner">The type whose members an unqualified call reaches: the member's type, or top-level code's <c>Program</c>.</param>
internal sealed class CSharpBody(IReadOnlyList<SyntaxNode> roots, TypeNode owner, string file, CodeGraph graph)
{
    /// <summary>
    /// How many locals deep a value is followed (<c>var a = b; var b = new X();</c>): a load, a copy of its list and an item
    /// of that (<c>var config = Load(path); var files = config.Files.ToList(); var item = files.FirstOrDefault(...)</c>).
    /// </summary>
    private const int MaxDepth = 4;

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    private static readonly (List<TypeRefNode> Types, bool Known) Unknown = ([], false);

    /// <summary>The binary operators whose result is a bool: comparisons, the logical ones and a type test.</summary>
    private static readonly HashSet<SyntaxKind> Comparisons =
    [
        SyntaxKind.EqualsExpression, SyntaxKind.NotEqualsExpression, SyntaxKind.LessThanExpression, SyntaxKind.LessThanOrEqualExpression,
        SyntaxKind.GreaterThanExpression, SyntaxKind.GreaterThanOrEqualExpression, SyntaxKind.LogicalAndExpression, SyntaxKind.LogicalOrExpression,
        SyntaxKind.IsExpression
    ];

    /// <summary>Each call once, so a chain's call is the same node as the one the body has.</summary>
    private readonly Dictionary<InvocationExpressionSyntax, CallNode?> _calls = [];

    /// <summary>Each creation once, so a value's creation is the same node as the one the body has; null while it is read.</summary>
    private readonly Dictionary<ObjectCreationExpressionSyntax, CreationNode?> _creations = [];

    /// <summary>The type each creation creates, one node each, so a value's types say which creations it is.</summary>
    private readonly Dictionary<ObjectCreationExpressionSyntax, TypeRefNode> _created = [];

    private readonly Dictionary<TypeRefNode, ObjectCreationExpressionSyntax> _createdBy = new(ReferenceEqualityComparer.Instance);

    /// <summary>Each method group once, so a lambda's is the same node as the one the body has.</summary>
    private readonly Dictionary<ExpressionSyntax, CallNode?> _references = [];

    private readonly Dictionary<AnonymousFunctionExpressionSyntax, FunctionNode> _lambdas = [];

    private readonly Dictionary<AnonymousFunctionExpressionSyntax, IReadOnlyList<ParameterNode>> _lambdaParameters = [];

    // Every node of the body in order, and its locals and plain assignments by name, found once: a name is looked up at each
    // use, and a scaffolded OnModelCreating makes thousands of calls on its lambdas' parameters.
    private IReadOnlyList<SyntaxNode>? _nodes;
    private ILookup<string, SyntaxNode>? _locals;
    private ILookup<string, AssignmentExpressionSyntax>? _assignments;

    // The member whose body this is, and its parameters, which the values that name them are.
    private BaseMethodDeclarationSyntax? _declaration;
    private IReadOnlyList<ParameterNode> _declarationParameters = [];

    /// <summary>What a method's or constructor's body does; the unit is its block or expression body.</summary>
    public FunctionNode Member(BaseMethodDeclarationSyntax declaration, IReadOnlyList<ParameterNode> parameters)
    {
        (_declaration, _declarationParameters) = (declaration, parameters);
        var body = (SyntaxNode?)declaration.Body ?? (SyntaxNode?)declaration.ExpressionBody ?? declaration;
        var returned = declaration is MethodDeclarationSyntax { ReturnType: PredefinedTypeSyntax { Keyword.Text: "void" } } or ConstructorDeclarationSyntax ? null : declaration.ExpressionBody?.Expression;
        return Function(declaration, [declaration], parameters, returned, declaration.Modifiers.Any(SyntaxKind.AsyncKeyword), Normalise(body), CSharpReader.SpanOf(body, file),
            declaration.Body is { } block ? () => Steps(block)
            : returned is { } arrow && !Changes(arrow) && arrow is not ThrowExpressionSyntax ? () => [new ReturnStep(Value(arrow, arrow.SpanStart), CSharpReader.SpanOf(arrow, file))]
            : null);
    }

    /// <summary>A field's or property's initializer, as a value of its type.</summary>
    public ValueNode Initializer(ExpressionSyntax initializer) => Value(initializer, initializer.SpanStart);

    /// <summary>A file's top-level statements, as one unit.</summary>
    public FunctionNode TopLevel()
    {
        var (first, last) = (CSharpReader.SpanOf(roots[0], file), CSharpReader.SpanOf(roots[^1], file));
        return Function(null, roots, [], null, roots.Any(x => x.DescendantNodes(IsOwn).OfType<AwaitExpressionSyntax>().Any()),
            string.Join(" ", roots.Select(Normalise)), first with { EndLine = last.EndLine, EndColumn = last.EndColumn });
    }

    /// <param name="function">The member or lambda; null for top-level statements.</param>
    /// <param name="nodes">What it is written in.</param>
    /// <param name="returned">Its expression body, when it returns that.</param>
    /// <param name="steps">Its statements as steps, read when a value needs them; null for a unit that gives none.</param>
    private FunctionNode Function(SyntaxNode? function, IReadOnlyList<SyntaxNode> nodes, IReadOnlyList<ParameterNode> parameters, ExpressionSyntax? returned, bool isAsync, string text, Span at,
        Func<IReadOnlyList<StepNode>?>? steps = null)
    {
        // A method's attributes aren't its code: a mapper's [MapProperty(nameof(Package.Elements), ...)] reads no Elements.
        var inside = nodes.SelectMany(x => x.DescendantNodes(n => n is not AttributeListSyntax)).Where(x => x is not AttributeListSyntax).ToList();
        return new FunctionNode
        {
            Parameters = parameters,
            Calls = inside
                .Select(x => x switch
                {
                    InvocationExpressionSyntax invocation => Call(invocation),
                    ArgumentSyntax { Expression: IdentifierNameSyntax or MemberAccessExpressionSyntax } argument
                        when argument.Parent?.Parent is not InvocationExpressionSyntax named || !IsNameOf(named) => Reference(argument.Expression),
                    _ => null
                })
                .OfType<CallNode>()
                .ToList(),
            Creations = inside.OfType<ObjectCreationExpressionSyntax>().Select(Creation).OfType<CreationNode>().ToList(),
            Assignments = inside.OfType<AssignmentExpressionSyntax>()
                .Where(x => x.IsKind(SyntaxKind.SimpleAssignmentExpression) && x.Parent is not InitializerExpressionSyntax)
                .Select(x => new AssignmentNode(Normalise(x.Left), Value(x.Right, x.SpanStart), CSharpReader.SpanOf(x, file))
                {
                    Receiver = x.Left is MemberAccessExpressionSyntax { Expression: not ThisExpressionSyntax and not BaseExpressionSyntax } access ? Value(access.Expression, x.SpanStart) : null
                })
                .ToList(),
            Changes = inside.Select(Changed).OfType<ExpressionSyntax>().Select(Normalise).ToList(),
            // Each property or field path the code types, read where written: board.Cards of a Board parameter is a List<Card>.
            // Not a call's name (board.Clear()), nor what an assignment sets, nor a name nameof(board.Cards) writes as a
            // string. Worked out only when asked.
            ReadsOf = () => inside.OfType<MemberAccessExpressionSyntax>()
                .Where(x => !(x.Parent is InvocationExpressionSyntax invoked && invoked.Expression == x)
                            && !(x.Parent is AssignmentExpressionSyntax assigned && assigned.Left == x)
                            && !x.Ancestors().TakeWhile(a => !IsFunction(a)).OfType<InvocationExpressionSyntax>().Any(IsNameOf))
                .Select(x => Value(x, x.SpanStart, sourced: false))
                .Where(x => x.IsKnown)
                .ToList(),
            LoopsOf = () => inside.OfType<ForEachStatementSyntax>().Select(x => (x.Identifier.Text, Normalise(x.Expression))).ToList(),
            // An expression body that throws (=> throw new NotSupportedException()) returns nothing.
            Returns = returned is ThrowExpressionSyntax ? []
                : returned is not null ? [Value(returned, returned.SpanStart)]
                : inside.OfType<ReturnStatementSyntax>()
                    .Where(x => x.Expression is not null && x.Ancestors().FirstOrDefault(IsFunction) == function)
                    .Select(x => Value(x.Expression!, x.Expression!.SpanStart))
                    .ToList(),
            StepsOf = steps,
            IsAsync = isAsync,
            Text = text,
            At = at
        };
    }

    /// <summary>What a node changes other than with a plain <c>=</c>: <c>x += y</c>, <c>x++</c>, <c>ref x</c> or <c>out x</c>.</summary>
    private static ExpressionSyntax? Changed(SyntaxNode node) => node switch
    {
        AssignmentExpressionSyntax assignment when !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) => assignment.Left,
        PrefixUnaryExpressionSyntax prefix when prefix.IsKind(SyntaxKind.PreIncrementExpression) || prefix.IsKind(SyntaxKind.PreDecrementExpression) => prefix.Operand,
        PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.PostIncrementExpression) || postfix.IsKind(SyntaxKind.PostDecrementExpression) => postfix.Operand,
        ArgumentSyntax argument when argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword) => argument.Expression,
        _ => null
    };

    /// <summary>A lambda or anonymous method as its own unit.</summary>
    private FunctionNode Lambda(AnonymousFunctionExpressionSyntax lambda)
    {
        if (_lambdas.TryGetValue(lambda, out var known))
        {
            return known;
        }

        return _lambdas[lambda] = Function(lambda, [lambda], LambdaParameters(lambda), lambda.ExpressionBody, lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword),
            Normalise(lambda), CSharpReader.SpanOf(lambda, file));
    }

    /// <summary>A lambda's parameters, the same nodes for its unit and for the values that name them.</summary>
    private IReadOnlyList<ParameterNode> LambdaParameters(AnonymousFunctionExpressionSyntax lambda)
    {
        if (!_lambdaParameters.TryGetValue(lambda, out var parameters))
        {
            _lambdaParameters[lambda] = parameters = CSharpReader.ParametersOf(Parameters(lambda), file);
        }

        return parameters;
    }

    /// <summary>Code that runs as its own unit: a nested lambda's or local function's <c>return</c> isn't its container's.</summary>
    private static bool IsFunction(SyntaxNode node) => node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or BaseMethodDeclarationSyntax or AccessorDeclarationSyntax;

    private static bool IsOwn(SyntaxNode node) => !IsFunction(node);

    private CallNode? Call(InvocationExpressionSyntax invocation)
    {
        if (_calls.TryGetValue(invocation, out var known))
        {
            return known;
        }

        // nameof(x) is a string, not a call.
        if (IsNameOf(invocation) || Resolve(invocation.Expression, invocation.ArgumentList.Arguments.Count, invocation.SpanStart, 0) is not { } call)
        {
            return _calls[invocation] = null;
        }

        return _calls[invocation] = new CallNode
        {
            Name = call.Name,
            Receiver = call.Receiver,
            ReceiverType = call.ReceiverType,
            On = invocation.Expression is MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax on } ? Call(on) : null,
            Arguments = invocation.ArgumentList.Arguments.Select(x => Value(x.Expression, invocation.SpanStart, name: x.NameColon?.Name.Identifier.Text)).ToList(),
            TypeArguments = TypeArgumentsOf(invocation.Expression),
            // Of several overloads, the one the arguments' types fit: Logout(vm) with a LogoutViewModel is Logout(LogoutInputModel).
            Target = Fitting(call.Targets, invocation, 0) is [var target] ? target : null,
            Text = Normalise(invocation),
            CanonicalOf = () => CSharpReader.Canonical(invocation),
            At = CSharpReader.SpanOf(invocation, file)
        };
    }

    /// <summary>
    /// A method group passed as a value (<c>items.ForEach(Audit)</c>). C# writes it as any other name, so a name is one only
    /// when the code doesn't type it as a value and an in-scope method has it.
    /// </summary>
    private CallNode? Reference(ExpressionSyntax expression)
    {
        if (_references.TryGetValue(expression, out var known))
        {
            return known;
        }

        if (TypesOf(expression, expression.SpanStart, 0).Known || Resolve(expression, null, expression.SpanStart, 0) is not { Targets.Count: > 0 } call)
        {
            return _references[expression] = null;
        }

        return _references[expression] = new CallNode
        {
            Name = call.Name,
            Receiver = call.Receiver,
            ReceiverType = call.ReceiverType,
            TypeArguments = TypeArgumentsOf(expression),
            IsReference = true,
            Target = call.Targets is [var target] ? target : null,
            Text = Normalise(expression),
            CanonicalOf = () => CSharpReader.Canonical(expression),
            At = CSharpReader.SpanOf(expression, file)
        };
    }

    /// <summary>A call's or method group's name, what it is made on and that's type, and the methods it can reach.</summary>
    /// <param name="arguments">Its number of arguments; null for a method group.</param>
    private (string Name, string? Receiver, TypeRefNode? ReceiverType, IReadOnlyList<CallTarget> Targets)? Resolve(ExpressionSyntax expression, int? arguments, int before, int depth)
    {
        var (name, receiver) = expression switch
        {
            SimpleNameSyntax simple => (simple.Identifier.Text, null),
            MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access => (access.Name.Identifier.Text, null),
            MemberAccessExpressionSyntax access => (access.Name.Identifier.Text, access.Expression),
            // item?.RemoveStock(units): made on what the ?. is applied to.
            MemberBindingExpressionSyntax binding => (binding.Name.Identifier.Text, ConditionalOf(binding)?.Expression),
            _ => ((string?)null, (ExpressionSyntax?)null)
        };
        if (name is null)
        {
            return null;
        }

        var receiverType = receiver is null ? Unknown : TypesOf(receiver, before, depth);
        var typed = receiverType is { Known: true, Types: [var only] } ? only : null;
        // The .Value of _conversation?.Value.Record(...) is written from what the ?. is applied to: _conversation?.Value.
        var written = receiver is null ? null
            : receiver is MemberBindingExpressionSyntax bound && ConditionalOf(bound) is { } conditional
                ? $"{Normalise(conditional.Expression)}?{Normalise(bound)}"
                : Normalise(Unsuppressed(receiver));
        return (name, written, typed, graph.Targets(name, written, typed, arguments, owner));
    }

    /// <summary>The type arguments a call or method group is given: <c>AddScoped&lt;IOrderRepository, OrderRepository&gt;</c>.</summary>
    private static IReadOnlyList<TypeRefNode> TypeArgumentsOf(ExpressionSyntax expression) =>
        expression switch
        {
            GenericNameSyntax generic => generic.TypeArgumentList.Arguments.Select(CSharpReader.TypeRef).ToList(),
            MemberAccessExpressionSyntax { Name: GenericNameSyntax generic } => generic.TypeArgumentList.Arguments.Select(CSharpReader.TypeRef).ToList(),
            _ => []
        };

    private static bool IsNameOf(InvocationExpressionSyntax invocation) =>
        invocation is { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" }, ArgumentList.Arguments.Count: 1 };

    /// <param name="sourced">
    /// Whether it says where it comes from (<see cref="ValueNode.Joined"/>, <see cref="ValueNode.Given"/> and the like); not for
    /// an interpolation hole with a format, whose text isn't its value's.
    /// </param>
    /// <param name="name">A named argument's name (<c>status: "Paid"</c>).</param>
    private ValueNode Value(ExpressionSyntax expression, int before, bool sourced = true, string? name = null)
    {
        var (types, known) = TypesOf(expression, before, 0);
        var bare = Bare(expression);
        return new ValueNode
        {
            Text = Normalise(expression),
            Name = name,
            Types = types,
            IsKnown = known && types.Count > 0,
            Literal = CSharpReader.LiteralOf(expression, file, x => Value(x, before), x => Value(x, before, sourced: false)),
            Creations = types.Select(x => _createdBy.TryGetValue(x, out var creation) ? Creation(creation) : null).OfType<CreationNode>().ToList(),
            Function = Unwrapped(expression) is AnonymousFunctionExpressionSyntax lambda ? Lambda(lambda) : null,
            // A tuple literal's items, as an array literal's are in the other languages: (headRef, new TeamPullRequest(...)).
            Items = sourced && bare is TupleExpressionSyntax tuple ? tuple.Arguments.Select(x => Value(x.Expression, before)).ToList() : [],
            Joined = sourced ? Joined(bare, before) : [],
            GivenOf = sourced ? () => Given(bare, before) : null,
            Parameter = sourced && bare is IdentifierNameSyntax named && Local(named, before) is null ? ParameterOf(named) : null,
            Field = sourced ? FieldRead(bare, before) : null,
            // An awaited call's value is what the call gives once awaited: await factory.MakeAsync(id) is MakeAsync's, and so is
            // await factory.MakeAsync(id).ConfigureAwait(false).
            Call = sourced && Invoked(bare is AwaitExpressionSyntax awaited ? Bare(Configured(awaited.Expression)) : bare) is { } invocation ? Call(invocation) : null,
            Trimmed = sourced ? Trimmed(bare, before) : null,
            Local = sourced && bare is IdentifierNameSyntax read ? LocalName(read, before) : null,
            IndexedOf = sourced && bare is ElementAccessExpressionSyntax { ArgumentList.Arguments: [var index] } element
                ? () => new IndexNode(Value(element.Expression, before), Value(index.Expression, before))
                : null,
            LengthOfOf = sourced && bare is MemberAccessExpressionSyntax { Name.Identifier.Text: "Length" or "Count" } length && length.Parent is not InvocationExpressionSyntax
                ? () => Value(length.Expression, before)
                : null,
            OperationOf = sourced ? () => Operation(bare, before) : null,
            CoalescedOf = sourced && bare is BinaryExpressionSyntax coalesce && coalesce.IsKind(SyntaxKind.CoalesceExpression)
                ? () => new CoalesceNode(Value(coalesce.Left, before), Value(coalesce.Right, before))
                : null,
            ConditionalOf = sourced && bare is ConditionalExpressionSyntax conditional
                ? () => new ConditionalNode(Value(conditional.Condition, before), Value(conditional.WhenTrue, before), Value(conditional.WhenFalse, before))
                : null,
            At = CSharpReader.SpanOf(expression, file)
        };
    }

    /// <summary>The operators <see cref="ValueNode.Operation"/> gives, by their syntax.</summary>
    private static readonly Dictionary<SyntaxKind, string> Operators = new()
    {
        [SyntaxKind.EqualsExpression] = "==", [SyntaxKind.NotEqualsExpression] = "!=",
        [SyntaxKind.LessThanExpression] = "<", [SyntaxKind.LessThanOrEqualExpression] = "<=",
        [SyntaxKind.GreaterThanExpression] = ">", [SyntaxKind.GreaterThanOrEqualExpression] = ">=",
        [SyntaxKind.LogicalAndExpression] = "&&", [SyntaxKind.LogicalOrExpression] = "||",
        [SyntaxKind.SubtractExpression] = "-"
    };

    /// <summary>A comparison, logical operator or subtraction, and a test for null (<c>x is null</c>, <c>x is not null</c>).</summary>
    private OperationNode? Operation(ExpressionSyntax bare, int before) => bare switch
    {
        BinaryExpressionSyntax binary when Operators.TryGetValue(binary.Kind(), out var written) =>
            new OperationNode(written, [Value(binary.Left, before), Value(binary.Right, before)]),
        PrefixUnaryExpressionSyntax not when not.IsKind(SyntaxKind.LogicalNotExpression) => new OperationNode("!", [Value(not.Operand, before)]),
        IsPatternExpressionSyntax { Pattern: ConstantPatternSyntax { Expression: LiteralExpressionSyntax empty } } test when empty.IsKind(SyntaxKind.NullLiteralExpression) =>
            new OperationNode("==", [Value(test.Expression, before), Value(empty, before)]),
        IsPatternExpressionSyntax { Pattern: UnaryPatternSyntax { Pattern: ConstantPatternSyntax { Expression: LiteralExpressionSyntax empty } } } test when empty.IsKind(SyntaxKind.NullLiteralExpression) =>
            new OperationNode("!=", [Value(test.Expression, before), Value(empty, before)]),
        _ => null
    };

    /// <summary>The local a name reads, by its name: one the unit declares before the use, or a loop's variable.</summary>
    private string? LocalName(IdentifierNameSyntax identifier, int before)
    {
        var name = identifier.Identifier.Text;
        return Local(identifier, before) is not null || identifier.Ancestors().OfType<ForEachStatementSyntax>().Any(x => x.Identifier.Text == name) ? name : null;
    }

    /// <summary>
    /// A method's block body as steps (<see cref="FunctionNode.Steps"/>); null when a statement in it is one no step describes:
    /// a <c>break</c>, <c>continue</c>, <c>try</c>, <c>switch</c>, <c>do</c>, <c>using</c> block or <c>yield</c>, an
    /// assignment into an item or one inside a condition or value, which steps don't run.
    /// </summary>
    private IReadOnlyList<StepNode>? Steps(BlockSyntax block)
    {
        var steps = new List<StepNode>();
        return block.Statements.All(x => Lower(x, steps)) ? steps : null;
    }

    private bool Lower(StatementSyntax statement, List<StepNode> steps)
    {
        var at = CSharpReader.SpanOf(statement, file);
        switch (statement)
        {
            case BlockSyntax block:
                return block.Statements.All(x => Lower(x, steps));
            case EmptyStatementSyntax or LocalFunctionStatementSyntax:
                return true;
            case LocalDeclarationStatementSyntax declaration:
                foreach (var variable in declaration.Declaration.Variables)
                {
                    if (variable.Initializer is { Value: var initializer } && Changes(initializer))
                    {
                        return false;
                    }

                    steps.Add(new SetStep(variable.Identifier.Text, variable.Initializer is { Value: var declared } ? Value(declared, declared.SpanStart) : null, at));
                }

                return true;
            case ExpressionStatementSyntax expression:
                return LowerExpression(expression.Expression, at, steps);
            case IfStatementSyntax branch:
            {
                var then = new List<StepNode>();
                var otherwise = new List<StepNode>();
                if (Changes(branch.Condition) || !Lower(branch.Statement, then) || branch.Else is { } other && !Lower(other.Statement, otherwise))
                {
                    return false;
                }

                steps.Add(new IfStep(Value(branch.Condition, branch.Condition.SpanStart), then, otherwise, at));
                return true;
            }
            case ForStatementSyntax loop:
            {
                // A loop with no condition runs until a break, which no step describes.
                if (loop.Condition is not { } condition || Changes(condition))
                {
                    return false;
                }

                foreach (var variable in loop.Declaration?.Variables ?? [])
                {
                    steps.Add(new SetStep(variable.Identifier.Text, variable.Initializer is { Value: var counter } ? Value(counter, counter.SpanStart) : null, at));
                }

                var body = new List<StepNode>();
                var next = new List<StepNode>();
                if (!loop.Initializers.All(x => LowerExpression(x, at, steps)) || !Lower(loop.Statement, body) || !loop.Incrementors.All(x => LowerExpression(x, at, next)))
                {
                    return false;
                }

                steps.Add(new LoopStep(Value(condition, condition.SpanStart), body, next, at));
                return true;
            }
            case WhileStatementSyntax loop:
            {
                var body = new List<StepNode>();
                if (Changes(loop.Condition) || !Lower(loop.Statement, body))
                {
                    return false;
                }

                steps.Add(new LoopStep(Value(loop.Condition, loop.Condition.SpanStart), body, [], at));
                return true;
            }
            case ForEachStatementSyntax each:
            {
                var body = new List<StepNode>();
                if (Changes(each.Expression) || !Lower(each.Statement, body))
                {
                    return false;
                }

                steps.Add(new EachStep(each.Identifier.Text, Value(each.Expression, each.Expression.SpanStart), body, at));
                return true;
            }
            case ReturnStatementSyntax returned:
                if (returned.Expression is { } result && Changes(result))
                {
                    return false;
                }

                steps.Add(new ReturnStep(returned.Expression is { } value ? Value(value, value.SpanStart) : null, at));
                return true;
            case ThrowStatementSyntax:
                steps.Add(new ThrowStep(at));
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// An expression statement as steps: an assignment to a local or parameter is the value it gives it (a compound one or an
    /// increment written out); one to a field or property gives no local a value; a call gives none either, but may change
    /// what it is handed (<see cref="TouchStep"/>), and any local it assigns, in a lambda or through <c>out</c>, is no longer
    /// known. An assignment into an item can't be followed.
    /// </summary>
    private bool LowerExpression(ExpressionSyntax expression, Span at, List<StepNode> steps)
    {
        switch (expression)
        {
            case AssignmentExpressionSyntax { Left: IdentifierNameSyntax target } assignment when IsLocalOrParameter(target, assignment.SpanStart):
            {
                if (Changes(assignment.Right))
                {
                    return false;
                }

                var value = assignment.Kind() switch
                {
                    SyntaxKind.SimpleAssignmentExpression => Value(assignment.Right, assignment.Right.SpanStart),
                    SyntaxKind.AddAssignmentExpression => Combined(assignment, target, Value(assignment.Right, assignment.Right.SpanStart), "+"),
                    SyntaxKind.SubtractAssignmentExpression => Combined(assignment, target, Value(assignment.Right, assignment.Right.SpanStart), "-"),
                    _ => null
                };
                if (value is null)
                {
                    return false;
                }

                steps.Add(new SetStep(target.Identifier.Text, value, at));
                return true;
            }
            case AssignmentExpressionSyntax { Left: IdentifierNameSyntax or MemberAccessExpressionSyntax } assignment:
                // A field or property: no local changes, unless the value assigns one.
                return !Changes(assignment.Right);
            case PostfixUnaryExpressionSyntax { Operand: IdentifierNameSyntax target } step when IsLocalOrParameter(target, step.SpanStart):
                steps.Add(new SetStep(target.Identifier.Text, Combined(step, target, One(step), step.IsKind(SyntaxKind.PostIncrementExpression) ? "+" : "-"), at));
                return true;
            case PrefixUnaryExpressionSyntax { Operand: IdentifierNameSyntax target } step when IsLocalOrParameter(target, step.SpanStart)
                                                                                                && (step.IsKind(SyntaxKind.PreIncrementExpression) || step.IsKind(SyntaxKind.PreDecrementExpression)):
                steps.Add(new SetStep(target.Identifier.Text, Combined(step, target, One(step), step.IsKind(SyntaxKind.PreIncrementExpression) ? "+" : "-"), at));
                return true;
            case InvocationExpressionSyntax or AwaitExpressionSyntax or ObjectCreationExpressionSyntax or ConditionalAccessExpressionSyntax:
            {
                var named = expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
                    .Where(x => IsLocalOrParameter(x, expression.SpanStart))
                    .Select(x => x.Identifier.Text)
                    .Distinct()
                    .ToList();
                foreach (var changed in expression.DescendantNodesAndSelf().Select(x => x is AssignmentExpressionSyntax assigned ? assigned.Left : Changed(x))
                             .OfType<ExpressionSyntax>().Select(Bare).OfType<IdentifierNameSyntax>().Select(x => x.Identifier.Text).Distinct())
                {
                    steps.Add(new SetStep(changed, null, at));
                }

                foreach (var declared in expression.DescendantNodes().OfType<SingleVariableDesignationSyntax>())
                {
                    steps.Add(new SetStep(declared.Identifier.Text, null, at));
                }

                if (named.Count > 0)
                {
                    steps.Add(new TouchStep(named, at));
                }

                return true;
            }
            default:
                return false;
        }
    }

    /// <summary>The expression gives something a value as it is read: an assignment, an increment, a <c>ref</c> or <c>out</c> argument.</summary>
    private static bool Changes(ExpressionSyntax expression) =>
        expression.DescendantNodesAndSelf().Any(x => x is AssignmentExpressionSyntax || Changed(x) is not null);

    /// <summary>A name is a local declared before the position, a loop's variable, or a parameter.</summary>
    private bool IsLocalOrParameter(IdentifierNameSyntax identifier, int position) => LocalName(identifier, position + 1) is not null || IsParameter(identifier);

    /// <summary><c>x += y</c>, <c>x++</c> and the like written out as the value they give: <c>x + y</c>, <c>x + 1</c>.</summary>
    private ValueNode Combined(ExpressionSyntax written, IdentifierNameSyntax target, ValueNode operand, string op)
    {
        var current = Value(target, target.SpanStart);
        return op == "+"
            ? new ValueNode { Text = Normalise(written), Joined = [current, operand], At = CSharpReader.SpanOf(written, file) }
            : new ValueNode { Text = Normalise(written), OperationOf = () => new OperationNode("-", [current, operand]), At = CSharpReader.SpanOf(written, file) };
    }

    private ValueNode One(ExpressionSyntax at) => new() { Text = "1", Literal = new LiteralNode { Kind = "number", Value = "1" }, At = CSharpReader.SpanOf(at, file) };

    private static ExpressionSyntax Unwrapped(ExpressionSyntax expression) => expression is ParenthesizedExpressionSyntax parenthesized ? Unwrapped(parenthesized.Expression) : expression;

    /// <summary>What is awaited under <c>ConfigureAwait(...)</c>, which changes only where the code resumes: <c>MakeAsync(id)</c> in <c>MakeAsync(id).ConfigureAwait(false)</c>.</summary>
    private static ExpressionSyntax Configured(ExpressionSyntax awaited) =>
        Unwrapped(awaited) is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "ConfigureAwait" } access, ArgumentList.Arguments.Count: 1 }
            ? access.Expression
            : awaited;

    /// <summary>What a value is under its parentheses, casts, <c>as</c> and <c>!</c>, none of which change its text.</summary>
    /// <summary>
    /// The call a value is the result of: the invocation itself, or the one a <c>?.</c> chain ends in, whose result the chain is
    /// when what it starts from isn't null (<c>dto.Types?.Select(x =&gt; new TeamWorkItemType(x.Id)).ToList()</c> is
    /// <c>ToList</c>'s).
    /// </summary>
    private static InvocationExpressionSyntax? Invoked(ExpressionSyntax expression) => expression switch
    {
        InvocationExpressionSyntax invocation => invocation,
        ConditionalAccessExpressionSyntax conditional => Invoked(conditional.WhenNotNull),
        _ => null
    };

    private static ExpressionSyntax Bare(ExpressionSyntax expression) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => Bare(parenthesized.Expression),
        CastExpressionSyntax cast => Bare(cast.Expression),
        PostfixUnaryExpressionSyntax suppressed when suppressed.IsKind(SyntaxKind.SuppressNullableWarningExpression) => Bare(suppressed.Operand),
        BinaryExpressionSyntax converted when converted.IsKind(SyntaxKind.AsExpression) => Bare(converted.Left),
        _ => expression
    };

    /// <summary>A <c>+</c> chain's operands, or <c>string.Concat</c>'s arguments.</summary>
    private IReadOnlyList<ValueNode> Joined(ExpressionSyntax bare, int before) => bare switch
    {
        BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression) => Operands(binary).Select(x => Value(x, before)).ToList(),
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: PredefinedTypeSyntax { Keyword.Text: "string" } or IdentifierNameSyntax { Identifier.Text: "String" }, Name.Identifier.Text: "Concat" } } concat
            => concat.ArgumentList.Arguments.Select(x => Value(x.Expression, before)).ToList(),
        _ => []
    };

    private static IEnumerable<ExpressionSyntax> Operands(BinaryExpressionSyntax binary) =>
        (binary.Left is BinaryExpressionSyntax left && left.IsKind(SyntaxKind.AddExpression) ? Operands(left) : [binary.Left]).Append(binary.Right);

    /// <summary>
    /// The values it stands for: a local's (<see cref="LocalValues"/>), a conditional's branches, a switch expression's arms,
    /// both sides of a <c>??</c>, what <c>x.ToString()</c> and <c>new Uri(x)</c> are made from.
    /// </summary>
    private IReadOnlyList<ValueNode> Given(ExpressionSyntax bare, int before) => bare switch
    {
        // A change other than a plain = (filterQs += "&") is a way it is given whose text isn't known.
        IdentifierNameSyntax identifier when Local(identifier, before) is { } local =>
        [
            ..OutDeclared(local) is { } argument ? [OutValue(argument)] : Array.Empty<ValueNode>(),
            ..LocalValues(local, identifier.Identifier.Text, before).Select(x => Value(x, x.SpanStart)),
            ..Nodes.Where(x => x.SpanStart > local.SpanStart && x.SpanStart < before)
                .Where(x => Changed(x) is IdentifierNameSyntax changed && changed.Identifier.Text == identifier.Identifier.Text)
                .Select(x => new ValueNode { Text = Normalise(x), At = CSharpReader.SpanOf(x, file) })
        ],
        // A loop's variable is given each item of what it loops over: foreach (var order in orders).
        IdentifierNameSyntax item when item.Ancestors().OfType<ForEachStatementSyntax>().FirstOrDefault(x => x.Identifier.Text == item.Identifier.Text) is { } loop =>
            [Value(loop.Expression, loop.Expression.SpanStart)],
        ConditionalExpressionSyntax conditional => [Value(conditional.WhenTrue, before), Value(conditional.WhenFalse, before)],
        SwitchExpressionSyntax @switch => Arms(@switch).Select(x => Value(x, before)).ToList(),
        BinaryExpressionSyntax coalesce when coalesce.IsKind(SyntaxKind.CoalesceExpression) => [Value(coalesce.Left, before), Value(coalesce.Right, before)],
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "ToString" } access, ArgumentList.Arguments.Count: 0 } => [Value(access.Expression, before)],
        ObjectCreationExpressionSyntax { ArgumentList.Arguments: [var uri, ..] } creation when creation.Type.ToString() is "Uri" or "System.Uri" => [Value(uri.Expression, before)],
        _ => []
    };

    /// <summary>What a switch expression's arms give; an arm that throws gives nothing.</summary>
    private static IEnumerable<ExpressionSyntax> Arms(SwitchExpressionSyntax @switch) =>
        @switch.Arms.Select(x => x.Expression).Where(x => x is not ThrowExpressionSyntax);

    /// <summary>The parameter of this member or of a lambda in it that a name is, as the unit's own node.</summary>
    private ParameterNode? ParameterOf(IdentifierNameSyntax identifier)
    {
        var name = identifier.Identifier.Text;
        foreach (var ancestor in identifier.Ancestors())
        {
            var index = Parameters(ancestor).ToList().FindIndex(x => x.Identifier.Text == name);
            if (index < 0)
            {
                continue;
            }

            var parameters = ancestor switch
            {
                BaseMethodDeclarationSyntax method when method == _declaration => _declarationParameters,
                AnonymousFunctionExpressionSyntax lambda => LambdaParameters(lambda),
                _ => []
            };
            return index < parameters.Count ? parameters[index] : null;
        }

        return null;
    }

    /// <summary>
    /// The field or property a value reads: the type's own, by name or on <c>this</c>, unless a local or parameter has the
    /// name; or, through a type's name, another in-scope type's (<c>Routes.Catalog</c>).
    /// </summary>
    private FieldRef? FieldRead(ExpressionSyntax bare, int before) => bare switch
    {
        IdentifierNameSyntax identifier when Local(identifier, before) is null && !IsParameter(identifier) => graph.FieldOf(owner, identifier.Identifier.Text),
        MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access => graph.FieldOf(owner, access.Name.Identifier.Text),
        MemberAccessExpressionSyntax access when NamedType(access.Expression, before) is { } type => graph.FieldOf(type, access.Name.Identifier.Text),
        _ => null
    };

    /// <summary>The in-scope type a name or qualified name is, when it isn't a value the code has under that name.</summary>
    private TypeNode? NamedType(ExpressionSyntax expression, int before)
    {
        var first = expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().FirstOrDefault();
        if (first is null || expression.DescendantNodesAndSelf().Any(x => x is not (IdentifierNameSyntax or MemberAccessExpressionSyntax))
            || Local(first, before) is not null || IsParameter(first) || graph.FieldOf(owner, first.Identifier.Text) is not null)
        {
            return null;
        }

        var written = Normalise(expression);
        return graph.TypeFor(new TypeRefNode { Text = written, Name = written[(written.LastIndexOf('.') + 1)..], QualifiedName = written }, owner);
    }

    private static bool IsParameter(IdentifierNameSyntax identifier) => identifier.Ancestors().SelectMany(Parameters).Any(x => x.Identifier.Text == identifier.Identifier.Text);

    /// <summary>
    /// A trim, when the characters it trims are written: <c>uri.TrimEnd('&amp;', '?')</c>, <c>name.Trim()</c>, or one array of
    /// them (<see cref="TrimCharacters"/>).
    /// </summary>
    private TrimNode? Trimmed(ExpressionSyntax bare, int before) =>
        bare is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Trim" or "TrimStart" or "TrimEnd" } access } invocation
        && TrimCharacters(invocation.ArgumentList.Arguments, before) is { } characters
            ? new TrimNode(Value(access.Expression, before), access.Name.Identifier.Text != "TrimEnd", access.Name.Identifier.Text != "TrimStart", characters)
            : null;

    /// <summary>
    /// The characters a trim is given: each a char literal, or one array of them, written in place (<c>new[] { '/', '\\' }</c>,
    /// <c>['/', '\\']</c>) or held by a <c>readonly</c> field of the type (<c>private static readonly char[] _trims = { '\\', '/' };</c>).
    /// Null when the code computes them.
    /// </summary>
    private IReadOnlyList<char>? TrimCharacters(SeparatedSyntaxList<ArgumentSyntax> arguments, int before)
    {
        if (arguments.All(x => CharOf(x.Expression) is not null))
        {
            return arguments.Select(x => CharOf(x.Expression)!.Value).ToList();
        }

        if (arguments is not [var only])
        {
            return null;
        }

        var array = only.Expression switch
        {
            IdentifierNameSyntax name when Local(name, before) is null && !IsParameter(name) => HeldArray(name.Identifier.Text),
            MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax, Name: var name } => HeldArray(name.Identifier.Text),
            var written => written
        };
        IEnumerable<ExpressionSyntax>? items = array switch
        {
            ArrayCreationExpressionSyntax { Initializer: { } initializer } => initializer.Expressions,
            ImplicitArrayCreationExpressionSyntax { Initializer: var initializer } => initializer.Expressions,
            InitializerExpressionSyntax initializer when initializer.IsKind(SyntaxKind.ArrayInitializerExpression) => initializer.Expressions,
            CollectionExpressionSyntax collection when collection.Elements.All(x => x is ExpressionElementSyntax) => collection.Elements.Cast<ExpressionElementSyntax>().Select(x => x.Expression),
            _ => null
        };
        var characters = items?.Select(CharOf).ToList();
        return characters is not null && characters.All(x => x is not null) ? characters.Select(x => x!.Value).ToList() : null;
    }

    private static char? CharOf(ExpressionSyntax expression) =>
        expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.CharacterLiteralExpression) ? (char)literal.Token.Value! : null;

    /// <summary>What a <c>readonly</c> field of the type declaring this code is initialized with; null for any other field.</summary>
    private ExpressionSyntax? HeldArray(string name) =>
        roots.FirstOrDefault()?.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault()?.Members.OfType<FieldDeclarationSyntax>()
            .Where(x => x.Modifiers.Any(SyntaxKind.ReadOnlyKeyword))
            .SelectMany(x => x.Declaration.Variables)
            .FirstOrDefault(x => x.Identifier.Text == name)?.Initializer?.Value;

    /// <summary>A creation, with what it is given; null while it is being read, as when invalid code passes a local to its own initializer.</summary>
    private CreationNode? Creation(ObjectCreationExpressionSyntax creation)
    {
        if (_creations.TryGetValue(creation, out var known))
        {
            return known;
        }

        _creations[creation] = null;
        var initializer = creation.Initializer;
        return _creations[creation] = new CreationNode
        {
            Type = Created(creation),
            Arguments = creation.ArgumentList?.Arguments.Select(x => Value(x.Expression, creation.SpanStart, name: x.NameColon?.Name.Identifier.Text)).ToList() ?? [],
            Initializers = initializer is not null && initializer.IsKind(SyntaxKind.ObjectInitializerExpression)
                ? initializer.Expressions.OfType<AssignmentExpressionSyntax>()
                    .Select(x => new InitializerNode(x.Left is IdentifierNameSyntax name ? name.Identifier.Text : Normalise(x.Left), Value(x.Right, creation.SpanStart)))
                    .ToList()
                : [],
            Items = initializer is not null && initializer.IsKind(SyntaxKind.CollectionInitializerExpression)
                ? initializer.Expressions.Select(x => Value(x, creation.SpanStart)).ToList()
                : [],
            Text = Normalise(creation),
            At = CSharpReader.SpanOf(creation, file)
        };
    }

    private TypeRefNode Created(ObjectCreationExpressionSyntax creation)
    {
        if (!_created.TryGetValue(creation, out var type))
        {
            _created[creation] = type = CSharpReader.TypeRef(creation.Type);
            _createdBy[type] = creation;
        }

        return type;
    }

    /// <summary>The types an expression can be, and whether every way it is given is known (<see cref="ValueNode"/>).</summary>
    private (List<TypeRefNode> Types, bool Known) TypesOf(ExpressionSyntax expression, int before, int depth)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return TypesOf(parenthesized.Expression, before, depth);
            // customer.Addresses! is customer.Addresses: the ! only quiets a nullable warning.
            case PostfixUnaryExpressionSyntax suppressed when suppressed.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                return TypesOf(suppressed.Operand, before, depth);
            case ObjectCreationExpressionSyntax creation:
                return ([Created(creation)], true);
            case CastExpressionSyntax cast:
                return Cast(TypesOf(cast.Expression, before, depth), cast.Type);
            case BinaryExpressionSyntax { Right: TypeSyntax type } binary when binary.IsKind(SyntaxKind.AsExpression):
                return Cast(TypesOf(binary.Left, before, depth), type);
            // A comparison, a logical operator and a type test are a bool, whatever they compare: x.ToLowerInvariant() == "y".
            case BinaryExpressionSyntax when Comparisons.Contains(expression.Kind()):
            case PrefixUnaryExpressionSyntax when expression.IsKind(SyntaxKind.LogicalNotExpression):
            case IsPatternExpressionSyntax:
                return ([Predefined("bool")], true);
            // A signed number is the number's type, as the compiler gives it: -1.00m is a decimal. Only the types C# keeps
            // under a sign; a smaller one is promoted, so isn't its own.
            case PrefixUnaryExpressionSyntax signed when signed.IsKind(SyntaxKind.UnaryMinusExpression) || signed.IsKind(SyntaxKind.UnaryPlusExpression):
            {
                var operand = TypesOf(signed.Operand, before, depth);
                return operand is { Known: true, Types: [{ Name: "int" or "long" or "float" or "double" or "decimal" }] } ? operand : Unknown;
            }
            // string.Empty, the one constant of string's own it reads.
            case MemberAccessExpressionSyntax { Expression: PredefinedTypeSyntax { Keyword.Text: "string" } or IdentifierNameSyntax { Identifier.Text: "String" }, Name.Identifier.Text: "Empty" }:
                return ([Predefined("string")], true);
            case ConditionalExpressionSyntax conditional:
            {
                var whenTrue = TypesOf(conditional.WhenTrue, before, depth);
                var whenFalse = TypesOf(conditional.WhenFalse, before, depth);
                return ([..whenTrue.Types, ..whenFalse.Types], whenTrue.Known && whenFalse.Known);
            }
            case SwitchExpressionSyntax @switch:
            {
                var arms = Arms(@switch).Select(x => TypesOf(x, before, depth)).ToList();
                return (arms.SelectMany(x => x.Types).ToList(), arms.All(x => x.Known));
            }
            case ThisExpressionSyntax:
                return ([OwnerRef()], true);
            case InvocationExpressionSyntax invocation when depth < MaxDepth && !IsNameOf(invocation):
            {
                // A name or property path the call is made on is part of the call, as a query chain's start is, so typing it
                // spends no depth: var item = files.FirstOrDefault(...) after var files = config.Files.ToList() after
                // var config = Load(...) is three locals, not six steps. Another call's result does, so a fluent chain
                // however long is read only so far.
                if (Resolve(invocation.Expression, invocation.ArgumentList.Arguments.Count, invocation.SpanStart, OnAName(invocation.Expression) ? depth : depth + 1) is not { } resolved)
                {
                    return Unknown;
                }

                // What the method it reaches returns, with the type arguments the call passes; of several overloads, the
                // ones its arguments' types fit, when they all return the same.
                var typeArguments = TypeArgumentsOf(invocation.Expression);
                if (resolved.Targets.Count > 0)
                {
                    return Fitting(resolved.Targets, invocation, depth + 1)
                               .Select(x => x.ReturnsGiven(typeArguments.Count == 0 && x.Member.TypeParameters.Count > 0 ? Inferred(x, invocation, before, depth + 1) ?? typeArguments : typeArguments,
                                   resolved.ReceiverType))
                               .ToList() is [{ } returns, ..] given
                           && given.All(x => x?.Text == returns.Text)
                        ? ([returns], true)
                        : Unknown;
                }

                if (Tasks(resolved.Name, resolved.Receiver, invocation, typeArguments, before, depth + 1) is { } task)
                {
                    return task;
                }

                // A library's method: what a well-known one gives, or what a query chain does.
                var library = LibraryResults.Of(resolved.Name, resolved.Receiver, resolved.ReceiverType, typeArguments, invocation.ArgumentList.Arguments.Count)
                              ?? Query(invocation, before, depth);
                return library is null ? Unknown : ([library], true);
            }
            case AnonymousObjectCreationExpressionSyntax anonymous:
                return ([Anonymous(anonymous, before, depth)], true);
            case LiteralExpressionSyntax literal when LiteralType(literal) is { } literalType:
                return ([literalType], true);
            case InterpolatedStringExpressionSyntax:
                return ([Predefined("string")], true);
            // An assignment's value has the type of what it assigns to, else of what it assigns: var orchestration =
            // _orchestration = container.Resolve<Orchestrator>() is an Orchestrator.
            case AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression):
            {
                var assignedTo = TypesOf(assignment.Left, before, depth);
                return assignedTo.Known ? assignedTo : TypesOf(assignment.Right, before, depth);
            }
            case AwaitExpressionSyntax awaited:
            {
                // What a Task<T> or ValueTask<T> gives when awaited, ConfigureAwait or not; it's part of the await, so costs no depth.
                var (types, known) = TypesOf(Configured(awaited.Expression), before, depth);
                return known && types.All(x => x is { Name: "Task" or "ValueTask", Arguments.Count: 1 }) ? (types.Select(x => x.Arguments[0]).ToList(), true) : Unknown;
            }
            case IdentifierNameSyntax identifier:
                return Named(identifier, before, depth);
            case MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access:
                return FieldOf(owner, access.Name.Identifier.Text);
            case MemberAccessExpressionSyntax access when depth < MaxDepth:
            {
                // A property path through in-scope types: services.Mediator is OrderServices' Mediator; and a static member
                // through its type's name: TeamWorkItemStore.Current.
                // A well-known wrapper's property is what it holds: _orders.Value of a Lazy<IOrders> is an IOrders. What it is
                // read off is part of the path, so typing that spends no depth unless it is a call's result.
                var (types, known) = TypesOf(access.Expression, before, OnAName(access) ? depth : depth + 1);
                return known && types is [var only] && graph.TypeFor(only, owner) is { } type ? FieldOf(type, access.Name.Identifier.Text)
                    : known && types is [var wrapper] && LibraryResults.Property(wrapper, access.Name.Identifier.Text) is { } held ? ([held], true)
                    : !known && NamedType(access.Expression, before) is { } declaring ? FieldOf(declaring, access.Name.Identifier.Text)
                    : Unknown;
            }
            // a?.M() is M()'s result, and a?.P a's P, when a isn't null: no deeper than a.M() and a.P.
            case ConditionalAccessExpressionSyntax conditional when depth < MaxDepth:
                return Invoked(conditional) is { } invoked ? TypesOf(invoked, before, depth)
                    : conditional.WhenNotNull is MemberBindingExpressionSyntax whenNotNull ? TypesOf(whenNotNull, before, depth)
                    : Unknown;
            // The .P of a?.P.M(): a's P, a call's receiver after the ?.
            case MemberBindingExpressionSyntax binding when depth < MaxDepth
                                                            && ConditionalOf(binding) is { } conditional
                                                            && TypesOf(conditional.Expression, before, depth + 1) is { Known: true, Types: [var on] }:
                return graph.TypeFor(on, owner) is { } holder ? FieldOf(holder, binding.Name.Identifier.Text)
                    : LibraryResults.Property(on, binding.Name.Identifier.Text) is { } wrapped ? ([wrapped], true)
                    : Unknown;
            default:
                return Unknown;
        }
    }

    /// <summary>
    /// A generic method's type arguments the call leaves to the compiler, inferred as C# infers them from what each parameter
    /// typed by one is given: <c>Targeted(new AppPreviewEvaluateRequest { ... }, id)</c> is
    /// <c>Targeted&lt;AppPreviewEvaluateRequest&gt;</c>. Null when one of them isn't a parameter's whole type, or what it is
    /// given has no one known type.
    /// </summary>
    private List<TypeRefNode>? Inferred(CallTarget target, InvocationExpressionSyntax invocation, int before, int depth)
    {
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Any(x => x.NameColon is not null))
        {
            return null;
        }

        var parameters = target.Member.Parameters;
        var inferred = new List<TypeRefNode>();
        foreach (var typeParameter in target.Member.TypeParameters)
        {
            var index = parameters.ToList().FindIndex(x => x.Type is { Arguments.Count: 0, IsArray: false } type && type.Name == typeParameter);
            if (index < 0 || index >= arguments.Count || TypesOf(arguments[index].Expression, before, depth) is not { Known: true, Types: [var given] })
            {
                return null;
            }

            inferred.Add(given);
        }

        return inferred;
    }

    /// <summary>
    /// Of a call's overloads, the ones its arguments' types fit, position by position: an argument whose type the code doesn't
    /// say, or a parameter of <c>object</c> or a type parameter, fits any. A call with named arguments, or none that fit,
    /// keeps them all.
    /// </summary>
    private IReadOnlyList<CallTarget> Fitting(IReadOnlyList<CallTarget> targets, InvocationExpressionSyntax invocation, int depth)
    {
        var arguments = invocation.ArgumentList.Arguments;
        if (targets.Count < 2 || arguments.Any(x => x.NameColon is not null))
        {
            return targets;
        }

        var types = arguments.Select(x => ArgumentType(x.Expression, invocation.SpanStart, depth)).ToList();
        var fitting = targets.Where(target => types.Select((type, i) => type is null || i >= target.Member.Parameters.Count
                                                                          || Fits(target.Member.Parameters[i].Type, type, target)).All(x => x)).ToList();
        return fitting.Count > 0 ? fitting : targets;
    }

    private bool Fits(TypeRefNode? parameter, TypeRefNode argument, CallTarget target)
    {
        if (parameter is null || parameter.Name is "object" or "Object" || target.Member.TypeParameters.Contains(parameter.Name) || target.Type.TypeParameters.Contains(parameter.Name))
        {
            return true;
        }

        if (parameter.IsArray != argument.IsArray)
        {
            return false;
        }

        // The argument's own type, or one it derives from or implements: an in-scope base by its name, as Supertypes gives it
        // qualified (LogoutViewModel : LogoutInputModel fits Logout(LogoutInputModel model)).
        return parameter.Name == argument.Name
               || graph.TypeFor(argument, owner) is { } type && (graph.Supertypes(type).Contains(parameter.Name) || graph.Bases(type).Any(x => x.Name == parameter.Name));
    }

    /// <summary>An argument's type: as the code says, or the enum a member of it names (<c>BidTypeGroup.MarketPlace</c>).</summary>
    private TypeRefNode? ArgumentType(ExpressionSyntax expression, int before, int depth)
    {
        if (TypesOf(expression, before, depth) is { Known: true, Types: [var known] })
        {
            return known;
        }

        return expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax or QualifiedNameSyntax or MemberAccessExpressionSyntax } access
               && graph.TypeFor(CSharpReader.TypeRef(SyntaxFactory.ParseTypeName(access.Expression.ToString())), owner) is { Kind: "enum" } named
            ? new TypeRefNode { Text = named.Name, Name = named.Name, QualifiedName = named.Namespace.Length == 0 ? named.Name : $"{named.Namespace}.{named.Name}" }
            : null;
    }

    /// <summary>
    /// What a query chain gives (<see cref="Sequences"/>): its operators read down to what it starts on, then each applied in
    /// turn, a <c>Select</c> projecting to what its lambda returns and a <c>GroupBy</c> to groups whose type isn't read. A chain
    /// is walked, not recursed into, so however long it is it costs no more stack: a fluent chain can run to hundreds of calls.
    /// </summary>
    private TypeRefNode? Query(InvocationExpressionSyntax invocation, int before, int depth)
    {
        var operators = new List<(string Name, InvocationExpressionSyntax Call)>();
        ExpressionSyntax start = invocation;
        while (start is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call && Sequences.IsOperator(access.Name.Identifier.Text))
        {
            operators.Add((access.Name.Identifier.Text, call));
            start = access.Expression;
        }

        if (operators.Count == 0)
        {
            return null;
        }

        operators.Reverse();

        // A chain that projects first doesn't need what it starts on. What it starts on is part of the call, not a value the
        // call follows, so reading it spends no depth.
        TypeRefNode? element = null;
        if (operators[0].Name != "Select")
        {
            if (TypesOf(start, before, depth) is not { Known: true, Types: [var source] } || Sequences.ElementOf(source) is not { } first)
            {
                return null;
            }

            element = first;
        }

        TypeRefNode? result = null;
        foreach (var (name, call) in operators)
        {
            if (name == "GroupBy")
            {
                // Its groups' type isn't read, so only a Select after it can say what the chain gives.
                (element, result) = (null, null);
                continue;
            }

            if (name == "Select")
            {
                element = Projection(call, depth);
            }
            else if (result is not null)
            {
                element = Sequences.ElementOf(result);
            }

            if (element is null || Sequences.Given(name, element) is not { } given)
            {
                return null;
            }

            result = given;
        }

        return result;
    }

    /// <summary>What a <c>Select</c>'s lambda returns, when its expression body's type is known: <c>x =&gt; new OrderDto { ... }</c>.</summary>
    private TypeRefNode? Projection(InvocationExpressionSyntax select, int depth) =>
        select.ArgumentList.Arguments is [{ Expression: LambdaExpressionSyntax { ExpressionBody: { } body } }]
        && TypesOf(body, body.SpanStart, depth + 1) is { Known: true, Types: [var projected] }
            ? projected
            : null;

    /// <summary>
    /// An anonymous type, <c>new { Id = id, x.Key.Silo }</c>: each member by the name it is given, or the name it is read by,
    /// with its type where the code says it.
    /// </summary>
    private TypeRefNode Anonymous(AnonymousObjectCreationExpressionSyntax anonymous, int before, int depth)
    {
        var members = anonymous.Initializers.Select(x => new TypeMemberNode(
            x.NameEquals?.Name.Identifier.Text ?? x.Expression switch
            {
                MemberAccessExpressionSyntax access => access.Name.Identifier.Text,
                IdentifierNameSyntax identifier => identifier.Identifier.Text,
                _ => Normalise(x.Expression)
            },
            depth < MaxDepth && TypesOf(x.Expression, before, depth + 1) is { Known: true, Types: [var type] } ? type : null)).ToList();
        var text = $"new {{ {string.Join(", ", members.Select(x => x.Name))} }}";
        return new TypeRefNode { Text = text, Name = text, QualifiedName = text, IsAnonymous = true, Members = members, Language = CSharpLanguage.LanguageName };
    }

    /// <summary>A literal's type, as the compiler gives it: <c>"x"</c> a string, <c>18.4m</c> a decimal; null for <c>null</c> and <c>default</c>.</summary>
    private static TypeRefNode? LiteralType(LiteralExpressionSyntax literal) =>
        literal.Token.Value switch
        {
            string => Predefined("string"),
            char => Predefined("char"),
            bool => Predefined("bool"),
            int => Predefined("int"),
            uint => Predefined("uint"),
            long => Predefined("long"),
            ulong => Predefined("ulong"),
            float => Predefined("float"),
            double => Predefined("double"),
            decimal => Predefined("decimal"),
            _ => null
        };

    private static TypeRefNode Predefined(string keyword) =>
        new() { Text = keyword, Name = keyword, QualifiedName = keyword, IsPredefinedValueType = keyword != "string", Language = CSharpLanguage.LanguageName };

    /// <summary>What a typed local is given says more than its declared type, which is what it is when that isn't known.</summary>
    private static (List<TypeRefNode> Types, bool Known) OrDeclared((List<TypeRefNode> Types, bool Known) value, TypeSyntax declared) =>
        value.Known && value.Types.Count > 0 ? value : ([CSharpReader.TypeRef(declared)], true);

    /// <summary>
    /// A cast or <c>as</c> is the type it names: <c>(AppDataEntities)_context</c> is an <c>AppDataEntities</c>, so its calls reach
    /// that class's methods. Not when it names <c>object</c>, or a type what it casts is or derives from: an upcast keeps what the
    /// value is, so <c>(IEvent)new OrderPlaced()</c> is still that creation.
    /// </summary>
    private (List<TypeRefNode> Types, bool Known) Cast((List<TypeRefNode> Types, bool Known) value, TypeSyntax target)
    {
        var type = CSharpReader.TypeRef(target);
        return value.Known && value.Types.Count > 0 && (type.Name is "object" or "Object" || value.Types.All(x => IsA(x, type))) ? value : ([type], true);
    }

    /// <summary>A type is another, or derives from it or implements it: an in-scope one by its qualified name, a library's by its name.</summary>
    private bool IsA(TypeRefNode type, TypeRefNode other)
    {
        if (type.Name == other.Name && type.IsArray == other.IsArray)
        {
            return true;
        }

        if (type.IsArray || graph.TypeFor(type, owner) is not { } declared)
        {
            return false;
        }

        var named = graph.TypeFor(other, owner);
        return graph.Supertypes(declared).Contains(named is null ? other.Name : named.Namespace.Length > 0 ? $"{named.Namespace}.{named.Name}" : named.Name);
    }

    /// <summary>
    /// What <c>Task.FromResult(x)</c> and <c>ValueTask.FromResult(x)</c> give, a task of <c>x</c>'s type, and <c>Task.Run(() =&gt; e)</c>,
    /// a task of what its lambda gives (a task it gives is the one it runs, unwrapped, as <c>Task.Run</c>'s overloads do); a type
    /// argument they're given says it outright. Null for any other call.
    /// </summary>
    private (List<TypeRefNode> Types, bool Known)? Tasks(string name, string? receiver, InvocationExpressionSyntax invocation, IReadOnlyList<TypeRefNode> typeArguments, int before, int depth)
    {
        var task = receiver switch
        {
            "Task" or "System.Threading.Tasks.Task" => "Task",
            "ValueTask" or "System.Threading.Tasks.ValueTask" => "ValueTask",
            _ => null
        };
        if (task is null || name is not ("FromResult" or "Run") || invocation.ArgumentList.Arguments is not [var argument] || name == "Run" && task != "Task")
        {
            return null;
        }

        if (typeArguments is [var stated])
        {
            return ([TaskOf(task, stated)], true);
        }

        if (name == "FromResult")
        {
            var (types, known) = TypesOf(argument.Expression, before, depth);
            return known && types.Count > 0 ? (types.Select(x => TaskOf(task, x)).ToList(), true) : Unknown;
        }

        if (argument.Expression is not LambdaExpressionSyntax { ExpressionBody: { } body })
        {
            return Unknown;
        }

        var (given, all) = TypesOf(body, body.SpanStart, depth);
        return all && given.Count > 0 ? (given.Select(x => x.Name == "Task" && x.Arguments.Count <= 1 ? x : TaskOf(task, x)).ToList(), true) : Unknown;
    }

    private static TypeRefNode TaskOf(string task, TypeRefNode result) =>
        new() { Text = $"{task}<{result.Text}>", Name = task, QualifiedName = $"System.Threading.Tasks.{task}", Arguments = [result], Language = CSharpLanguage.LanguageName };

    /// <summary>
    /// A name in the body: a local declared before the use, then a parameter (the type's primary constructor's included), then
    /// a field or property of the type.
    /// </summary>
    private (List<TypeRefNode> Types, bool Known) Named(IdentifierNameSyntax identifier, int before, int depth)
    {
        var name = identifier.Identifier.Text;
        if (Local(identifier, before) is { } local)
        {
            // Only following a local's values recurses, so only that stops at the depth; a parameter or field is its declared type.
            if (depth >= MaxDepth)
            {
                return Unknown;
            }

            var given = LocalValues(local, name, before).Select(x => TypesOf(x, x.SpanStart, depth + 1)).ToList();
            // The same type given more than once is one type it can be: AcpSession session; assigned from four calls each
            // giving an AcpSession is an AcpSession.
            (List<TypeRefNode> Types, bool Known) value = (given.SelectMany(x => x.Types).DistinctBy(x => x.Text).ToList(), given.Count > 0 && given.All(x => x.Known));
            if (OutDeclared(local) is { } argument)
            {
                // What the call gives it through the out argument is one way it is given, as its later assignments are.
                var declared = OutType(argument, depth + 1);
                return ([..declared.Types, ..value.Types], declared.Known && given.All(x => x.Known));
            }

            if (local.Parent is VariableDeclarationSyntax { Type.IsVar: false } declaration)
            {
                return OrDeclared(value, declaration.Type);
            }

            // A var local whose values disagree, or aren't all known, is its initializer's type, which is C#'s own static type
            // for it: var model = new object(); model = "..."; is an object.
            return local is VariableDeclaratorSyntax { Initializer: not null } && given is [{ Known: true, Types: [var initial] }, _, ..] && !(value.Known && value.Types.All(x => x.Text == initial.Text))
                ? ([initial], true)
                : value;
        }

        // A loop's variable is an item of what it loops over: its declared type, else the item of the collection's type, as C#
        // types it (foreach (var progress in ParseProgress(...)) over IReadOnlyList<GitCloneProgressEvent>).
        if (identifier.Ancestors().OfType<ForEachStatementSyntax>().FirstOrDefault(x => x.Identifier.Text == name) is { } loop)
        {
            if (!loop.Type.IsVar)
            {
                return ([CSharpReader.TypeRef(loop.Type)], true);
            }

            return depth < MaxDepth && TypesOf(loop.Expression, loop.Expression.SpanStart, depth + 1) is { Known: true, Types: [var collection] }
                   && (collection.IsArray || collection.Arguments.Count == 1)
                ? ([collection.Arguments[0]], true)
                : Unknown;
        }

        var parameter = identifier.Ancestors().SelectMany(Parameters).FirstOrDefault(x => x.Identifier.Text == name);
        if (parameter is not null)
        {
            return parameter.Type is null ? Unknown : ([CSharpReader.TypeRef(parameter.Type)], true);
        }

        return FieldOf(owner, name);
    }

    /// <summary>
    /// The local a name is: the last one of the name declared before the use, by a declaration statement
    /// (<see cref="VariableDeclaratorSyntax"/>) or an <c>out</c> argument (<see cref="SingleVariableDesignationSyntax"/>).
    /// </summary>
    private SyntaxNode? Local(IdentifierNameSyntax identifier, int before) =>
        (_locals ??= Nodes
            .Select(x => (Name: x switch
            {
                VariableDeclaratorSyntax declarator => declarator.Identifier.Text,
                SingleVariableDesignationSyntax designation when OutDeclared(designation) is not null => designation.Identifier.Text,
                _ => null
            }, Node: x))
            .Where(x => x.Name is not null)
            .ToLookup(x => x.Name!, x => x.Node, StringComparer.Ordinal))[identifier.Identifier.Text]
        .LastOrDefault(x => x.SpanStart < before);

    /// <summary>The <c>out</c> argument that declares a local, <c>out var order</c> or <c>out Order order</c>; null for any other local.</summary>
    private static ArgumentSyntax? OutDeclared(SyntaxNode local) =>
        local is SingleVariableDesignationSyntax { Parent: DeclarationExpressionSyntax { Parent: ArgumentSyntax argument } } && argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)
            ? argument
            : null;

    /// <summary>What an <c>out</c> argument gives the local it declares, as a value of the type it declares it (<see cref="OutType"/>).</summary>
    private ValueNode OutValue(ArgumentSyntax argument)
    {
        var (types, known) = OutType(argument, 0);
        return new ValueNode { Text = Normalise(argument), Types = types, IsKnown = known && types.Count > 0, At = CSharpReader.SpanOf(argument, file) };
    }

    /// <summary>
    /// The type an <c>out</c> argument declares its local as: the one it names, or for <c>out var</c> the type of the parameter it
    /// binds to, of the code's own method the call reaches, when every overload its arguments fit agrees. A library's method's
    /// isn't known, nor a type parameter's, which the call decides.
    /// </summary>
    private (List<TypeRefNode> Types, bool Known) OutType(ArgumentSyntax argument, int depth)
    {
        if (argument.Expression is DeclarationExpressionSyntax { Type.IsVar: false } declaration)
        {
            return ([CSharpReader.TypeRef(declaration.Type)], true);
        }

        if (depth >= MaxDepth || argument.Parent is not ArgumentListSyntax { Parent: InvocationExpressionSyntax invocation } list
            || Resolve(invocation.Expression, list.Arguments.Count, invocation.SpanStart, depth) is not { Targets.Count: > 0 } call)
        {
            return Unknown;
        }

        var index = list.Arguments.IndexOf(argument);
        var types = Fitting(call.Targets, invocation, depth)
            .Select(target => (Target: target, Parameter: argument.NameColon is { } named
                ? target.Member.Parameters.FirstOrDefault(x => x.Name == named.Name.Identifier.Text)
                : index < target.Member.Parameters.Count ? target.Member.Parameters[index] : null))
            .Select(x => x.Parameter?.Type is { } type && !x.Target.Member.TypeParameters.Contains(type.Name) && !x.Target.Type.TypeParameters.Contains(type.Name) ? type : null)
            .ToList();
        return types is [{ } first, ..] && types.All(x => x?.Text == first.Text) ? ([first], true) : Unknown;
    }

    private IReadOnlyList<SyntaxNode> Nodes => _nodes ??= roots.SelectMany(x => x.DescendantNodes()).ToList();

    /// <summary>
    /// What a local is given before the use: its initializer and every plain assignment to it (one in each branch of an if is
    /// both). What an <c>out</c> argument that declares it gives it is <see cref="OutValue"/>.
    /// </summary>
    private List<ExpressionSyntax> LocalValues(SyntaxNode local, string name, int before)
    {
        var values = new List<ExpressionSyntax>();
        if (local is VariableDeclaratorSyntax { Initializer.Value: { } initializer })
        {
            values.Add(initializer);
        }

        _assignments ??= Nodes.OfType<AssignmentExpressionSyntax>()
            .Where(x => x.IsKind(SyntaxKind.SimpleAssignmentExpression) && x.Left is IdentifierNameSyntax)
            .ToLookup(x => ((IdentifierNameSyntax)x.Left).Identifier.Text, StringComparer.Ordinal);
        values.AddRange(_assignments[name].Where(x => x.SpanStart > local.SpanStart && x.SpanStart < before).Select(x => x.Right));
        return values;
    }

    private static IEnumerable<ParameterSyntax> Parameters(SyntaxNode node) => node switch
    {
        BaseMethodDeclarationSyntax method => method.ParameterList.Parameters,
        LocalFunctionStatementSyntax function => function.ParameterList.Parameters,
        ParenthesizedLambdaExpressionSyntax lambda => lambda.ParameterList.Parameters,
        SimpleLambdaExpressionSyntax lambda => [lambda.Parameter],
        AnonymousMethodExpressionSyntax { ParameterList: { } list } => list.Parameters,
        TypeDeclarationSyntax { ParameterList: { } list } => list.Parameters,
        _ => []
    };

    /// <summary>A field or property of a type, or one it inherits (a positional record's parameters are its properties).</summary>
    /// <summary>
    /// A field's or property's type, qualified as the type declaring it names it when that is another type's: in
    /// <c>_appEnvironment.OrderService</c>, <c>IOrderService</c> is the type <c>IAppEnvironmentService</c>'s file can name,
    /// which the caller's file may not import.
    /// </summary>
    private (List<TypeRefNode> Types, bool Known) FieldOf(TypeNode type, string name) =>
        graph.MembersOf(type).FirstOrDefault(x => x.Name == name && x.Kind is "field" or "property") is { Type: { } declared }
            ? ([type == owner ? declared : QualifiedFrom(declared, type)], true)
            : Unknown;

    /// <summary>
    /// A type as <paramref name="scope"/> names it, with its type arguments and an array's element qualified the same way:
    /// <c>OutputConfig</c>'s <c>FileItem[] Files</c> holds <c>OutputConfig.FileItem</c>s, which a caller's file can't name
    /// unqualified, so an item taken from it (<c>config.Files.ToList().FirstOrDefault(...)</c>) is still that type.
    /// </summary>
    private TypeRefNode QualifiedFrom(TypeRefNode reference, TypeNode scope)
    {
        var arguments = reference.Arguments.Select(x => QualifiedFrom(x, scope)).ToList();
        var resolved = reference.QualifiedName.Contains('.') ? null : graph.TypeFor(reference, scope);
        if (resolved is null && arguments.SequenceEqual(reference.Arguments))
        {
            return reference;
        }

        var qualified = Qualified(reference, resolved);
        return new TypeRefNode
        {
            Text = qualified.Text, Name = qualified.Name, QualifiedName = qualified.QualifiedName, Arguments = arguments, IsArray = qualified.IsArray,
            NullableMarked = qualified.NullableMarked, Nullable = qualified.Nullable, IsPredefinedValueType = qualified.IsPredefinedValueType,
            Union = qualified.Union, Literal = qualified.Literal, IsAnonymous = qualified.IsAnonymous, Members = qualified.Members,
            Parameters = qualified.Parameters, IsFunction = qualified.IsFunction, Language = qualified.Language
        };
    }

    private static TypeRefNode Qualified(TypeRefNode reference, TypeNode? type) => new()
    {
        Text = reference.Text,
        Name = reference.Name,
        QualifiedName = type is null ? reference.QualifiedName : type.Namespace.Length == 0 ? type.Name : $"{type.Namespace}.{type.Name}",
        Arguments = reference.Arguments,
        IsArray = reference.IsArray,
        NullableMarked = reference.NullableMarked,
        Nullable = reference.Nullable,
        IsPredefinedValueType = reference.IsPredefinedValueType,
        Union = reference.Union,
        Literal = reference.Literal,
        IsAnonymous = reference.IsAnonymous,
        Members = reference.Members,
        Parameters = reference.Parameters,
        IsFunction = reference.IsFunction,
        Language = reference.Language
    };

    private TypeRefNode OwnerRef() => new() { Text = owner.Name, Name = owner.Name, QualifiedName = owner.Namespace.Length == 0 ? owner.Name : $"{owner.Namespace}.{owner.Name}" };

    private static string Normalise(SyntaxNode node) => Whitespace.Replace(node.ToString(), " ").Trim();

    /// <summary>
    /// An expression without its <c>!</c>s, which only quiet the compiler's nullable warnings: what a call is made on is the
    /// same member whether the code writes <c>customer.Addresses!</c> or <c>customer.Addresses</c>.
    /// </summary>
    private static ExpressionSyntax Unsuppressed(ExpressionSyntax expression)
    {
        var suppressed = expression.DescendantNodesAndSelf().OfType<PostfixUnaryExpressionSyntax>().Where(x => x.IsKind(SyntaxKind.SuppressNullableWarningExpression)).ToList();
        return suppressed.Count == 0 ? expression : expression.ReplaceNodes(suppressed, (_, rewritten) => ((PostfixUnaryExpressionSyntax)rewritten).Operand);
    }

    /// <summary>
    /// The <c>?.</c> a member binding comes after: the one whose part after it holds the binding. In <c>a?.b?.c</c> that is
    /// <c>a?.</c> for <c>.b</c>, which the nearer <c>?.</c> is applied to, and <c>.b?.</c> for <c>.c</c>.
    /// </summary>
    private static ConditionalAccessExpressionSyntax? ConditionalOf(MemberBindingExpressionSyntax binding) =>
        binding.Ancestors().OfType<ConditionalAccessExpressionSyntax>().FirstOrDefault(x => x.WhenNotNull.Span.Contains(binding.Span));

    /// <summary>
    /// Whether a call or member is reached through names alone (<c>Load</c>, <c>config.Files</c>, <c>this.items.Count</c>), past
    /// <c>!</c>s and parentheses: typing what it is made on spends no depth, as it is written out in full. Through another
    /// call's result, a <c>?.</c> or an <c>await</c>, it does, so a fluent chain however long is read only so far.
    /// </summary>
    private static bool OnAName(ExpressionSyntax expression)
    {
        if (expression is SimpleNameSyntax)
        {
            return true;
        }

        if (expression is not MemberAccessExpressionSyntax access)
        {
            return false;
        }

        var on = access.Expression;
        while (on is ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression })
        {
            on = on is ParenthesizedExpressionSyntax parenthesized ? parenthesized.Expression : ((PostfixUnaryExpressionSyntax)on).Operand;
        }

        return on is SimpleNameSyntax or MemberAccessExpressionSyntax or ThisExpressionSyntax or BaseExpressionSyntax or PredefinedTypeSyntax or QualifiedNameSyntax;
    }
}
