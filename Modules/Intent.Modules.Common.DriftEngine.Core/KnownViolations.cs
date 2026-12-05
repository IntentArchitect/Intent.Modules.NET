using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// A violation a rule element's known violations list holds (guardrails plan, decision 6): code the rule found when it was
/// turned on, which it doesn't report. It is recognised by its rule, file, enclosing member and key, never by its line.
/// </summary>
/// <param name="Rule">The finding's rule: <c>optin/unmodelled.type</c>.</param>
/// <param name="File">Its file, relative to the output folder.</param>
/// <param name="Member">The type or member whose declaration holds it, as <c>Type.Member</c> or <c>Type</c>; empty for neither.</param>
/// <param name="Key">What the rule names the code by, wherever it is (<see cref="Extensions.UnmodelledCode.Key"/>).</param>
public sealed record KnownViolation(string Rule, string File, string Member, string Key);

/// <summary>
/// A known violations list's file: one per rule element, named for it, holding its violations one per line, so a list's
/// change reads as a line removed or moved:
/// <code>
/// {
///   "violations": [
///     { "rule": "optin/unmodelled.type", "file": "src/Ordering.Domain/Exceptions/OrderingDomainException.cs", "member": "OrderingDomainException", "key": "OrderingDomainException" }
///   ]
/// }
/// </code>
/// </summary>
public static class KnownViolationList
{
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly Regex Suffix = new(@"__([0-9a-z]{8})\.json$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// A rule element's list's file name: its name as a file name, then <c>__</c> and the first eight characters of its id,
    /// as Intent Architect names an element's own file. The short id says whose list it is, so a renamed rule keeps its list.
    /// </summary>
    public static string FileName(string ruleName, string ruleId)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var name = new string(ruleName.Select(x => invalid.Contains(x) ? '_' : x).ToArray()).Trim();
        return $"{(name.Length == 0 ? "Rule" : name)}__{ShortId(ruleId)}.json";
    }

    /// <summary>The first eight letters and digits of a rule element's id, lower case: what ends its list's file name.</summary>
    public static string ShortId(string ruleId) => new string(ruleId.Where(char.IsLetterOrDigit).Take(8).ToArray()).ToLowerInvariant();

    /// <summary>The short id a list's file name ends with, or null when it ends with none.</summary>
    public static string? ShortIdOf(string fileName) => Suffix.Match(fileName) is { Success: true } match ? match.Groups[1].Value.ToLowerInvariant() : null;

    /// <summary>The list's violations, in its order.</summary>
    /// <exception cref="FormatException">It isn't a list: what is wrong, and where.</exception>
    public static IReadOnlyList<KnownViolation> Read(string text)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        }
        catch (JsonException e)
        {
            throw new FormatException($"it isn't JSON ({e.Message})");
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("violations", out var violations) || violations.ValueKind != JsonValueKind.Array)
            {
                throw new FormatException("it has no `violations` array");
            }

            var list = new List<KnownViolation>();
            var index = 0;
            foreach (var item in violations.EnumerateArray())
            {
                index++;
                if (item.ValueKind != JsonValueKind.Object)
                {
                    throw new FormatException($"violation {index} isn't an object");
                }

                // A member left out is found again: the first run pairs the violation by its key, and writes where it is.
                list.Add(new KnownViolation(Text(item, "rule", index), Text(item, "file", index), Text(item, "member", index, optional: true), Text(item, "key", index)));
            }

            return list;
        }
    }

    /// <summary>The list as the Software Factory writes it: its violations by file, member, rule and key, one per line.</summary>
    public static string Write(IEnumerable<KnownViolation> violations)
    {
        var ordered = violations.OrderBy(x => x.File, StringComparer.Ordinal)
            .ThenBy(x => x.Member, StringComparer.Ordinal)
            .ThenBy(x => x.Rule, StringComparer.Ordinal)
            .ThenBy(x => x.Key, StringComparer.Ordinal)
            .ToList();
        if (ordered.Count == 0)
        {
            return "{\n  \"violations\": []\n}\n";
        }

        var text = new StringBuilder("{\n  \"violations\": [\n");
        for (var i = 0; i < ordered.Count; i++)
        {
            text.Append("    ").Append(Entry(ordered[i])).Append(i < ordered.Count - 1 ? ",\n" : "\n");
        }

        return text.Append("  ]\n}\n").ToString();
    }

    /// <summary>One violation as a list's line holds it, which is also how a finding gives it.</summary>
    public static string Entry(KnownViolation violation) =>
        $"{{ \"rule\": {Json(violation.Rule)}, \"file\": {Json(violation.File)}, \"member\": {Json(violation.Member)}, \"key\": {Json(violation.Key)} }}";

    private static string Json(string value) => JsonSerializer.Serialize(value, Options);

    private static string Text(JsonElement item, string name, int index, bool optional = false)
    {
        if (item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString()!;
        }

        return optional && !item.TryGetProperty(name, out _) ? "" : throw new FormatException($"violation {index} has no `{name}` text");
    }
}
