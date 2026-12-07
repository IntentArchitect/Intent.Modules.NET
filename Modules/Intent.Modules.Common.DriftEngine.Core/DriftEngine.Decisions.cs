using System.Text;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// Decisions: each rule element's committed list of what its rule found that a person accepted (a package not on the
/// allowlist, a new package, a change that breaks a contract), with who accepted it and when
/// (<see cref="IPolicyRule.AcceptedByDecision"/>). The rule doesn't report what a decision matches. A run only reads the
/// lists: a decision stays as the record of what was decided, though what it accepted is long merged, and each finding gives
/// the line that would hold it.
/// </summary>
public sealed partial class DriftEngine
{
    /// <summary>A rule element's decision list: its file's name, and its decisions in the list's order.</summary>
    private sealed record DecisionFile(string FileName, RuleElement Rule, IReadOnlyList<Decision> Decisions);

    private string? _decidedBy;

    /// <summary>
    /// The lists, by their rule element's id. A list that can't be read, or could be either of two rules', is a configuration
    /// error; while a rule's list can't be read, the rule reports everything it finds. A list no rule element's id names is
    /// a removed rule's record, and is left alone.
    /// </summary>
    private Dictionary<string, DecisionFile> DecisionLists(List<Finding> findings)
    {
        var lists = new Dictionary<string, DecisionFile>(StringComparer.Ordinal);
        foreach (var (fileName, text) in _input.Decisions.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            var path = $"{_input.DecisionsFolder}/{fileName}";
            var shortId = KnownViolationList.ShortIdOf(fileName);
            var rules = shortId is null ? [] : _rules.Rules.Where(x => KnownViolationList.ShortId(x.Id) == shortId).ToList();
            if (rules.Count == 0)
            {
                continue;
            }

            if (rules.Count > 1)
            {
                findings.Add(Config("config/decisions",
                    $"The decision list `{path}` could be the list of {string.Join(" or ", rules.Select(x => x.Label))}, whose ids start alike. Move its decisions to a list named with more of its rule's id."));
                continue;
            }

            var rule = rules[0];
            if (lists.TryGetValue(rule.Id, out var first))
            {
                findings.Add(Config("config/decisions",
                    $"The decision lists `{_input.DecisionsFolder}/{first.FileName}` and `{path}` are both the {rule.Label} rule's. Move this one's decisions to the first, and delete it.", rule.Id));
                continue;
            }

            try
            {
                lists[rule.Id] = new DecisionFile(fileName, rule, DecisionList.Read(text));
            }
            catch (FormatException e)
            {
                findings.Add(Config("config/decisions",
                    $"The decision list `{path}` of the {rule.Label} rule can't be read: {e.Message}. Correct it; until then the rule reports everything it finds.", rule.Id));
            }
        }

        return lists;
    }

    /// <summary>
    /// The candidates a decision accepted, each rule element's against its own list: a decision accepts what its rule found in
    /// its file by its key, wherever in the file and however often, as a person accepts a package or a change, not a line.
    /// </summary>
    private HashSet<Candidate> MatchDecisions(IReadOnlyList<Candidate> candidates, Dictionary<string, DecisionFile> lists, List<Finding> findings)
    {
        var decided = new HashSet<Candidate>(ReferenceEqualityComparer.Instance);
        if (lists.Count == 0)
        {
            return decided;
        }

        foreach (var candidate in candidates.Where(x => x.Decides))
        {
            if (lists.TryGetValue(candidate.Deciding.Id, out var list) &&
                list.Decisions.Any(x => x.Rule == candidate.Violation.Rule && x.File == candidate.Violation.File && x.Key == candidate.Violation.Key))
            {
                decided.Add(candidate);
            }
        }

        // The report holds only drift, so what the lists accepted goes to the log.
        findings.Add(new Finding("optin/decisions", ScopeArea, "Code", "info",
            $"Decisions: {decided.Count} {(decided.Count == 1 ? "finding" : "findings")} accepted by {lists.Values.Sum(x => x.Decisions.Count)} decisions in {lists.Count} {(lists.Count == 1 ? "list" : "lists")}.",
            Root));
        return decided;
    }

    /// <summary>The decision that would accept a candidate: saying what happened, by the user the run is for, today.</summary>
    private Decision DecisionOf(Candidate candidate) =>
        new(candidate.Violation.Rule, candidate.Violation.File, candidate.Violation.Key, candidate.Description ?? candidate.Code.Message, DecidedBy,
            (_input.Today ?? DateOnly.FromDateTime(DateTime.Now)).ToString("yyyy-MM-dd"));

    /// <summary>The host's say, else the git user the output folder's repository names, else the operating system's.</summary>
    private string DecidedBy => _decidedBy ??= _input.DecidedBy
        ?? (Git.Run(_input.OutputFolder, _input.CancellationToken, "config", "user.name") is { Ok: true } git && Encoding.UTF8.GetString(git.Output).Trim() is { Length: > 0 } name
            ? name
            : Environment.UserName);
}
