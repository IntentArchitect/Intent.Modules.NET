using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// Known violations (guardrails plan, decision 6): the entries of each rule element's Suppression File for the violations the
/// code had when the rule was turned on. The rule doesn't report them, a violation fixed leaves its file, and one that moved is
/// written where it is now; the host stages each changed file. A file grows only by hand: each finding gives the line to add.
/// </summary>
public sealed partial class DriftEngine
{
    /// <summary>A rule element's Suppression File: its name, and its entries in the file's order.</summary>
    private sealed record SuppressionList(string FileName, RuleElement Rule, IReadOnlyList<SuppressionEntry> Entries);

    /// <summary>What a known violation is recognised by: its rule, file, enclosing member (empty for none) and key.</summary>
    private sealed record Held(string Rule, string File, string Member, string Key);

    /// <summary>What an opt-in rule found where a rule element turned it on, that no exception excepts.</summary>
    /// <param name="Placed">Another finding already reports its place (<see cref="OptIn"/>), so it isn't reported again.</param>
    /// <param name="Approves">Its rule's findings are accepted as approvals (<see cref="IPolicyRule.AcceptedByApproval"/>).</param>
    /// <param name="Description">What happened, as an approval accepting it records it (<see cref="RuleViolation.Description"/>).</param>
    /// <param name="FromLayer">The Layer the code is in, for a rule about Layers (<see cref="RuleViolation.FromLayer"/>).</param>
    /// <param name="ToLayer">The Layer it uses and may not.</param>
    private sealed record Candidate(string Rule, UnmodelledCode Code, RuleElement Deciding, bool Placed, Held Violation, bool Approves = false, string? Description = null,
        string? FromLayer = null, string? ToLayer = null);

    /// <summary>Every file's known violations as the run found them (<see cref="RunResult.KnownViolationEntries"/>).</summary>
    private readonly List<KnownViolationEntry> _knownEntries = [];

    /// <summary>Every file's approvals (<see cref="RunResult.Approvals"/>).</summary>
    private readonly List<ApprovalEntry> _approvalEntries = [];

    private CodeLines? _codeLines;

    /// <summary>The text of lines of the code, each file read once.</summary>
    private CodeLines Lines => _codeLines ??= new CodeLines(_input.OutputFolder);

    /// <summary>
    /// What a candidate's finding is about: a violation of the model, its element; code, its file and line. A known
    /// violation that matches it covers the same, so the Drift tab tells a set-aside break from a fixed one.
    /// </summary>
    private static Anchor SubjectOf(Candidate candidate) =>
        candidate.Code.At.File.Length == 0 && candidate.Code.Owner is not null
            ? new Anchor(Element: candidate.Code.Owner)
            : new Anchor(File: candidate.Code.At.File, Line: candidate.Code.At.Line);

    /// <summary>What an entry, as a known violation, is recognised by.</summary>
    private static Held HeldOf(SuppressionEntry entry) => new(entry.Rule, entry.File, entry.Member ?? "", entry.Key);

    /// <summary>
    /// Each file's known violations as <see cref="RunResult.KnownViolationEntries"/> gives them: the line of the file each is at,
    /// and what it covers, which is what its candidate's finding is about, or for one nothing matched, its file or key.
    /// </summary>
    private void KnownEntries(IEnumerable<(SuppressionList List, int Index, Candidate? Found, bool? Matches)> held, IReadOnlyDictionary<Candidate, Finding> findingOf)
    {
        foreach (var (list, index, found, matches) in held)
        {
            var was = list.Entries[index];
            var code = found?.Code.At is { File.Length: > 0 } span ? span : null;
            _knownEntries.Add(new KnownViolationEntry(list.Rule.Id, list.FileName, was.Line ?? 0, was, matches,
                found is not null ? SubjectOf(found) : was.File.Length > 0 ? new Anchor(File: was.File) : new Anchor(Text: was.Key),
                code, code is null ? null : Lines.Of(code.File, code.Line),
                found is null ? null : findingOf.TryGetValue(found, out var finding) ? finding.Message : found.Code.Message));
        }
    }

    /// <summary>
    /// The findings known violations and approvals kept out of the report: not verified code, so never linked as verified.
    /// </summary>
    private readonly List<Finding> _knownFindings = [];

