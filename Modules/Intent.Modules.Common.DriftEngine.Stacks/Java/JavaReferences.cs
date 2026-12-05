using Antlr4.Runtime;
using Antlr4.Runtime.Tree;
using Intent.Modules.Common.DriftEngine.Code;
using static Intent.Modules.Common.DriftEngine.Stacks.Java.Grammar.JavaParser;

namespace Intent.Modules.Common.DriftEngine.Stacks.Java;

/// <summary>
/// The names a Java file's code refers to (<see cref="FileNode.References"/>), as the C# reader records C#'s: each name
/// written where only a type can be (a declared type, a creation's <c>new Date()</c>, a cast, a type argument, an
/// <c>extends</c> or <c>implements</c>, an annotation, a <c>catch</c> or <c>throws</c>), each chain of names a member access
/// writes up to a call or anything that isn't a name (<c>System.out.println</c>), and a method called by its bare name
/// (<c>abs(x)</c>, a static import's). Its imports and package declaration refer to nothing.
/// </summary>
internal static class JavaReferences
{
    public static IReadOnlyList<NameRefNode> Of(CompilationunitContext tree, string file)
    {
        var references = new List<NameRefNode>();
        Visit(tree);
        return references;

        void Visit(IParseTree node)
        {
            if (node is ImportDeclarationContext or PackageDeclarationContext)
            {
                return;
            }

            switch (node)
            {
                case ClassTypeContext type:
                    var parts = (type.packageName()?.identifier() ?? []).Select(x => x.GetText()).Concat(type.typeIdentifier().Select(x => x.GetText()));
                    references.Add(new NameRefNode(string.Join('.', parts), true, JavaReader.SpanOf(type, file)));
                    break;
                case CreatedNameContext created when created.primitiveType() is null:
                    references.Add(new NameRefNode(string.Join('.', created.identifier().Select(x => x.GetText())), true, JavaReader.SpanOf(created, file)));
                    break;
                case AnnotationContext annotation when annotation.qualifiedName() is { } name:
                    references.Add(new NameRefNode(name.GetText(), true, JavaReader.SpanOf(name, file)));
                    break;
                case CatchTypeContext caught:
                    references.AddRange(caught.qualifiedName().Select(x => new NameRefNode(x.GetText(), true, JavaReader.SpanOf(x, file))));
                    break;
                case QualifiedNameListContext thrown:
                    references.AddRange(thrown.qualifiedName().Select(x => new NameRefNode(x.GetText(), true, JavaReader.SpanOf(x, file))));
                    break;
                case MemberReferenceExpressionContext access when Outermost(access) && Chain(access) is { } chain:
                    references.Add(new NameRefNode(chain, false, JavaReader.SpanOf(access, file)));
                    break;
                case MethodCallExpressionContext { Parent: not MemberReferenceExpressionContext } call when call.methodCall()?.identifier() is { } method:
                    references.Add(new NameRefNode(method.GetText(), false, JavaReader.SpanOf(call, file)));
                    break;
            }

            for (var i = 0; i < node.ChildCount; i++)
            {
                Visit(node.GetChild(i));
            }
        }
    }

    /// <summary>A member access ends its chain where nothing goes on from it, or where it calls: a call's result is no name.</summary>
    private static bool Outermost(MemberReferenceExpressionContext access) =>
        access.methodCall() is not null || access.Parent is not MemberReferenceExpressionContext outer || outer.expression() != access;

    /// <summary>A member access's chain of names, the called method's included: <c>System.out.println</c>; null where a part isn't a name.</summary>
    private static string? Chain(ExpressionContext expression) => expression switch
    {
        PrimaryExpressionContext { } primary when primary.primary()?.identifier() is { } name && primary.primary().ChildCount == 1 => name.GetText(),
        MemberReferenceExpressionContext access when access.expression() is { } left && !IsCall(left) && Chain(left) is { } prefix =>
            access.identifier() is { } identifier ? $"{prefix}.{identifier.GetText()}"
            : access.methodCall()?.identifier() is { } method ? $"{prefix}.{method.GetText()}"
            : null,
        _ => null
    };

    private static bool IsCall(ParserRuleContext node) => node is MemberReferenceExpressionContext { } access && access.methodCall() is not null;
}
