using System.Text.RegularExpressions;
using Antlr4.Runtime;
using Antlr4.Runtime.Tree;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.Java.Grammar;
using static Intent.Modules.Common.DriftEngine.Stacks.Java.Grammar.JavaParser;

namespace Intent.Modules.Common.DriftEngine.Stacks.Java;

/// <summary>
/// A Java file's comments, <c>catch</c> clauses and suppressions (<see cref="FileNode.Comments"/>, <see cref="FileNode.Catches"/>,
/// <see cref="FileNode.Suppressions"/>). Comments are the lexer's hidden tokens, so a comment-like run in a string isn't one.
/// </summary>
internal static class JavaComments
{
    private static readonly Regex Justification = new("""\bjustification\s*=\s*"(?<reason>(?:[^"\\]|\\.)*)" """.TrimEnd(), RegexOptions.CultureInvariant);

    public static IReadOnlyList<CommentNode> Of(CommonTokenStream tokens, string file) =>
        Comments(tokens).Select(x => new CommentNode(CodeComments.TextOf(x.Text), SpanOf(x, file))).ToList();

    /// <summary>Its <c>catch</c> clauses: empty when the block has no statement and no comment between its braces.</summary>
    public static IReadOnlyList<CatchNode> Catches(CompilationunitContext tree, CommonTokenStream tokens, string file)
    {
        // A comment after the closing brace on its line (} // expected) says why too, as C#'s trailing trivia does.
        var comments = Comments(tokens).ToList();
        return Descendants(tree).OfType<CatchClauseContext>()
            .Select(x => new CatchNode(JavaReader.SpanOf(x, file), x.catchType()?.GetText(),
                x.block() is { } block && block.blockStatement().Length == 0
                && !comments.Any(c => c.TokenIndex > block.Start.TokenIndex && (block.Stop is not { } stop || c.TokenIndex < stop.TokenIndex || c.Line == stop.Line))))
            .ToList();
    }

    /// <summary>
    /// What turns a check off: each <c>@SuppressWarnings</c>, and any suppressing annotation with a <c>justification</c>
    /// (<c>@SuppressFBWarnings</c>), its justification being its reason; and the comments a tool reads as one
    /// (<c>NOSONAR</c>, <c>NOPMD</c>, <c>CHECKSTYLE:OFF</c>).
    /// </summary>
    public static IReadOnlyList<SuppressionNode> Suppressions(CompilationunitContext tree, CommonTokenStream tokens, string file)
    {
        var own = new List<SuppressionNode>();
        foreach (var annotation in Descendants(tree).OfType<AnnotationContext>())
        {
            var name = annotation.qualifiedName()?.GetText() ?? "";
            var simple = name[(name.LastIndexOf('.') + 1)..];
            if (simple is not ("SuppressWarnings" or "SuppressFBWarnings"))
            {
                continue;
            }

            var text = JavaReader.Canonical(annotation);
            var reason = Justification.Match(annotation.GetText()) is { Success: true } match ? CodeComments.Reason(Regex.Unescape(match.Groups["reason"].Value)) : null;
            own.Add(new SuppressionNode(JavaReader.SpanOf(annotation, file), Justification.Replace(text, "").Replace(", )", ")").Replace("(, ", "("), reason));
        }

        return CodeComments.Suppressions(Of(tokens, file), own);
    }

    private static IEnumerable<IToken> Comments(CommonTokenStream tokens) =>
        tokens.GetTokens().Where(x => x.Type is JavaLexer.COMMENT or JavaLexer.LINE_COMMENT);

    private static Span SpanOf(IToken token, string file)
    {
        var lines = token.Text.Split('\n');
        var endLine = token.Line + lines.Length - 1;
        var endColumn = lines.Length == 1 ? token.Column + token.Text.Length + 1 : lines[^1].Length + 1;
        return new Span(file, token.Line, token.Column + 1, endLine, endColumn);
    }

    private static IEnumerable<IParseTree> Descendants(IParseTree node)
    {
        for (var i = 0; i < node.ChildCount; i++)
        {
            var child = node.GetChild(i);
            yield return child;
            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }
}
