using System.Collections.Generic;
using Intent.Engine;
using Intent.Modules.Common;
using Intent.Modules.Common.DriftEngine.Api;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.Plugins;
using Intent.Modules.DriftEngine.Guardrails.Rules;
using Intent.Plugins.FactoryExtensions;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.FactoryExtension", Version = "1.0")]

namespace Intent.Modules.DriftEngine.Guardrails.FactoryExtensions
{
    /// <summary>
    /// The guardrails' policy rule types, added to the drift engine through its public API only (guardrails plan, decision 10):
    /// each is an element type on the Codebase Structure designer, run by the engine once per element.
    /// </summary>
    [IntentManaged(Mode.Merge)]
    public class GuardrailsDriftExtension : DriftEngineExtensionBase
    {
        public override string Id => "Intent.DriftEngine.Guardrails.GuardrailsDriftExtension";

        [IntentManaged(Mode.Ignore)]
        public override int Order => 0;

        [IntentManaged(Mode.Ignore)]
        public override IEnumerable<IPolicyRule> PolicyRules =>
        [
            new AggregateBoundaries(),
            new BannedApi(),
            new ContractCompatibility(),
            new DependencyRestriction(),
            new EndpointSecurity(),
            new Layers(),
            new NamingAndPlacement(),
            new NewPackages(),
            new NoPlaceholders(),
            new NoSwallowedExceptions(),
            new ProtectedFiles(),
            new ReadOnlyQueries(),
            new RequiredShape(),
            new Slices(),
            new SuppressionsNeedAReason()
        ];

        /// <summary>The order the Drift tab shows the rule types' Themes in (<see cref="Themes.Order"/>).</summary>
        [IntentManaged(Mode.Ignore)]
        public override IEnumerable<string> ThemeOrder => Themes.Order;

        /// <summary>
        /// <c>Layered</c> where the Codebase Structure has Layer elements, else <c>Vertical Slice</c> where it has Slices
        /// elements; null for neither.
        /// </summary>
        [IntentManaged(Mode.Ignore)]
        public override string ArchitectureStyle(IReadOnlySet<string> ruleTypes) =>
            ruleTypes.Contains(Layers.RuleTypeName) ? "Layered"
            : ruleTypes.Contains(Slices.RuleTypeName) ? "Vertical Slice"
            : null;
    }
}
