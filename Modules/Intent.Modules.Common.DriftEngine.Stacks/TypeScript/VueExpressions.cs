namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// The free identifiers of a template expression (a Vue directive's value, <c>@click="toggleDark()"</c>, or an interpolation's,
/// <c>{{ t('intro.hi', { name }) }}</c>), read with ECMAScript's lexical grammar for the tokens that decide it: identifiers,
/// string and template literals (whose <c>${}</c> parts are expressions too), comments, numbers and punctuators. An identifier
/// is free unless it is a property's name: after <c>.</c> or <c>?.</c> (<c>user.isDark</c>), or an object literal's key
/// (<c>{ name: 1 }</c>, but not the shorthand <c>{ name }</c>). A word in a string is no identifier.
/// </summary>
internal static class VueExpressions
{
    /// <summary>The expression's free identifiers, in order.</summary>
    public static IReadOnlyList<string> FreeIdentifiers(string expression)
    {
        var found = new List<string>();
        Scan(expression, 0, found, stopAtBrace: false);
        return found;
    }

    /// <summary>
    /// A <c>v-for</c> value's aliases and source: <c>(item, index) in items</c> declares <c>item</c> and <c>index</c> and reads
    /// <c>items</c>. Without <c>in</c> or <c>of</c> the whole value is the source.
    /// </summary>
    public static (IReadOnlyList<string> Aliases, string Source) SplitFor(string value)
    {
        var depth = 0;
        for (var i = 0; i < value.Length; i++)
        {
            depth += value[i] switch { '(' or '[' or '{' => 1, ')' or ']' or '}' => -1, _ => 0 };
            if (depth == 0 && i > 0 && char.IsWhiteSpace(value[i - 1]) && (Word(value, i, "in") || Word(value, i, "of")))
            {
                return (FreeIdentifiers(value[..i]), value[(i + 2)..]);
            }
        }

        return ([], value);
    }

    private static bool Word(string text, int at, string word) =>
        string.CompareOrdinal(text, at, word, 0, word.Length) == 0
        && (at + word.Length == text.Length || char.IsWhiteSpace(text[at + word.Length]));

    /// <summary>Scans from <paramref name="i"/>; returns where it stopped (the closing <c>}</c> of a template literal's <c>${}</c>).</summary>
    private static int Scan(string text, int i, List<string> found, bool stopAtBrace)
    {
        var brackets = new Stack<char>();
        var previous = '\0'; // the last significant character, which tells a property's name from a free identifier
        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n')
                {
                    i++;
                }

                continue;
            }

            if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
            {
                var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = end < 0 ? text.Length : end + 2;
                continue;
            }

            if (c is '\'' or '"')
            {
                i = SkipString(text, i);
                previous = 'a';
                continue;
            }

            if (c == '`')
            {
                i = ScanTemplate(text, i, found);
                previous = 'a';
                continue;
            }

            if (char.IsDigit(c))
            {
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] is '_' or '.'))
                {
                    i++;
                }

                previous = 'a';
                continue;
            }

            if (IsIdentifierStart(c))
            {
                var start = i;
                while (i < text.Length && IsIdentifierPart(text[i]))
                {
                    i++;
                }

                var isProperty = previous == '.';
                var isKey = brackets.Count > 0 && brackets.Peek() == '{' && previous is '{' or ',' && Next(text, i) == ':';
                if (!isProperty && !isKey)
                {
                    found.Add(text[start..i]);
                }

                previous = 'a';
                continue;
            }

            if (c == '.' && i + 2 < text.Length && text[i + 1] == '.' && text[i + 2] == '.')
            {
                previous = ','; // a spread, ...items: a value follows, not a property
                i += 3;
                continue;
            }

            if (c == '?' && i + 1 < text.Length && text[i + 1] == '.' && !(i + 2 < text.Length && char.IsDigit(text[i + 2])))
            {
                previous = '.'; // optional chaining, user?.isDark: a property follows
                i += 2;
                continue;
            }

            if (c is '(' or '[' or '{')
            {
                brackets.Push(c);
            }
            else if (c is ')' or ']' or '}')
            {
                if (brackets.Count == 0)
                {
                    if (stopAtBrace && c == '}')
                    {
                        return i + 1;
                    }
                }
                else
                {
                    brackets.Pop();
                }
            }

            previous = c;
            i++;
        }

        return i;
    }

    private static int SkipString(string text, int i)
    {
        var quote = text[i++];
        while (i < text.Length && text[i] != quote)
        {
            i += text[i] == '\\' ? 2 : 1;
        }

        return i + 1;
    }

    private static int ScanTemplate(string text, int i, List<string> found)
    {
        i++; // the opening backtick
        while (i < text.Length && text[i] != '`')
        {
            if (text[i] == '\\')
            {
                i += 2;
            }
            else if (text[i] == '$' && i + 1 < text.Length && text[i + 1] == '{')
            {
                i = Scan(text, i + 2, found, stopAtBrace: true);
            }
            else
            {
                i++;
            }
        }

        return i + 1;
    }

    private static char Next(string text, int i)
    {
        while (i < text.Length && char.IsWhiteSpace(text[i]))
        {
            i++;
        }

        return i < text.Length ? text[i] : '\0';
    }

    private static bool IsIdentifierStart(char c) => char.IsLetter(c) || c is '_' or '$';

    private static bool IsIdentifierPart(char c) => char.IsLetterOrDigit(c) || c is '_' or '$';
}
