using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Stacks;

/// <summary>
/// Comments and suppressions as every language reader records them (<see cref="FileNode.Comments"/>,
/// <see cref="FileNode.Suppressions"/>): a comment's text without its delimiters, the comments between a file's tokens, and
/// the comments a tool reads as turning a check off, with the reason each gives.
/// </summary>
internal static class CodeComments
{
    private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

    /// <summary>
    /// The comments a tool reads as turning a check off, each matching from the comment's start: what it is (<c>text</c>) and
    /// the reason it gives itself (<c>reason</c>), such as eslint's <c>-- ...</c> or the words after a <c>noqa</c>'s codes.
    /// </summary>
    private static readonly Regex[] Markers =
    [
        new(@"^(?<text>eslint-disable(?:-next-line|-line)?\b.*?)(?:\s--\s*(?<reason>.*))?$", Options),
        new(@"^(?<text>@ts-(?:ignore|expect-error|nocheck))\b(?<reason>.*)$", Options),
        new(@"^(?<text>noqa\b(?::\s*[A-Za-z]+\d+(?:\s*,\s*[A-Za-z]+\d+)*)?)(?<reason>.*)$", Options),
        new(@"^(?<text>type:\s*ignore(?:\[[^\]]*\])?)(?<reason>.*)$", Options),
        new(@"^(?<text>(?:pylint|pyright):\s*(?:disable|ignore)(?:=[\w,-]+|\[[^\]]*\])?)(?<reason>.*)$", Options),
        new(@"^(?<text>NOSONAR\b(?:\([^)]*\))?)(?<reason>.*)$", Options),
        new(@"^(?<text>NOPMD\b)(?<reason>.*)$", Options),
        new(@"^(?<text>CHECKSTYLE:OFF\b[\w:,]*)(?<reason>.*)$", Options),
        new(@"^(?<text>ReSharper\s+disable(?:\s+once|\s+all)?\s+[\w.,]+)(?<reason>.*)$", Options)
    ];

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    /// <summary>
    /// A comment's text as <see cref="CommentNode.Text"/> gives it: without its delimiters, each line trimmed and, in a block
    /// comment, without a leading <c>*</c>.
    /// </summary>
    /// <param name="raw">The comment as written, delimiters included.</param>
    public static string TextOf(string raw)
    {
        var text = raw.Trim();
        var block = false;
        if (text.StartsWith("/*", StringComparison.Ordinal))
        {
            block = true;
            text = text[(text.StartsWith("/**", StringComparison.Ordinal) && !text.StartsWith("/**/", StringComparison.Ordinal) ? 3 : 2)..];
            text = text.EndsWith("*/", StringComparison.Ordinal) ? text[..^2] : text;
        }

        var lines = text.Split('\n').Select(line =>
        {
            var trimmed = line.Trim();
            trimmed = trimmed.StartsWith("///", StringComparison.Ordinal) ? trimmed[3..]
                : trimmed.StartsWith("//", StringComparison.Ordinal) ? trimmed[2..]
                : trimmed.StartsWith('#') ? trimmed[1..]
                : block && trimmed.StartsWith('*') ? trimmed[1..]
                : trimmed;
            return trimmed.Trim();
        });
        return string.Join('\n', lines).Trim();
    }

    /// <summary>
    /// The comments of a language written with <c>//</c> and <c>/* */</c>, from what lies between its tokens: whitespace and
    /// comments only, since every token, a string or template included, is one of <paramref name="tokens"/>.
    /// </summary>
    /// <param name="tokens">The file's tokens, in order, as offsets into <paramref name="text"/>.</param>
    /// <param name="spanOf">Where an offset range is, as findings give it.</param>
    public static IReadOnlyList<CommentNode> Between(string text, IReadOnlyList<(int Start, int End)> tokens, Func<int, int, Span> spanOf)
    {
        var comments = new List<CommentNode>();
        var from = 0;
        foreach (var (start, end) in tokens.Append((text.Length, text.Length)))
        {
            for (var i = from; i < start - 1; i++)
            {
                if (text[i] == '/' && text[i + 1] == '/')
                {
                    var stop = i;
                    while (stop < start && text[stop] is not ('\r' or '\n'))
                    {
                        stop++;
                    }

                    comments.Add(new CommentNode(TextOf(text[i..stop]), spanOf(i, stop)));
                    i = stop;
                }
                else if (text[i] == '/' && text[i + 1] == '*')
                {
                    var close = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    var stop = close < 0 || close + 2 > start ? start : close + 2;
                    comments.Add(new CommentNode(TextOf(text[i..stop]), spanOf(i, stop)));
                    i = stop - 1;
                }
            }

            from = Math.Max(from, end);
        }

        return comments;
    }

    /// <summary>
    /// A file's suppressions: its language's own (<paramref name="own"/>: a pragma, an attribute), and the comments a tool reads
    /// as one. One that gives no reason itself takes a comment after it on its line, else a comment on the line above that
    /// turns nothing off.
    /// </summary>
    public static IReadOnlyList<SuppressionNode> Suppressions(IReadOnlyList<CommentNode> comments, IEnumerable<SuppressionNode> own)
    {
        var found = own.Select(x => (Node: x, Comment: (CommentNode?)null)).ToList();
        foreach (var comment in comments)
        {
            var first = comment.Text.Split('\n')[0];
            if (Markers.Select(x => x.Match(first)).FirstOrDefault(x => x.Success) is { } match)
            {
                found.Add((new SuppressionNode(comment.At, Whitespace.Replace(match.Groups["text"].Value.Trim(), " "), Reason(match.Groups["reason"].Value)), comment));
            }
        }

        var suppressing = found.Select(x => x.Comment).OfType<CommentNode>().ToHashSet();
        return found
            .Select(x => x.Node.Reason is not null ? x.Node : x.Node with { Reason = Around(x.Node, x.Comment, comments, suppressing) })
            .OrderBy(x => x.At.Line).ThenBy(x => x.At.Column ?? 0)
            .ToList();
    }

    /// <summary>A comment after the suppression on its last line, else one on the line above it, neither turning anything off.</summary>
    private static string? Around(SuppressionNode node, CommentNode? own, IReadOnlyList<CommentNode> comments, IReadOnlySet<CommentNode> suppressing)
    {
        var line = node.At.EndLine ?? node.At.Line;
        var after = comments.FirstOrDefault(x => x != own && !suppressing.Contains(x) && x.At.Line == line && (x.At.Column ?? 0) > (node.At.Column ?? 0));
        var above = comments.LastOrDefault(x => !suppressing.Contains(x) && (x.At.EndLine ?? x.At.Line) == node.At.Line - 1);
        return Reason((after ?? above)?.Text);
    }

    /// <summary>A reason as written, without the separators before it (<c>#</c>, <c>-</c>, <c>:</c>, <c>//</c>); null when it is blank.</summary>
    internal static string? Reason(string? text)
    {
        var trimmed = (text ?? "").Trim().TrimStart('#', '-', '—', ':', '/', ' ', '\t').Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