    /// <summary>Each Suppression File this run changed, by its name, with its entries as the run leaves them.</summary>
    private readonly Dictionary<string, IReadOnlyList<SuppressionEntry>> _suppressionRewrites = new(StringComparer.Ordinal);

    private ILookup<string, TypeNode>? _typesByFile;

    /// <summary>
    /// The Suppression Files, by their rule element's id. A file no rule element's id names, a second file for one rule, and a
    /// file that can't be read are configuration errors; while a rule's file can't be read, the rule reports everything it finds.
    /// </summary>
    private Dictionary<string, SuppressionList> SuppressionLists(List<Finding> findings)
    {
        var lists = new Dictionary<string, SuppressionList>(StringComparer.Ordinal);
        foreach (var file in _input.Suppressions.OrderBy(x => x.Name, StringComparer.Ordinal))
        {
            var path = $"{_input.SuppressionsFolder}/{file.Name}";
            var shortId = SuppressionFiles.ShortIdOf(file.Name);
            var rules = shortId is null ? [] : _rules.Rules.Where(x => SuppressionFiles.ShortId(x.Id) == shortId).ToList();
            if (rules.Count != 1)
            {
                findings.Add(Config("config/suppressions", rules.Count == 0
                    ? $"The Suppression File `{path}` is no rule element's: its name doesn't end with `__` and the first eight characters of a rule's id, as `{SuppressionFiles.FileName("Name", "1a2b3c4d")}`. Its rule was removed, so delete it, or rename it for its rule."
                    : $"The Suppression File `{path}` could be the file of {string.Join(" or ", rules.Select(x => x.Label))}, whose ids start alike. Move its entries to a file named with more of its rule's id."));
                continue;
            }

            var rule = rules[0];
            if (lists.TryGetValue(rule.Id, out var first))
            {
                findings.Add(Config("config/suppressions",
                    $"The Suppression Files `{_input.SuppressionsFolder}/{first.FileName}` and `{path}` are both the {rule.Label} rule's. Move this one's entries to the first, and delete it.", rule.Id));
                continue;
            }

            if (file.Error is { } error)
            {
                findings.Add(Config("config/suppressions",
                    $"The Suppression File `{path}` of the {rule.Label} rule can't be read: {error.TrimEnd('.')}. Correct it; until then the rule reports everything it finds.", rule.Id));
                continue;
            }

            lists[rule.Id] = new SuppressionList(file.Name, rule, file.Entries);
        }

        return lists;
    }

