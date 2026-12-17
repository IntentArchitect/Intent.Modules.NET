#nullable enable
using System.Collections.Generic;
using System.Linq;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Interactions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Read-Only Queries: a Query of the Services model never creates, changes or deletes an entity of the Domain model, in its
    /// handler or anything that handler calls, as the engine reads what code does to an entity for the Entity Action links
    /// (<see cref="EntityActions.WritesOf"/>): a <c>new</c> or an add, a delete or remove, an update or save, or a load then a
    /// change. A save alone is no write. A query whose code isn't located says nothing; the claims report that.
    /// </summary>
    public sealed class ReadOnlyQueries : IPolicyRule
    {
        public const string RuleTypeName = "Read-Only Queries";

        public string Id => "guardrails/readOnlyQueries";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.ContractsAndSecurity;

        public string Guidance(PolicyRuleElement rule) =>
            "Queries only read: a query's handler never creates, changes or deletes an entity; do that in a command.";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            foreach (var query in context.Elements(ContractCompatibility.ServicesDesigner).Where(x => x.SpecializationType == "Query"))
            {
                foreach (var write in EntityActions.WritesOf(context, ContractCompatibility.ServicesDesigner, query) ?? [])
                {
                    yield return new RuleViolation(write.At, $"{query.Name} {write.Action} {write.Entity.Name}",
                        $"`{query.Name}` is a query, but its code {write.Action} `{write.Entity.Name}` here: a query only reads, so move the change into a command.");
                }
            }
        }
    }
}
