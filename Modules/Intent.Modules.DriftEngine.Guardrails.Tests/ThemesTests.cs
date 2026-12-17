using Intent.Modules.DriftEngine.Guardrails.FactoryExtensions;
using Intent.Modules.DriftEngine.Guardrails.Rules;
using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// The Themes the Drift tab groups the guardrails' rule types under, the order it shows them in, and the architecture style
/// the rule elements show.
/// </summary>
public class ThemesTests
{
    public static TheoryData<string, string> RuleTypes => new()
    {
        { "Layer", "Boundaries" },
        { "Slices", "Boundaries" },
        { "Dependency Restriction", "Boundaries" },
        { "Aggregate Boundaries", "Boundaries" },
        { "Naming and Placement", "Model fidelity" },
        { "Required Shape", "Model fidelity" },
        { "Contract Compatibility", "Contracts and security" },
        { "Endpoint Security", "Contracts and security" },
        { "Read-Only Queries", "Contracts and security" },
        { "New Packages", "Dependencies and build" },
        { "Protected Files", "Dependencies and build" },
        { "Banned API", "Code hygiene" },
        { "No Placeholders", "Code hygiene" },
        { "No Swallowed Exceptions", "Code hygiene" },
        { "Suppressions Need a Reason", "Code hygiene" }
    };

    [Theory(DisplayName = "Each guardrails rule type carries its Theme")]
    [MemberData(nameof(RuleTypes))]
    public void Each_rule_type_carries_its_Theme(string ruleType, string theme)
    {
        new GuardrailsDriftExtension().PolicyRules.Single(x => x.RuleType == ruleType).Theme.ShouldBe(theme);
    }

    [Fact]
    public void Every_rule_type_has_a_Theme_of_the_order_and_the_order_is_the_tabs()
    {
        var extension = new GuardrailsDriftExtension();
        extension.PolicyRules.Select(x => x.RuleType).ShouldBe(RuleTypes.Select(x => x.Data.Item1), ignoreOrder: true);
        extension.ThemeOrder.ShouldBe(["Boundaries", "Model fidelity", "Contracts and security", "Dependencies and build", "Code hygiene"]);
        extension.PolicyRules.ShouldAllBe(x => Themes.Order.Contains(x.Theme));
        // The engine's own Must Be Modelled asks the same question as Model fidelity, so the two group together.
        Themes.ModelFidelity.ShouldBe(Common.DriftEngine.DriftEngine.MustBeModelledTheme);
    }

    [Fact(DisplayName = "The architecture style is Layered with Layer rules and Vertical Slice with Slices rules")]
    public void The_architecture_style_is_Layered_with_Layer_rules_and_Vertical_Slice_with_Slices_rules()
    {
        var extension = new GuardrailsDriftExtension();
        extension.ArchitectureStyle(new HashSet<string> { "Layer", "Banned API" }).ShouldBe("Layered");
        extension.ArchitectureStyle(new HashSet<string> { "Slices" }).ShouldBe("Vertical Slice");
        extension.ArchitectureStyle(new HashSet<string> { "Banned API" }).ShouldBeNull();

        var result = Run(Folder("src/Ordering.Domain", Rule("domain-layer", "Layer", "Domain", new Dictionary<string, string>())),
            ("src/Ordering.Domain/Order.cs", "namespace eShop.Ordering.Domain;\n\npublic class Order { }\n"));
        result.ArchitectureStyle.ShouldBe("Layered");
    }

    [Fact(DisplayName = "A run gives each rule element the Theme of its type, its Reason and its element")]
    public void A_run_gives_each_rule_element_the_Theme_of_its_type_its_Reason_and_its_element()
    {
        var result = Run(Rule("no-now", "Banned API", "No DateTime.Now", new Dictionary<string, string>
            {
                ["APIs"] = "System.DateTime.Now",
                ["Reason"] = "Use TimeProvider"
            }),
            ("src/Clock.cs", "namespace Shop;\n\npublic class Clock { }\n"));
        var rule = result.Rules.Single(x => x.Id == "no-now");
        (rule.Name, rule.RuleType, rule.Theme, rule.Reason).ShouldBe(("No DateTime.Now", "Banned API", "Code hygiene", "Use TimeProvider"));
        rule.Element.ShouldNotBeNull().Id.ShouldBe("no-now");
    }
}