    /// <summary>
    /// The candidates the files' known violations hold, each rule element's against its own file. A violation is known by its
    /// rule, file, member and key; then one the code moved, by its rule and key in the same file, then in any file. One nothing
    /// found was fixed, and leaves its file, unless its rule failed or its file couldn't be read cleanly. Other entries stay.
    /// </summary>
    /// <param name="held">Told of every known violation as the run leaves it: the candidate that matched it, and whether it still matches.</param>
    private HashSet<Candidate> MatchKnown(IReadOnlyList<Candidate> candidates, Dictionary<string, SuppressionList> lists, IReadOnlySet<string> failed, List<Finding> findings,
        List<(SuppressionList List, int Index, Candidate? Found, bool? Matches)> held)
    {
        var known = new HashSet<Candidate>(ReferenceEqualityComparer.Instance);
        if (lists.Count == 0)
        {
            return known;
        }

        var unclean = _graph.Files.Where(x => x.Errors.Count > 0).Select(x => x.Path).Concat(_graph.Failures.Select(x => x.File)).ToHashSet(StringComparer.Ordinal);
        var (heldCount, fixedCount, movedCount) = (0, 0, 0);
        foreach (var list in lists.Values)
        {
            var mine = candidates.Where(x => x.Deciding.Id == list.Rule.Id).ToList();
            var slots = Enumerable.Range(0, list.Entries.Count).Where(i => list.Entries[i].Kind == SuppressionKind.KnownViolation).ToList();
            // Each known violation, as the run leaves it: null until something found it.
            var now = new Held?[list.Entries.Count];
            var by = new Candidate?[list.Entries.Count];
            foreach (var pass in new Func<Held, Held, bool>[]
                     {
                         (was, found) => was == found,
                         (was, found) => was.Rule == found.Rule && was.Key == found.Key && was.File == found.File,
                         (was, found) => was.Rule == found.Rule && was.Key == found.Key
                     })
            {
                foreach (var candidate in mine.Where(x => !known.Contains(x)))
                {
                    var slot = slots.FirstOrDefault(i => now[i] is null && pass(HeldOf(list.Entries[i]), candidate.Violation), -1);
                    if (slot >= 0)
                    {
                        now[slot] = candidate.Violation;
                        by[slot] = candidate;
                        known.Add(candidate);
                    }
                }
            }

            // Every known violation is told of with whether it still matches, before one nothing found leaves the file (R1.10).
            var kept = new List<SuppressionEntry>();
            var changed = false;
            for (var i = 0; i < list.Entries.Count; i++)
            {
                var entry = list.Entries[i];
                if (entry.Kind != SuppressionKind.KnownViolation)
                {
                    kept.Add(entry);
                }
                else if (now[i] is { } found)
                {
                    var moved = found != HeldOf(entry);
                    kept.Add(moved ? entry with { File = found.File, Member = found.Member.Length == 0 ? null : found.Member, Key = found.Key } : entry);
                    (movedCount, changed) = (movedCount + (moved ? 1 : 0), changed || moved);
                    held.Add((list, i, by[i], true));
                }
                else if (failed.Contains(entry.Rule) || failed.Contains(list.Rule.Id) || unclean.Contains(entry.File))
                {
                    kept.Add(entry);
                    held.Add((list, i, null, null));
                }
                else
                {
                    (fixedCount, changed) = (fixedCount + 1, true);
                    held.Add((list, i, null, false));
                }
            }

            heldCount += now.Count(x => x is not null);
            if (changed)
            {
                _suppressionRewrites[list.FileName] = kept;
            }
        }

        // The report holds only drift, so what the files did goes to the log.
        findings.Add(new Finding("optin/knownViolations", ScopeArea, "Code", "info",
            $"Known violations: {heldCount} held in {lists.Count} {(lists.Count == 1 ? "Suppression File" : "Suppression Files")}, {fixedCount} fixed and {movedCount} moved" +
            (_suppressionRewrites.Count == 0 ? "." : $", so {string.Join(", ", _suppressionRewrites.Keys.Order(StringComparer.Ordinal).Select(x => $"`{_input.SuppressionsFolder}/{x}`"))} {(_suppressionRewrites.Count == 1 ? "changes" : "change")}."),
            Root));
        return known;
    }

    /// <summary>The entry that would hold a candidate as a known violation: its rule, file, member and key.</summary>
    private static SuppressionEntry KnownViolationOf(Candidate candidate) =>
        new(SuppressionKind.KnownViolation, candidate.Violation.Rule, candidate.Violation.File, candidate.Violation.Key)
        {
            Member = candidate.Violation.Member.Length == 0 ? null : candidate.Violation.Member
        };

    /// <summary>
    /// The type or member whose declaration holds a place: the innermost, as <c>Type.Member</c> or <c>Type</c>, or empty where
    /// none does, such as a file's first line above its types.
    /// </summary>
    private string MemberAt(Span at)
    {
        _typesByFile ??= _graph.Types.SelectMany(t => t.Declarations.Select(x => x.File).Concat(t.Members.Select(x => x.At.File)).Distinct().Select(f => (File: f, Type: t)))
            .ToLookup(x => x.File, x => x.Type, StringComparer.Ordinal);
        (TypeNode Type, Span At)? type = null;
        (TypeNode Type, MemberNode Member)? member = null;
        foreach (var candidate in _typesByFile[at.File])
        {
            foreach (var declaration in candidate.Declarations.Where(x => Inside(x, at)))
            {
                if (type is not { } inner || Lines(declaration) < Lines(inner.At))
                {
                    type = (candidate, declaration);
                }
            }

            foreach (var node in candidate.Members.Where(x => Inside(x.At, at)))
            {
                if (member is not { } inner || Lines(node.At) < Lines(inner.Member.At))
                {
                    member = (candidate, node);
                }
            }
        }

        // A member of the innermost type, or of a type holding it, holds the place more closely than a type it is in.
        if (member is { } found && (type is not { } holder || Lines(found.Member.At) <= Lines(holder.At)))
        {
            return $"{found.Type.Name}.{found.Member.Name}";
        }

        return type?.Type.Name ?? "";

        static int Lines(Span span) => (span.EndLine ?? span.Line) - span.Line;
    }
}
