using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Intent.Modules.Common.DriftEngine.Tests.Harness;

/// <summary>
/// A Suppression File's text read as the Software Factory reads it (<c>{ "suppressions": [ … ] }</c>), each entry with its line,
/// or why it can't be read: what a test standing in for the host gives the engine.
/// </summary>
internal static class SuppressionText
{
    /// <summary>Each file's text, by its name, read.</summary>
    public static IReadOnlyList<SuppressionFile> Files(IReadOnlyDictionary<string, string>? texts) =>
        texts?.Select(x => Read(x.Key, x.Value)).ToList() ?? [];

    /// <summary>One file's text, read: its entries in order, or none and the reason.</summary>
    public static SuppressionFile Read(string name, string text)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        }
        catch (JsonException e)
        {
            return new SuppressionFile(name, [], $"it isn't JSON ({e.Message})");
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("suppressions", out var items) || items.ValueKind != JsonValueKind.Array)
            {
                return new SuppressionFile(name, [], "it has no `suppressions` array");
            }

            var lines = Lines(text);
            var entries = new List<SuppressionEntry>();
            var index = 0;
            foreach (var item in items.EnumerateArray())
            {
                index++;
                if (item.ValueKind != JsonValueKind.Object || Text(item, "kind") is not { } kindName || Text(item, "rule") is not { } rule || Text(item, "key") is not { } key)
                {
                    return new SuppressionFile(name, [], $"entry {index} has no `kind`, `rule` or `key` text");
                }

                var kind = kindName switch
                {
                    "knownViolation" => SuppressionKind.KnownViolation,
                    "approval" => SuppressionKind.Approval,
                    "warnOnly" => SuppressionKind.WarnOnly,
                    _ => (SuppressionKind?)null
                };
                if (kind is null)
                {
                    return new SuppressionFile(name, [], $"entry {index} has the kind `{kindName}`, which is neither `knownViolation` nor `approval`");
                }

                entries.Add(new SuppressionEntry(kind.Value, rule, Text(item, "file") ?? "", key)
                {
                    Member = Text(item, "member"),
                    Description = Text(item, "description"),
                    Reason = Text(item, "reason"),
                    ReviewBy = Text(item, "reviewBy") is { } date
                        ? DateTimeOffset.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)
                        : null,
                    Line = index <= lines.Count ? lines[index - 1] : null
                });
            }

            return new SuppressionFile(name, entries);
        }
    }

    private static string? Text(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>The line, counting from 1, each item of the <c>suppressions</c> array starts on, in order.</summary>
    private static IReadOnlyList<int> Lines(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        var lines = new List<int>();
        var (line, counted, inArray) = (1, 0, false);
        while (reader.Read())
        {
            if (!inArray)
            {
                inArray = reader.TokenType == JsonTokenType.PropertyName && reader.CurrentDepth == 1 && reader.ValueTextEquals("suppressions") && reader.Read() &&
                          reader.TokenType == JsonTokenType.StartArray;
                continue;
            }

            if (reader.CurrentDepth == 1 && reader.TokenType == JsonTokenType.EndArray)
            {
                break;
            }

            if (reader.CurrentDepth == 2 && reader.TokenType is not (JsonTokenType.EndObject or JsonTokenType.EndArray))
            {
                for (; counted < (int)reader.TokenStartIndex; counted++)
                {
                    line += bytes[counted] == (byte)'\n' ? 1 : 0;
                }

                lines.Add(line);
                reader.Skip();
            }
        }

        return lines;
    }
}
