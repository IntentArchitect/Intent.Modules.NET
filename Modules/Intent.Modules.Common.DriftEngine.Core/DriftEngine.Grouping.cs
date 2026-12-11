using Intent.Metadata.Models;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// One finding per cause for what the engine can't check (claims-and-findings.md, One finding per cause): the claims no
/// rule reads (<c>noRule</c>) and the model features no vocabulary reads (<c>engine/noVocabulary</c>). A codebase on a
/// framework with no reader gave one row per element and claim, all saying the same thing; findings that share a cause in
/// one Area are one row, with the count, the first elements named and every element in its <see cref="Finding.Against"/>.
/// Each claim keeps its own outcome in the run's result. Every other finding needs its own fix, so it stays its own row.
/// </summary>
public sealed partial class DriftEngine
{
    /// <summary>How many elements a grouped finding names in its message; the rest are in its <see cref="Finding.Against"/>.</summary>
    private const int NamedInGroup = 3;

    /// <summary>
    /// The claims' findings, in the claims' order. <c>noRule</c> claims of one kind with one detail (the readers that found
    /// none of their framework's code, or what a reader said its code can't say) in one Area are one finding, where the first
    /// of them would have been.
    /// </summary>
    private IEnumerable<Finding> ClaimFindings(IReadOnlyList<Claim> claims)
    {
        static (string Area, string Kind, string Detail) Cause(Claim claim) => (claim.Area, claim.Kind, claim.Reading?.Detail ?? "");

        var groups = claims.Where(x => x.Reason == "noRule")
            .GroupBy(Cause)
            .Where(x => x.Select(c => c.Element).Distinct(StringComparer.Ordinal).Skip(1).Any())
            .ToDictionary(x => x.Key, x => x.ToList());
        var reported = new HashSet<(string, string, string)>();
        foreach (var claim in claims)
        {
            if (claim.Reason != "noRule" || !groups.TryGetValue(Cause(claim), out var group))
            {
                yield return Report(claim);
            }
            else if (reported.Add(Cause(claim)))
            {
                yield return NoRuleFinding(group);
            }
        }
    }

    /// <summary>
    /// One finding for the <c>noRule</c> claims of one cause. Its subject is the cause, never the count or the elements, so
    /// it is the same finding when another element is modelled.
    /// </summary>
    private Finding NoRuleFinding(IReadOnlyList<Claim> claims)
    {
        var first = claims[0];
        var elements = claims.DistinctBy(x => x.Element, StringComparer.Ordinal).ToList();
        var label = Capitalised(first.Definition.Label);
        var detail = first.Reading?.Detail ?? "";
        return new Finding($"claim/{first.Kind}", first.Area, "ModelCode", "error",
            $"{label} can't be verified for {Counted(elements.Select(x => x.Source.SpecializationType).ToList())} (noRule). {detail} {Named(elements.Select(Display).ToList())} A custom drift rule can read it.",
            new Anchor(Text: $"{label} (noRule): {detail}"), [first.Kind], elements.Select(x => new Anchor(Element: x.Element)).ToList());
    }

    /// <summary>What an <c>engine/noVocabulary</c> finding is one of: the feature nothing reads, and how to word several of it.</summary>
    /// <param name="Feature">The feature, as a non-claim names it: <c>stereotype:Column/Collation</c>.</param>
    /// <param name="Variant">What else makes it another cause: the element type a stereotype read elsewhere isn't read on.</param>
    /// <param name="Display">What the finding calls its element.</param>
    /// <param name="Lead">The sentence's start for a count of them: "52 Enums aren't checked".</param>
    /// <param name="Why">Why none is checked.</param>
    private sealed record UnreadCause(string Feature, string Variant, string Display, Func<int, string> Lead, string Why);

    /// <summary>Each <c>engine/noVocabulary</c> finding's cause, by the finding itself (a record's equality is its values').</summary>
    private readonly Dictionary<Finding, UnreadCause> _unreadCauses = new(ReferenceEqualityComparer.Instance);

    private Finding Unread(string designer, UnreadCause cause, string message, Anchor subject)
    {
        var finding = new Finding(NoVocabulary, designer, "ModelCode", "error", message, subject);
        _unreadCauses[finding] = cause;
        return finding;
    }

    /// <summary>
    /// The coverage findings with those of one feature in one designer as one finding, where the first of them was. Its
    /// subject is the feature, never the count or the elements.
    /// </summary>
    private List<Finding> GroupedUnread(IReadOnlyList<Finding> findings)
    {
        (string Area, string Feature, string Variant)? Cause(Finding finding) =>
            _unreadCauses.TryGetValue(finding, out var cause) ? (finding.Area, cause.Feature, cause.Variant) : null;

        var groups = findings.Where(x => Cause(x) is not null).GroupBy(x => Cause(x)!.Value).Where(x => x.Skip(1).Any()).ToDictionary(x => x.Key, x => x.ToList());
        var reported = new HashSet<(string, string, string)>();
        var grouped = new List<Finding>();
        foreach (var finding in findings)
        {
            if (Cause(finding) is not { } key || !groups.TryGetValue(key, out var group))
            {
                grouped.Add(finding);
                continue;
            }

            if (!reported.Add(key))
            {
                continue;
            }

            var cause = _unreadCauses[finding];
            grouped.Add(new Finding(NoVocabulary, finding.Area, "ModelCode", "error",
                $"{cause.Lead(group.Count)}: {cause.Why} {Named(group.Select(x => _unreadCauses[x].Display).ToList())} Add vocabulary for it, or declare it non-checkable with a reason.",
                new Anchor(Text: $"{finding.Area} designer's {Describe(cause.Feature)}"), Against: group.Select(x => x.Subject).Distinct().ToList()));
        }

        return grouped;
    }

    /// <summary>"140 Components", or "140 elements (77 Classes, 63 Enums)" when they are of several element types.</summary>
    private static string Counted(IReadOnlyList<string> types)
    {
        var byType = types.GroupBy(x => x, StringComparer.Ordinal).OrderByDescending(x => x.Count()).ThenBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => $"{x.Count()} {Plural(x.Key)}").ToList();
        return byType.Count == 1 ? byType[0] : $"{types.Count} elements ({string.Join(", ", byType)})";
    }

    /// <summary>The first elements of a group, named: "First: `A`, `B`, `C`." All of them when they are that few.</summary>
    private static string Named(IReadOnlyList<string> displays) =>
        $"{(displays.Count > NamedInGroup ? "First" : "They are")}: {string.Join(", ", displays.Take(NamedInGroup).Select(x => x.StartsWith('`') || x.Contains('`') ? x : $"`{x}`"))}.";

    private static string Capitalised(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>An element type's name for several of it: Classes, Queries, DTO-Fields.</summary>
    private static string Plural(string noun) => noun switch
    {
        "" => "elements",
        _ when noun.EndsWith('s') || noun.EndsWith('x') || noun.EndsWith("ch", StringComparison.Ordinal) || noun.EndsWith("sh", StringComparison.Ordinal) => noun + "es",
        _ when noun.Length > 1 && noun.EndsWith('y') && !"aeiou".Contains(noun[^2]) => noun[..^1] + "ies",
        _ => noun + "s"
    };
}
