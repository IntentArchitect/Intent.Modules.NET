using System.Text.Encodings.Web;
using System.Text.Json;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// A decision a rule element's decision list holds: what the rule found that a person accepted, such as a package not on the
/// allowlist or a contract change that breaks clients, with who accepted it and when. The rule doesn't report what it
/// matches, by its rule, file and key.
/// </summary>
/// <param name="Rule">The finding's rule: <c>guardrails/newPackages</c>.</param>
/// <param name="File">Its file, relative to the output folder; empty for a finding about a model element.</param>
/// <param name="Key">What the rule names it by (<see cref="Extensions.RuleViolation.Key"/>): the package, the contract change.</param>
/// <param name="Description">What happened, for a person reading the list (<see cref="Extensions.RuleViolation.Description"/>).</param>
/// <param name="By">Who accepted it.</param>
/// <param name="At">When, as a date: <c>2026-12-07</c>.</param>
public sealed record Decision(string Rule, string File, string Key, string Description, string By, string At);

/// <summary>
/// A decision list's file: one per rule element, named for it as its known violations list is
/// (<see cref="KnownViolationList.FileName"/>), holding its decisions one per line. A run only reads it: decisions are
/// added by whoever the user asks, and stay as the record of what was decided, by whom and when.
/// <code>
/// {
///   "decisions": [
///     { "rule": "guardrails/newPackages", "file": "src/Shop.Api/Shop.Api.csproj", "key": "Serilog", "description": "`src/Shop.Api/Shop.Api.csproj` adds the package `Serilog` 4.0.0 since `origin/main`.", "by": "Jane Smith", "at": "2026-12-07" }
///   ]
/// }
/// </code>
/// </summary>
public static class DecisionList
{
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The list's decisions, in its order.</summary>
    /// <exception cref="FormatException">It isn't a list: what is wrong, and where.</exception>
    public static IReadOnlyList<Decision> Read(string text)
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
            if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("decisions", out var decisions) || decisions.ValueKind != JsonValueKind.Array)
            {
                throw new FormatException("it has no `decisions` array");
            }

            var list = new List<Decision>();
            var index = 0;
            foreach (var item in decisions.EnumerateArray())
            {
                index++;
                if (item.ValueKind != JsonValueKind.Object)
                {
                    throw new FormatException($"decision {index} isn't an object");
                }

                list.Add(new Decision(Text(item, "rule", index), Text(item, "file", index), Text(item, "key", index), Text(item, "description", index),
                    Text(item, "by", index), Text(item, "at", index)));
            }

            return list;
        }
    }

    /// <summary>One decision as a list's line holds it, which is also how a finding gives it.</summary>
    public static string Entry(Decision decision) =>
        $"{{ \"rule\": {Json(decision.Rule)}, \"file\": {Json(decision.File)}, \"key\": {Json(decision.Key)}, \"description\": {Json(decision.Description)}, \"by\": {Json(decision.By)}, \"at\": {Json(decision.At)} }}";

    private static string Json(string value) => JsonSerializer.Serialize(value, Options);

    private static string Text(JsonElement item, string name, int index) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : throw new FormatException($"decision {index} has no `{name}` text");
}
