#nullable enable
using System.Collections.Generic;
using System.Linq;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Endpoint Security: every endpoint served from the rule's folder states its security in the Services model, marked
    /// <c>Secured</c> (with its roles or policy) or <c>Unsecured</c>, on itself or a folder, service or package above it. It
    /// reads the model, as Contract Compatibility does (guardrails plan, decision 25): the stacks hold each endpoint's security
    /// in the code to the model (ASP.NET Core, MVC, Minimal APIs, gRPC, Spring), an unmarked one's included, so what they can't
    /// catch is an endpoint marked nowhere whose code says nothing either, whose security nobody decided. An endpoint is served
    /// from the folder where its claims read its code.
    /// </summary>
    public sealed class EndpointSecurity : IPolicyRule
    {
        public const string RuleTypeName = "Endpoint Security";

        private const string Secured = "Secured";

        private const string Unsecured = "Unsecured";

        private const string HttpSettings = "Http Settings";

        public string Id => "guardrails/endpointSecurity";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.ContractsAndSecurity;

        public string Guidance(PolicyRuleElement rule) =>
            "Mark every endpoint served from here Secured or Unsecured in the Services model, on itself or a folder or service above it. Ask the user before marking one Unsecured.";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var model = context.ModelOf(ContractCompatibility.ServicesDesigner);
            var served = ContractCompatibility.Served(context, rule);
            foreach (var endpoint in model.All.Where(x => x.Has(HttpSettings) && served.Contains(x.Id)))
            {
                if (endpoint.AndAncestors.Any(x => x.Has(Secured) || x.Has(Unsecured)))
                {
                    continue;
                }

                yield return RuleViolation.Of(ContractCompatibility.ServicesDesigner, endpoint.Id, endpoint.Name, "no security",
                    $"{ContractCompatibility.LabelOf(model, endpoint)} ({endpoint.Name}) states no security: mark it, or a folder or service above it, Secured with its roles or policy, or Unsecured if anyone may call it.");
            }
        }
    }
}
