using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// Known violations (guardrails plan, decision 6): each rule element's committed list of the violations the code had when the
/// rule was turned on. The rule doesn't report them, a violation fixed leaves its list, and one that moved is written where it
/// is now; the host stages each changed list. A list grows only by hand: each finding gives the line that would hold it.
/// </summary>
public sealed partial class DriftEngine
{
    /// <summary>A rule element's list: its file's name, and its violations in the list's order.</summary>
    private sealed record KnownList(string FileName, RuleElement Rule, IReadOnlyList<KnownViolation> Violations);

    /// <summary>What an opt-in rule found where a rule element turned it on, that no exception excepts.</summary>
    /// <param name="Placed">Another finding already reports its place (<see cref="OptIn"/>), so it isn't reported again.</param>
    /// <param name="Decides">Its rule's findings are accepted as decisions (<see cref="IPolicyRule.AcceptedByDecision"/>).</param>
    /// <param name="Description">What happened, as a decision accepting it records it (<see cref="RuleViolation.Description"/>).</param>
    private sealed record Candidate(string Rule, UnmodelledCode Code, RuleElement Deciding, bool Placed, KnownViolation Violation, bool Decides = false, string? Description = null);

    /// <summary>
    /// The findings known violations and decisions kept out of the report: not verified code, so never linked as verified.
    /// </summary>
    private readonly List<Finding> _knownFindings = [];

    /// <summary>Each list this run changed, by its file name, with its new text.</summary>
    private readonly Dictionary<string, string> _knownRewrites = new(StringComparer.Ordinal);

    private ILookup<string, TypeNode>? _typesByFile;

    /// <summary>
    /// The lists, by their rule element's id. A list no rule element's id names, a second list for one rule, and a list that
    /// can't be read are configuration errors; while a rule's list can't be read, the rule reports everything it finds.
    /// </summary>
    private Dictionary<string, KnownList> KnownLists(List<Finding> findings)
    {
        var lists = new Dictionary<string, KnownList>(StringComparer.Ordinal);
        foreach (var (fileName, text) in _input.KnownViolations.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var path = $"{_input.KnownViolationsFolder}/{fileName}";
            var shortId = KnownViolationList.ShortIdOf(fileName);
            var rules = shortId is null ? [] : _rules.Rules.Where(x => KnownViolationList.ShortId(x.Id) == shortId).ToList();
            if (rules.Count != 1)
            {
                findings.Add(Config("config/knownViolations", rules.Count == 0
                    ? $"The known violations list `{path}` is no rule element's: its name doesn't end with `__` and the first eight characters of a rule's id, as `{KnownViolationList.FileName("Name", "1a2b3c4d")}`. Its rule was removed, so delete it, or rename it for its rule."
                    : $"The known violations list `{path}` could be the list of {string.Join(" or ", rules.Select(x => x.Label))}, whose ids start alike. Move its violations to a list named with more of its rule's id."));
                continue;
            }

            var rule = rules[0];
            if (lists.TryGetValue(rule.Id, out var first))
            {
                findings.Add(Config("config/knownViolations",
                    $"The known violations lists `{_input.KnownViolationsFolder}/{first.FileName}` and `{path}` are both the {rule.Label} rule's. Move this one's violations to the first, and delete it.", rule.Id));
                continue;
            }

            try
            {
                lists[rule.Id] = new KnownList(fileName, rule, KnownViolationList.Read(text));
            }
            catch (FormatException e)
            {
                findings.Add(Config("config/knownViolations",
                    $"The known violations list `{path}` of the {rule.Label} rule can't be read: {e.Message}. Correct it; until then the rule reports every violation it finds.", rule.Id));
            }
        }

        return lists;
    }

    /// <summary>
    /// The candidates the lists know, each rule element's against its own list. A violation is known by its rule, file, member
    /// and key; then one the code moved, by its rule and key in the same file, then in any file, so extracting a method or
    /// moving code doesn't make it new. A list's violation nothing found was fixed, and leaves the list, unless its rule failed
    /// this run or its file couldn't be read cleanly, which say nothing of it.
    /// </summary>
    private HashSet<Candidate> MatchKnown(IReadOnlyList<Candidate> candidates, Dictionary<string, KnownList> lists, IReadOnlySet<string> failed, List<Finding> findings)
    {
        var known = new HashSet<Candidate>(ReferenceEqualityComparer.Instance);
        if (lists.Count == 0)
        {
            return known;
        }

        var unclean = _graph.Files.Where(x => x.Errors.Count > 0).Select(x => x.Path).Concat(_graph.Failures.Select(x => x.File)).ToHashSet(StringComparer.Ordinal);
        var (held, fixedCount, movedCount) = (0, 0, 0);
        foreach (var list in lists.Values)
        {
            var mine = candidates.Where(x => x.Deciding.Id == list.Rule.Id).ToList();
            // Each of the list's violations, as the run leaves it: null until something found it.
            var now = new KnownViolation?[list.Violations.Count];
            foreach (var pass in new Func<KnownViolation, KnownViolation, bool>[]
                     {
                         (was, found) => was == found,
                         (was, found) => was.Rule == found.Rule && was.Key == found.Key && was.File == found.File,
                         (was, found) => was.Rule == found.Rule && was.Key == found.Key
                     })
            {
                foreach (var candidate in mine.Where(x => !known.Contains(x)))
                {
                    var slot = Enumerable.Range(0, now.Length).FirstOrDefault(i => now[i] is null && pass(list.Violations[i], candidate.Violation), -1);
                    if (slot >= 0)
                    {
                        now[slot] = candidate.Violation;
                        known.Add(candidate);
                    }
                }
            }

            var kept = new List<KnownViolation>();
            for (var i = 0; i < now.Length; i++)
            {
                var was = list.Violations[i];
                if (now[i] is { } found)
                {
                    kept.Add(found);
                    movedCount += found == was ? 0 : 1;
                }
                else if (failed.Contains(was.Rule) || failed.Contains(list.Rule.Id) || unclean.Contains(was.File))
                {
                    kept.Add(was);
                }
                else
                {
                    fixedCount++;
                }
            }

            held += now.Count(x => x is not null);
            if (kept.Count != list.Violations.Count || !kept.SequenceEqual(list.Violations))
            {
                _knownRewrites[list.FileName] = KnownViolationList.Write(kept);
            }
        }

        // The report holds only drift, so what the lists did goes to the log.
        findings.Add(new Finding("optin/knownViolations", ScopeArea, "Code", "info",
            $"Known violations: {held} held in {lists.Count} {(lists.Count == 1 ? "list" : "lists")}, {fixedCount} fixed and {movedCount} moved" +
            (_knownRewrites.Count == 0 ? "." : $", so {string.Join(", ", _knownRewrites.Keys.Order(StringComparer.Ordinal).Select(x => $"`{_input.KnownViolationsFolder}/{x}`"))} {(_knownRewrites.Count == 1 ? "changes" : "change")}."),
            Root));
        return known;
    }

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
