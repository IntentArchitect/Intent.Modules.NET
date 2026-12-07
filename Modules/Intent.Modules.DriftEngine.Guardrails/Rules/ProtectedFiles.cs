#nullable enable
using System;
using System.Collections.Generic;
using Intent.Modules.Common.DriftEngine;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Protected Files (guardrails catalog, generic rule types): the files a rule element covers, by its folder and Filter and
    /// whatever the Drift Scope says (plan decision 3), may change only as its Protection allows since the base: Unchanged, not
    /// at all; Existing files frozen, only by new files (an applied migration is never edited); No delete, by anything but
    /// deleting or moving a file away. A change rule: without a base it doesn't run. A pending Software Factory change isn't
    /// on disk, so it never counts. A person accepting a change is a decision, recorded in the rule's decision list with who
    /// and when, which stays (user, 2026-12-07).
    /// </summary>
    public sealed class ProtectedFiles : IPolicyRule
    {
        public const string RuleTypeName = "Protected Files";

        public const string Unchanged = "Unchanged";

        public const string ExistingFilesFrozen = "Existing files frozen";

        public const string NoDelete = "No delete";

        public string Id => "guardrails/protectedFiles";

        public string RuleType => RuleTypeName;

        public bool IsFileRule => true;

        public bool NeedsBase(PolicyRuleElement rule) => true;

        public bool AcceptedByDecision => true;

        public string? Guidance(PolicyRuleElement rule) => (rule.Setting("Protection") ?? Unchanged) switch
        {
            Unchanged => "Don't add, change, rename or delete these files.",
            ExistingFilesFrozen => "Don't change, rename or delete files that exist on the default branch; add new files instead.",
            NoDelete => "Don't delete these files or move them out.",
            _ => null
        };

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var protection = rule.Setting("Protection") ?? Unchanged;
            if (protection is not (Unchanged or ExistingFilesFrozen or NoDelete))
            {
                throw new ArgumentException($"its Protection `{protection}` is none of {Unchanged}, {ExistingFilesFrozen} or {NoDelete}");
            }

            var changeBase = context.Base!;
            var at = $"`{changeBase.Ref}`";
            var violations = new List<RuleViolation>();
            foreach (var change in changeBase.Changes)
            {
                var covered = rule.Covers(change.Path);
                var fromCovered = change.From is not null && rule.Covers(change.From);
                // The message, for whoever fixes it; and what the person did, which a decision accepting it records as a log of
                // decisions reads, with no branch or base, which only say how the run found it.
                (string Message, string Did)? broken = (protection, change.Kind) switch
                {
                    (Unchanged, "renamed") when covered || fromCovered => ($"`{change.From}` is protected and must stay as it is at {at}, but it was renamed to `{change.Path}`: rename it back.", $"Renamed the protected file `{change.From}` to `{change.Path}`."),
                    (Unchanged, "added") when covered => ($"`{change.Path}` was added since {at}, and the files here are protected and must stay as they are: remove it.", $"Added `{change.Path}` where files are protected."),
                    (Unchanged, "deleted") when covered => ($"`{change.Path}` is protected and must stay as it is at {at}, but it was deleted: restore it.", $"Deleted the protected file `{change.Path}`."),
                    (Unchanged, _) when covered => ($"`{change.Path}` is protected and must stay as it is at {at}, but it was modified: revert the change.", $"Changed the protected file `{change.Path}`."),
                    (ExistingFilesFrozen, "modified") when covered => ($"`{change.Path}` existed at {at} and is frozen, but it was modified: revert it, and make the change in a new file instead.", $"Changed `{change.Path}`, which is frozen."),
                    (ExistingFilesFrozen, "deleted") when covered => ($"`{change.Path}` existed at {at} and is frozen, but it was deleted: restore it.", $"Deleted `{change.Path}`, which is frozen."),
                    (ExistingFilesFrozen, "renamed") when fromCovered => ($"`{change.From}` existed at {at} and is frozen, but it was renamed to `{change.Path}`: rename it back.", $"Renamed `{change.From}`, which is frozen, to `{change.Path}`."),
                    (NoDelete, "deleted") when covered => ($"`{change.Path}` was deleted since {at}, and files here may not be deleted: restore it.", $"Deleted `{change.Path}`, where files may not be deleted."),
                    (NoDelete, "renamed") when fromCovered && !covered => ($"`{change.From}` was moved out to `{change.Path}` since {at}, and files here may not be deleted: move it back.", $"Moved `{change.From}` out to `{change.Path}`, where files may not be deleted."),
                    _ => null
                };
                if (broken is { } found)
                {
                    // Reported where the protected file is, or was when it moved out of the rule's folder; keyed by the file it was.
                    var place = covered ? change.Path : change.From!;
                    violations.Add(new RuleViolation(new Span(place, 1), change.Kind == "renamed" && change.From is not null ? change.From : change.Path, found.Message)
                    {
                        Description = found.Did
                    });
                }
            }

            return violations;
        }
    }
}
