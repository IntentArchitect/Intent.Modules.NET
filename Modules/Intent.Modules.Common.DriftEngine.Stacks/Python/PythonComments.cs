using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.Python.Syntax;

namespace Intent.Modules.Common.DriftEngine.Stacks.Python;

/// <summary>
/// A Python file's comments, <c>except</c> clauses and suppressions (<see cref="FileNode.Comments"/>,
/// <see cref="FileNode.Catches"/>, <see cref="FileNode.Suppressions"/>). Every string is a token, so a <c>#</c> between the
/// written tokens starts a comment, which runs to the end of its line.
/// </summary>
internal static class PythonComments
{
    public static IReadOnlyList<CommentNode> Of(PythonFile file)
    {
        var lines = new PythonLines(file.Source);
        var text = file.Source;
        var comments = new List<CommentNode>();
        var from = 0;
        foreach (var (start, end) in file.Tokens.Where(x => x.IsWritten).Select(x => (x.Start, x.End)).Append((text.Length, text.Length)))
        {
            for (var i = from; i < start; i++)
            {
                if (text[i] != '#')
                {
                    continue;
                }

                var stop = i;
                while (stop < text.Length && text[stop] is not ('\r' or '\n'))
                {
                    stop++;
                }

                var (line, column) = lines.At(i);
                var (endLine, endColumn) = lines.At(stop);
                comments.Add(new CommentNode(CodeComments.TextOf(text[i..stop]), new Span(file.Path, line, column, endLine, endColumn)));
                i = stop;
            }

            from = Math.Max(from, end);
        }

        return comments;
    }

    /// <summary>Its <c>except</c> clauses: empty when its body is only <c>pass</c> or <c>...</c> and no comment is in it.</summary>
    public static IReadOnlyList<CatchNode> Catches(PythonFile file)
    {
        var comments = Of(file);
        return file.Tree.Descendants().OfType<PythonExceptHandler>()
            .Select(x =>
            {
                var at = PythonReader.SpanOf(x, file.Path);
                var nothing = x.Body.All(s => s is PythonKeywordStatement { Keyword: "pass" } or PythonExpressionStatement { Value: PythonConstant { Value: "..." } });
                // A comment after its last statement on that line (pass  # expected) says why too.
                var commented = comments.Any(c => (c.At.Line, c.At.Column ?? 0).CompareTo((at.Line, at.Column ?? 0)) > 0 && c.At.Line <= (at.EndLine ?? at.Line));
                return new CatchNode(at, x.Type is null ? null : PythonReader.TextOf(file.Source, x.Type), nothing && !commented);
            })
            .ToList();
    }

    /// <summary>The comments a tool reads as turning a check off: <c>noqa</c>, <c>type: ignore</c>, <c>pylint: disable</c>, <c>pyright: ignore</c>.</summary>
    public static IReadOnlyList<SuppressionNode> Suppressions(PythonFile file) => CodeComments.Suppressions(Of(file), []);
}
