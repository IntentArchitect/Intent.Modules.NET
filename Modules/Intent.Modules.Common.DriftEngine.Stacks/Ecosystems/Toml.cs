using System.Globalization;
using System.Text;

namespace Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;

/// <summary>
/// A TOML value as the package file readers need it (<c>pyproject.toml</c>, <c>Pipfile</c>, Gradle's
/// <c>libs.versions.toml</c>): a string, an array, a table, or any other value (a number, boolean or date) as written; each
/// with the line it starts on. A table keeps its keys in the order written.
/// </summary>
internal sealed class TomlValue
{
    public int Line { get; init; }

    public string? String { get; init; }

    /// <summary>A number, boolean or date as written.</summary>
    public string? Raw { get; init; }

    public List<TomlValue>? Array { get; init; }

    public List<KeyValuePair<string, TomlValue>>? Table { get; init; }

    /// <summary>The table's value of a key, or null; a dotted path walks tables (<c>tool.poetry.dependencies</c>).</summary>
    public TomlValue? this[string path]
    {
        get
        {
            var value = this;
            foreach (var key in path.Split('.'))
            {
                value = value?.Table?.LastOrDefault(x => x.Key == key).Value;
            }

            return value;
        }
    }
}

/// <summary>
/// Reads TOML (1.0) into <see cref="TomlValue"/>s: tables and arrays of tables, dotted and quoted keys, the four kinds of
/// string with their escapes, arrays and inline tables over lines, comments. A value that isn't a string, array or table is
/// kept as written. Text that isn't TOML throws a <see cref="FormatException"/> naming its line.
/// </summary>
internal sealed class Toml
{
    private readonly string _text;
    private int _at;
    private int _line = 1;

    private Toml(string text) => _text = text;

    public static TomlValue Parse(string text) => new Toml(text).Document();

    private TomlValue Document()
    {
        var root = NewTable(1);
        var current = root;
        while (true)
        {
            SkipBlank(newlines: true);
            if (_at >= _text.Length)
            {
                return root;
            }

            if (Peek() == '[')
            {
                var array = Peek(1) == '[';
                _at += array ? 2 : 1;
                var line = _line;
                var keys = Keys();
                Expect(']');
                if (array)
                {
                    Expect(']');
                }

                current = array ? AppendTable(root, keys, line) : TableAt(root, keys, line);
                EndOfLine();
                continue;
            }

            KeyValue(current);
            EndOfLine();
        }
    }

    private static TomlValue NewTable(int line) => new() { Line = line, Table = [] };

    /// <summary>The table a <c>[a.b]</c> header names, made where missing; through an array of tables, its last.</summary>
    private TomlValue TableAt(TomlValue root, IReadOnlyList<string> keys, int line)
    {
        var table = root;
        foreach (var key in keys)
        {
            var next = table.Table!.LastOrDefault(x => x.Key == key).Value;
            if (next is null)
            {
                next = NewTable(line);
                table.Table!.Add(new(key, next));
            }

            table = next.Array is { Count: > 0 } array ? array[^1] : next;
            if (table.Table is null)
            {
                throw Error($"`{key}` is already a value, not a table");
            }
        }

        return table;
    }

    /// <summary>A new table at the end of the array of tables a <c>[[a.b]]</c> header names.</summary>
    private TomlValue AppendTable(TomlValue root, IReadOnlyList<string> keys, int line)
    {
        var parent = TableAt(root, keys.Take(keys.Count - 1).ToList(), line);
        var array = parent.Table!.LastOrDefault(x => x.Key == keys[^1]).Value;
        if (array is null)
        {
            array = new TomlValue { Line = line, Array = [] };
            parent.Table!.Add(new(keys[^1], array));
        }

        if (array.Array is null)
        {
            throw Error($"`{keys[^1]}` is already a table, not an array of tables");
        }

        var table = NewTable(line);
        array.Array.Add(table);
        return table;
    }

