using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// Approvals: the entries of each rule element's Suppression File for what its rule found that a person accepted (a package
/// not on the allowlist, a new package, a change that breaks a contract; <see cref="IPolicyRule.AcceptedByApproval"/>). The
/// rule doesn't report what an approval matches. A run never removes one: it stays though what it accepted is long merged.
/// </summary>
public sealed partial class DriftEngine
{
    /// <summary>
    /// The candidates an approval accepted, each rule element's against its own file: an approval accepts what its rule found in
    /// its file by its key, wherever in the file and however often, as a person accepts a package or a change, not a line.
    /// </summary>
    private HashSet<Candidate> MatchApprovals(IReadOnlyList<Candidate> candidates, Dictionary<string, SuppressionList> lists, List<Finding> findings)
    {
        var approved = new HashSet<Candidate>(ReferenceEqualityComparer.Instance);
        var accepting = new HashSet<SuppressionEntry>(ReferenceEqualityComparer.Instance);
        foreach (var candidate in candidates.Where(x => x.Approves))
        {
            if (lists.TryGetValue(candidate.Deciding.Id, out var list) &&
                list.Entries.Where(x => x.Kind == SuppressionKind.Approval && x.Rule == candidate.Violation.Rule && x.File == candidate.Violation.File && x.Key == candidate.Violation.Key)
                    .ToList() is { Count: > 0 } accepts)
            {
                approved.Add(candidate);
                accepting.UnionWith(accepts);
            }
        }

        // Every approval, with the line of its file it is recorded at and whether it accepted anything this run.
        foreach (var list in lists.Values)
        {
            foreach (var approval in list.Entries.Where(x => x.Kind == SuppressionKind.Approval))
            {
                _approvalEntries.Add(new ApprovalEntry(list.Rule.Id, list.FileName, approval.Line ?? 0, approval, accepting.Contains(approval)));
            }
        }

        // The report holds only drift, so what the approvals accepted goes to the log.
        if (_approvalEntries.Count > 0)
        {
            var files = _approvalEntries.Select(x => x.ListFile).Distinct(StringComparer.Ordinal).Count();
            findings.Add(new Finding("optin/approvals", ScopeArea, "Code", "info",
                $"Approvals: {approved.Count} {(approved.Count == 1 ? "finding" : "findings")} accepted by {_approvalEntries.Count} {(_approvalEntries.Count == 1 ? "approval" : "approvals")} in {files} {(files == 1 ? "Suppression File" : "Suppression Files")}.",
                Root));
        }

        return approved;
    }

    /// <summary>The approval that would accept a candidate, saying what happened; the host's Decision Log records who and when.</summary>
    private static SuppressionEntry ApprovalOf(Candidate candidate) =>
        new(SuppressionKind.Approval, candidate.Violation.Rule, candidate.Violation.File, candidate.Violation.Key)
        {
            Description = candidate.Description ?? candidate.Code.Message
        };
}
