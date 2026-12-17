#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Slices (guardrails plan, decision 33): placed on the folder of a vertical slice architecture's features, each folder
    /// directly under it is a slice, and a slice's code may use only its own code and code in no slice (shared code outside the
    /// slices, libraries). Strict: one slice using another's request types is a violation too. A feature folder added later is
    /// a slice with nothing to set up. Uses are read as a Layer's are (<see cref="CodeUses"/>): imports, qualified names and
    /// project references, in every language. A file directly in the rule's folder is in no slice.
    /// </summary>
    public sealed class Slices : IPolicyRule
    {
        public const string RuleTypeName = "Slices";

        public string Id => "guardrails/slices";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.Boundaries;

        public string Guidance(PolicyRuleElement rule) =>
            "Each folder here is a slice, whose code may use only its own code and code in no slice: put what slices share outside them.";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var code = context.Code;
            string? SliceOf(string path)
            {
                if (!rule.Covers(path))
                {
                    return null;
                }

                var relative = rule.Folder.Length == 0 ? path : path[(rule.Folder.Length + 1)..];
                var slash = relative.IndexOf('/');
                return slash < 0 ? null : relative[..slash];
            }

            var bySlice = rule.Files.Select(x => (File: x, Slice: SliceOf(x))).Where(x => x.Slice is not null)
                .GroupBy(x => x.Slice!, StringComparer.Ordinal)
                .ToDictionary(x => x.Key, x => x.Select(y => y.File).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
            if (bySlice.Count == 0)
            {
                throw new ArgumentException(
                    $"it has no slices: no folder under `{(rule.Folder.Length == 0 ? "the output folder" : rule.Folder)}` holds code the Drift Scope reads. Put it on the folder whose folders are the slices, such as `Features`");
            }

            var violations = new List<RuleViolation>();
            foreach (var (slice, files) in bySlice.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                // The slice a use of these files breaks: none where some are this slice's own, or none is in a slice.
                string? Breaks(IReadOnlyList<string> reached)
                {
                    var slices = reached.Select(SliceOf).OfType<string>().Distinct(StringComparer.Ordinal).ToList();
                    return slices.Count == 0 || slices.Contains(slice, StringComparer.Ordinal) ? null : slices.OrderBy(x => x, StringComparer.Ordinal).First();
                }

                var packageFiles = code.Dependencies.Keys.Where(x => SliceOf(x) == slice);
                violations.AddRange(CodeUses.Of(code, files, packageFiles, Breaks).Select(x => new RuleViolation(x.At, $"{x.Other} {x.Target}",
                    $"{x.Written} in the `{slice}` slice uses the `{x.Other}` slice's code, and a slice may use only its own code and code in no slice: move what both need out of the slices, into shared code.")));
            }

            return violations;
        }
    }
}
