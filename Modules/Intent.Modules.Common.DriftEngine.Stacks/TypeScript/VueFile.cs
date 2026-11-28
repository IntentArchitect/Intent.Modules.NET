using System.Text;
using System.Text.RegularExpressions;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// A Vue single-file component's scripts: its <c>&lt;script&gt;</c> and <c>&lt;script setup&gt;</c> blocks, as one script
/// whose positions are the file's, with everything else blanked (line breaks kept). Its <c>&lt;template&gt;</c> is markup
/// (<see cref="VueTemplate"/>).
/// </summary>
internal static class VueFile
{
    private static readonly Regex Comment = new(@"<!--.*?-->", RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex Script = new(@"<script\b(?<attributes>[^>]*)>(?<code>.*?)</script\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex Lang = new(@"\blang\s*=\s*[""']?(?<lang>\w+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex Setup = new(@"(?:^|\s)setup(?:\s|=|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <returns>The script, how to parse it (<c>ts</c>, <c>tsx</c>, <c>js</c> or <c>jsx</c>), and where <c>&lt;script setup&gt;</c>'s code is, if it has one.</returns>
    public static (string Text, string Kind, (int Start, int End)? Setup) Scripts(string file)
    {
        // A block inside a comment isn't one: blank the comments, keeping positions, before looking.
        var visible = Comment.Replace(file, x => new string(' ', x.Length));
        var text = new StringBuilder(Blank(file));
        string? lang = null;
        (int, int)? setup = null;
        foreach (Match block in Script.Matches(visible))
        {
            var code = block.Groups["code"];
            text.Remove(code.Index, code.Length).Insert(code.Index, file.Substring(code.Index, code.Length));
            lang ??= Lang.Match(block.Groups["attributes"].Value) is { Success: true } x ? x.Groups["lang"].Value.ToLowerInvariant() : null;
            if (Setup.IsMatch(block.Groups["attributes"].Value))
            {
                setup = (code.Index, code.Index + code.Length);
            }
        }

        return (text.ToString(), lang is "ts" or "tsx" or "jsx" ? lang : "js", setup);
    }

    private static string Blank(string text) => new(text.Select(x => x is '\n' or '\r' ? x : ' ').ToArray());

    private static readonly Regex Custom = new(@"<(?<tag>route)\b(?<attributes>[^>]*)>(?<content>.*?)</\k<tag>\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// A single-file component's custom block that says something about it: vue-router's <c>&lt;route&gt;</c>, with the
    /// language its content is written in (<c>lang</c>, JSON5 when none) and the line its content starts on.
    /// </summary>
    public sealed record Block(string Tag, string? Lang, string Content, int Line);

    /// <summary>The file's custom blocks vue-router reads (<c>&lt;route&gt;</c>), outside comments.</summary>
    public static IReadOnlyList<Block> CustomBlocks(string file)
    {
        var visible = Comment.Replace(file, x => new string(' ', x.Length));
        return Custom.Matches(visible)
            .Select(x => new Block(
                x.Groups["tag"].Value.ToLowerInvariant(),
                Lang.Match(x.Groups["attributes"].Value) is { Success: true } lang ? lang.Groups["lang"].Value.ToLowerInvariant() : null,
                file.Substring(x.Groups["content"].Index, x.Groups["content"].Length),
                file.AsSpan(0, x.Groups["content"].Index).Count('\n') + 1))
            .ToList();
    }
}
