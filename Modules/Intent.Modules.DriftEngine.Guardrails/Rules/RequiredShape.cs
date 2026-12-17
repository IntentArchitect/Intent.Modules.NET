#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Required Shape (guardrails plan, decision 32): the types it picks (<see cref="TypePick"/>) derive from or implement every
    /// type in <c>Must Derive From</c>, directly or through their bases, and carry every attribute, annotation or decorator in
    /// <c>Must Carry</c>: every entity derives from <c>Entity</c>, every controller carries <c>ApiController</c>.
    /// </summary>
    public sealed class RequiredShape : IPolicyRule
    {
        public const string RuleTypeName = "Required Shape";

        public string Id => "guardrails/requiredShape";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.ModelFidelity;

        public string? Guidance(PolicyRuleElement rule)
        {
            var pick = TypePick.Of(rule);
            var bases = rule.Lines("Must Derive From");
            var carries = rule.Lines("Must Carry");
            if (!pick.PicksAny || bases.Count + carries.Count == 0)
            {
                return null;
            }

            var musts = new List<string>();
            if (bases.Count > 0)
            {
                musts.Add($"derive from {Prose.List(Prose.Quoted(bases))}");
            }

            if (carries.Count > 0)
            {
                musts.Add($"carry {Prose.List(Prose.Quoted(carries))}");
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

            var bases = rule.Lines("Must Derive From");
            var carries = rule.Lines("Must Carry");
            if (bases.Count + carries.Count == 0)
            {
                throw new ArgumentException("it requires nothing. Say what the types must derive from in its Must Derive From, or carry in its Must Carry");
            }

            var violations = new List<RuleViolation>();
            foreach (var type in pick.In(context.Code, rule.Files.ToHashSet(StringComparer.Ordinal)))
            {
                var subject = pick.Subject(context.Code, type);
                foreach (var missing in bases.Where(x => !TypePick.DerivesFrom(context.Code, type, [x])))
                {
                    violations.Add(new RuleViolation(type.At, $"{type.Name} derives {missing}",
                        $"{subject} must derive from `{missing}`, but it doesn't: derive it from `{missing}`."));
                }

                foreach (var missing in carries.Where(x => !TypePick.Carries(type, [x])))
                {
                    violations.Add(new RuleViolation(type.At, $"{type.Name} carries {missing}",
                        $"{subject} must carry `{missing}`, but it doesn't: add it."));
                }
            }

            return violations;
        }
    }
}