    private void KeyValue(TomlValue table)
    {
        var line = _line;
        var keys = Keys();
        SkipBlank(newlines: false);
        Expect('=');
        SkipBlank(newlines: false);
        var value = Value();
        var target = table;
        foreach (var key in keys.Take(keys.Count - 1))
        {
            var next = target.Table!.LastOrDefault(x => x.Key == key).Value;
            if (next is null)
            {
                next = NewTable(line);
                target.Table!.Add(new(key, next));
            }

            target = next.Table is not null ? next : throw Error($"`{key}` is already a value, not a table");
        }

        target.Table!.Add(new(keys[^1], value));
    }

    private List<string> Keys()
    {
        var keys = new List<string>();
        while (true)
        {
            SkipBlank(newlines: false);
            keys.Add(Peek() switch
            {
                '"' => BasicString(),
                '\'' => LiteralString(),
                _ => BareKey()
            });
            SkipBlank(newlines: false);
            if (Peek() != '.')
            {
                return keys;
            }

            _at++;
        }
    }

    private string BareKey()
    {
        var start = _at;
        while (_at < _text.Length && (char.IsAsciiLetterOrDigit(_text[_at]) || _text[_at] is '_' or '-'))
        {
            _at++;
        }

        return _at > start ? _text[start.._at] : throw Error("a key was expected");
    }

    private TomlValue Value()
    {
        var line = _line;
        switch (Peek())
        {
            case '"':
                return new TomlValue { Line = line, String = _text.AsSpan(_at).StartsWith("\"\"\"") ? MultilineBasic() : BasicString() };
            case '\'':
                return new TomlValue { Line = line, String = _text.AsSpan(_at).StartsWith("'''") ? MultilineLiteral() : LiteralString() };
            case '[':
                _at++;
                var items = new List<TomlValue>();
                while (true)
                {
                    SkipBlank(newlines: true);
                    if (Peek() == ']')
                    {
                        _at++;
                        return new TomlValue { Line = line, Array = items };
                    }

                    items.Add(Value());
                    SkipBlank(newlines: true);
                    if (Peek() == ',')
                    {
                        _at++;
                    }
                    else if (Peek() != ']')
                    {
                        throw Error("`,` or `]` was expected in an array");
                    }
                }
            case '{':
                _at++;
                var table = NewTable(line);
                while (true)
                {
                    SkipBlank(newlines: true);
                    if (Peek() == '}')
                    {
                        _at++;
                        return table;
                    }

                    KeyValue(table);
                    SkipBlank(newlines: true);
                    if (Peek() == ',')
                    {
                        _at++;
                    }
                    else if (Peek() != '}')
                    {
                        throw Error("`,` or `}` was expected in an inline table");
                    }
                }
            default:
                var start = _at;
                while (_at < _text.Length && _text[_at] is not (',' or ']' or '}' or '\n' or '\r' or '#'))
                {
                    _at++;
                }

                var raw = _text[start.._at].Trim();
                return raw.Length > 0 ? new TomlValue { Line = line, Raw = raw } : throw Error("a value was expected");
        }
    }

    private string BasicString()
    {
        _at++;
        var text = new StringBuilder();
        while (true)
        {
            if (_at >= _text.Length || _text[_at] is '\n')
            {
                throw Error("a string isn't closed");
            }

            var c = _text[_at++];
            if (c == '"')
            {
                return text.ToString();
            }

            text.Append(c == '\\' ? Escape() : c.ToString());
        }
    }

    private string LiteralString()
    {
        _at++;
        var end = _text.IndexOf('\'', _at);
        var newline = _text.IndexOf('\n', _at);
        if (end < 0 || newline >= 0 && newline < end)
        {
            throw Error("a string isn't closed");
        }

        var value = _text[_at..end];
        _at = end + 1;
        return value;
    }

