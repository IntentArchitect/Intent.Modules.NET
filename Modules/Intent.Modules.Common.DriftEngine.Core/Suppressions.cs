using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>The kinds of Suppression File entry, as the Software Factory's <c>DriftSuppressionKind</c> names them.</summary>
public enum SuppressionKind
{
    /// <summary>A violation the code had when its rule was turned on, which the rule doesn't report (guardrails plan, decision 6).</summary>
    KnownViolation,

    /// <summary>Never in a Suppression File: a Rule Exception is a model element.</summary>
    RuleException,

    /// <summary>What a rule found that a person accepted, such as a new package (<see cref="Extensions.IPolicyRule.AcceptedByApproval"/>).</summary>
    Approval,

    /// <summary>Reserved; the engine keeps such an entry as it is.</summary>
    WarnOnly
}

/// <summary>
/// One entry of a Suppression File, as the host read it. A known violation is recognised by its rule, file, member and key,
/// never by its line; an approval by its rule, file and key. It records no person and no date: the host's Decision Log does.
/// </summary>
/// <param name="Kind">Its kind.</param>
/// <param name="Rule">The finding's rule: <c>optin/unmodelled.type</c>, <c>guardrails/newPackages</c>.</param>
/// <param name="File">Its file, relative to the output folder with <c>/</c>; empty for a finding about a model element.</param>
/// <param name="Key">What the rule names it by (<see cref="Extensions.UnmodelledCode.Key"/>, <see cref="Extensions.RuleViolation.Key"/>).</param>
public sealed record SuppressionEntry(SuppressionKind Kind, string Rule, string File, string Key)
{
    /// <summary>The type or member whose declaration holds it, as <c>Type.Member</c> or <c>Type</c>; null or empty for neither.</summary>
    public string? Member { get; init; }

    /// <summary>What happened, as an approval records it (<see cref="Extensions.RuleViolation.Description"/>).</summary>
    public string? Description { get; init; }

    /// <summary>Its reason, where one is recorded.</summary>
    public string? Reason { get; init; }

    /// <summary>Its Review Date, where one is recorded.</summary>
    public DateTimeOffset? ReviewBy { get; init; }

    /// <summary>The line of its Suppression File it is recorded at, counting from 1; null when the host didn't say.</summary>
    public int? Line { get; init; }
}

/// <summary>
/// A Suppression File as the host read it: one per rule element, named for it (<see cref="SuppressionFiles.FileName"/>), holding
/// its known violations and approvals.
/// </summary>
/// <param name="Name">Its file name: <c>No DateTime.Now__f2e42ef7.json</c>.</param>
/// <param name="Entries">Its entries in the file's order; empty when it can't be read.</param>
/// <param name="Error">Why it can't be read, as the host words it; null when it was read.</param>
public sealed record SuppressionFile(string Name, IReadOnlyList<SuppressionEntry> Entries, string? Error = null);

/// <summary>How a Suppression File is named, and the entry a finding gives for one, in the file's own shape.</summary>
public static class SuppressionFiles
{
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly Regex Suffix = new(@"__([0-9a-z]{8})\.json$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// A rule element's file name: its name as a file name, then <c>__</c> and the first eight characters of its id, as Intent
    /// Architect names an element's own file. The short id says whose file it is, so a renamed rule keeps its file.
    /// </summary>
    public static string FileName(string ruleName, string ruleId)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var name = new string(ruleName.Select(x => invalid.Contains(x) ? '_' : x).ToArray()).Trim();
        return $"{(name.Length == 0 ? "Rule" : name)}__{ShortId(ruleId)}.json";
    }

    /// <summary>The first eight letters and digits of a rule element's id, lower case: what ends its file's name.</summary>
    public static string ShortId(string ruleId) => new string(ruleId.Where(char.IsLetterOrDigit).Take(8).ToArray()).ToLowerInvariant();

    /// <summary>The short id a file name ends with, or null when it ends with none.</summary>
    public static string? ShortIdOf(string fileName) => Suffix.Match(fileName) is { Success: true } match ? match.Groups[1].Value.ToLowerInvariant() : null;

    /// <summary>One entry as a Suppression File's line holds it, which is also how a finding gives it: no person, no date.</summary>
    public static string Entry(SuppressionEntry entry)
    {
        var text = $"{{ \"kind\": {Json(KindName(entry.Kind))}, \"rule\": {Json(entry.Rule)}, \"file\": {Json(entry.File)}";
        text += string.IsNullOrEmpty(entry.Member) ? "" : $", \"member\": {Json(entry.Member)}";
        text += $", \"key\": {Json(entry.Key)}";
        text += entry.Description is null ? "" : $", \"description\": {Json(entry.Description)}";
        text += entry.Reason is null ? "" : $", \"reason\": {Json(entry.Reason)}";
        text += entry.ReviewBy is { } reviewBy ? $", \"reviewBy\": {Json(reviewBy.ToString("yyyy-MM-dd"))}" : "";
        return text + " }";
    }

    /// <summary>A kind as a Suppression File names it: <c>knownViolation</c>, <c>approval</c>.</summary>
    public static string KindName(SuppressionKind kind) => kind switch
    {
        SuppressionKind.KnownViolation => "knownViolation",
        SuppressionKind.RuleException => "ruleException",
        SuppressionKind.Approval => "approval",
        SuppressionKind.WarnOnly => "warnOnly",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private static string Json(string value) => JsonSerializer.Serialize(value, Options);
}
