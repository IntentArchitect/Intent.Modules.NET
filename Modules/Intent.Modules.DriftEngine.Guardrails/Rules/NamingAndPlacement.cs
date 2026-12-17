#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Naming and Placement (guardrails plan, decision 32): the types it picks (<see cref="TypePick"/>) are named like
    /// <c>Must Be Named</c> and live under <c>Must Live Under</c>, globs relative to the rule's folder. Both, or either. Placed on
    /// the Root Folder with <c>Must Live Under</c> it keeps a kind of type to one place (<c>*Controller</c> only in the API
    /// project); with <c>Must Be Named</c> it names a kind by what it derives from (every <c>IRequestHandler</c> is a <c>*Handler</c>).
    /// </summary>
    public sealed class NamingAndPlacement : IPolicyRule
    {
        public const string RuleTypeName = "Naming and Placement";

        public string Id => "guardrails/namingAndPlacement";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.ModelFidelity;

        public string? Guidance(PolicyRuleElement rule)
        {
            var pick = TypePick.Of(rule);
            var name = rule.Setting("Must Be Named");
            var places = rule.Lines("Must Live Under");
            if (!pick.PicksAny || name is null && places.Count == 0)
            {
                return null;
            }

            var musts = new List<string>();
            if (name is not null)
            {
                musts.Add($"are named like `{name}`");
            }

            if (places.Count > 0)
            {
                musts.Add($"live under {Prose.List(Prose.Quoted(places), "or")}");
            }

            return $"{pick.Describe(rule)} {Prose.List(musts)}.";
        }

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var pick = TypePick.Of(rule);
            if (!pick.PicksAny)
            {
                throw new ArgumentException("it picks no types. Say which in its Types Named, Types Deriving From or Types Carrying");
            }

            var name = rule.Setting("Must Be Named");
            var places = rule.Lines("Must Live Under");
            if (name is null && places.Count == 0)
            {
                throw new ArgumentException("it requires nothing. Say what the types must be named in its Must Be Named, or where they must live in its Must Live Under");
            }

            var pattern = name is null ? null : TypePick.Wildcard(name);
            var violations = new List<RuleViolation>();
            foreach (var type in pick.In(context.Code, rule.Files.ToHashSet(StringComparer.Ordinal)))
            {
                var subject = pick.Subject(context.Code, type);
                if (pattern is not null && !pattern.IsMatch(type.Name))
                {
                    violations.Add(new RuleViolation(type.At, $"{type.Name} name",
                        $"{subject} must be named like `{name}`: rename it."));
                }

                if (places.Count > 0 && !TypePick.Under(rule, type.At.File, places))
                {
                    violations.Add(new RuleViolation(type.At, $"{type.Name} place",
                        $"{subject} must live under {Prose.List(Prose.Quoted(places), "or")}{(rule.Folder.Length == 0 ? "" : $" in `{rule.Folder}`")}, but it is in `{type.At.File}`: move it."));
                }
            }

            return violations;
        }
    }
}