    private string MultilineBasic()
    {
        _at += 3;
        SkipFirstNewline();
        var text = new StringBuilder();
        while (true)
        {
            if (_at >= _text.Length)
            {
                throw Error("a string isn't closed");
            }

            if (_text.AsSpan(_at).StartsWith("\"\"\"") && !_text.AsSpan(_at).StartsWith("\"\"\"\""))
            {
                _at += 3;
                return text.ToString();
            }

            var c = _text[_at++];
            if (c == '\n')
            {
                _line++;
            }

            if (c != '\\')
            {
                text.Append(c);
                continue;
            }

            // A backslash at the end of a line trims the line break and the whitespace after it.
            if (_at < _text.Length && _text[_at] is ' ' or '\t' or '\r' or '\n')
            {
                var save = _at;
                while (_at < _text.Length && _text[_at] is ' ' or '\t')
                {
                    _at++;
                }

                if (_at < _text.Length && _text[_at] is '\r' or '\n')
                {
                    while (_at < _text.Length && _text[_at] is ' ' or '\t' or '\r' or '\n')
                    {
                        if (_text[_at] == '\n')
                        {
                            _line++;
                        }

                        _at++;
                    }

                    continue;
                }

                _at = save;
            }

            text.Append(Escape());
        }
    }

    private string MultilineLiteral()
    {
        _at += 3;
        SkipFirstNewline();
        var end = _text.IndexOf("'''", _at, StringComparison.Ordinal);
        if (end < 0)
        {
            throw Error("a string isn't closed");
        }

        while (end + 3 < _text.Length && _text[end + 3] == '\'')
        {
            end++;
        }

        var value = _text[_at..end];
        _line += value.Count(x => x == '\n');
        _at = end + 3;
        return value;
    }

    private void SkipFirstNewline()
    {
        if (_text.AsSpan(_at).StartsWith("\r\n"))
        {
            _at += 2;
            _line++;
        }
        else if (Peek() == '\n')
        {
            _at++;
            _line++;
        }
    }

    private string Escape()
    {
        if (_at >= _text.Length)
        {
            throw Error("an escape isn't finished");
        }

        var c = _text[_at++];
        switch (c)
        {
            case 'b': return "\b";
            case 't': return "\t";
            case 'n': return "\n";
            case 'f': return "\f";
            case 'r': return "\r";
            case 'e': return "\u001b";
            case '"': return "\"";
            case '\\': return "\\";
            case 'u' or 'U':
                var length = c == 'u' ? 4 : 8;
                if (_at + length > _text.Length || !int.TryParse(_text.AsSpan(_at, length), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                {
                    throw Error("a unicode escape isn't valid");
                }

                _at += length;
                return char.ConvertFromUtf32(code);
            default:
                throw Error($"`\\{c}` isn't an escape");
        }
    }

    /// <summary>Spaces, tabs and comments; line breaks too where <paramref name="newlines"/>.</summary>
    private void SkipBlank(bool newlines)
    {
        while (_at < _text.Length)
        {
            var c = _text[_at];
            if (c is ' ' or '\t' || c == '\r' && newlines)
            {
                _at++;
            }
            else if (c == '\n' && newlines)
            {
                _at++;
                _line++;
            }
            else if (c == '#')
            {
                while (_at < _text.Length && _text[_at] != '\n')
                {
                    _at++;
                }
            }
            else
            {
                return;
            }
        }
    }

    private void EndOfLine()
    {
        SkipBlank(newlines: false);
        if (Peek() == '\r')
        {
            _at++;
        }

        if (_at < _text.Length && Peek() != '\n')
        {
            throw Error("a line break was expected");
        }
    }

    private void Expect(char c)
    {
        if (Peek() != c)
        {
            throw Error($"`{c}` was expected");
        }

        _at++;
    }

    private char Peek(int ahead = 0) => _at + ahead < _text.Length ? _text[_at + ahead] : '\0';

    private FormatException Error(string message) => new($"Line {_line}: {message}.");
}
