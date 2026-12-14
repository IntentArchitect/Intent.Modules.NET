using System.Text;
using System.Text.RegularExpressions;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// A Markdown file <c>unplugin-vue-markdown</c> compiles into a Vue component, split as it splits one: its frontmatter is
/// data, its top-level <c>&lt;script&gt;</c> and <c>&lt;style&gt;</c> blocks are the component's, and the rest, Markdown
/// with the HTML and components written in it, is its template. Code (fenced blocks and inline code spans) is text the
/// template shows, not markup or script, so a <c>&lt;script setup&gt;</c> shown in a code block isn't one. Every part keeps
/// the file's positions: what isn't the part is blanked, line breaks kept.
/// </summary>
internal static class MarkdownFile
{
    private static readonly Regex Fence = new(@"^ {0,3}(?<fence>`{3,}|~{3,})", RegexOptions.CultureInvariant);

    private static readonly Regex Block = new(@"<(?<tag>script|style)\b[^>]*>.*?</\k<tag>\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <returns>The file with only its code left for its scripts to be found in, and its template.</returns>
    public static (string Code, string Template) Parts(string text)
    {
        var code = new StringBuilder(text);
        BlankFrontmatter(code);
        BlankFences(code);

        // The template is what is left once the component's own blocks and the inline code its prose shows are blanked.
        var template = new StringBuilder(code.ToString());
        var blocks = Block.Matches(template.ToString()).Select(x => (x.Index, x.Length)).ToList();
        foreach (var (index, length) in blocks)
        {
            Blank(template, index, index + length);
        }

        BlankInlineCode(template, blocks);
        return (code.ToString(), template.ToString());
    }

    /// <summary>A <c>---</c> fenced YAML block at the file's start.</summary>
    private static void BlankFrontmatter(StringBuilder text)
    {
        var value = text.ToString();
        if (!value.StartsWith("---", StringComparison.Ordinal) || value.Length > 3 && value[3] is not ('\n' or '\r'))
        {
            return;
        }

        var close = Regex.Match(value[3..], @"\r?\n---[ \t]*(\r?\n|$)");
        if (close.Success)
        {
            Blank(text, 0, 3 + close.Index + close.Length);
        }
    }

    /// <summary>Fenced code blocks: from a line opening with three or more backticks or tildes to the line closing it, or the end.</summary>
    private static void BlankFences(StringBuilder text)
    {
        var value = text.ToString();
        var position = 0;
        (int Start, string Fence)? open = null;
        foreach (var line in value.Split('\n'))
        {
            var match = Fence.Match(line);
            if (open is null && match.Success)
            {
                open = (position, match.Groups["fence"].Value);
            }
            else if (open is { } start && match.Success && match.Groups["fence"].Value[0] == start.Fence[0]
                     && match.Groups["fence"].Value.Length >= start.Fence.Length && line.Trim().Trim(start.Fence[0]).Length == 0)
            {
                Blank(text, start.Start, position + line.Length);
                open = null;
            }

            position += line.Length + 1;
        }

        if (open is { } unclosed)
        {
            Blank(text, unclosed.Start, value.Length);
        }
    }

    /// <summary>Inline code spans: a run of backticks to the next run of as many, outside the component's blocks.</summary>
    private static void BlankInlineCode(StringBuilder text, IReadOnlyList<(int Index, int Length)> blocks)
    {
        var value = text.ToString();
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] != '`' || blocks.Any(x => i >= x.Index && i < x.Index + x.Length))
            {
                continue;
            }

            var run = 0;
            while (i + run < value.Length && value[i + run] == '`')
            {
                run++;
            }

            var ticks = new string('`', run);
            var close = value.IndexOf(ticks, i + run, StringComparison.Ordinal);
            while (close >= 0 && close + run < value.Length && value[close + run] == '`')
            {
                close = value.IndexOf(ticks, close + run + 1, StringComparison.Ordinal);
            }

            if (close < 0)
            {
                i += run - 1;
                continue;
            }

            Blank(text, i, close + run);
            i = close + run - 1;
        }
    }

    private static void Blank(StringBuilder text, int start, int end)
    {
        for (var i = start; i < end && i < text.Length; i++)
        {
            if (text[i] is not ('\n' or '\r'))
            {
                text[i] = ' ';
            }
        }
    }
}
