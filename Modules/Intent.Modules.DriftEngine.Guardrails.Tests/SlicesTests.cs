using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// Slices (guardrails plan, decision 33): each folder under the rule's folder is a vertical slice, which may use only its own
/// code and code in no slice, through imports, qualified names and project references, in every language.
/// </summary>
public class SlicesTests
{
    private const string RuleId = "guardrails/slices";

    private static string On(string folder) => Folder(folder, Rule("slices", "Slices", "Feature slices", new Dictionary<string, string>()));

    [Fact]
    public void A_slice_using_another_slices_code_is_a_finding_and_shared_code_outside_the_slices_is_free()
    {
        var result = Run(On("src/Features"),
            ("src/Features/Orders/PlaceOrder.cs", "namespace Shop.Features.Orders;\n\npublic class PlaceOrder { }\n"),
            ("src/Features/Basket/AddItem.cs", """
                using Shop.Shared;
                using Shop.Features.Orders;

                namespace Shop.Features.Basket;

                public class AddItem
                {
                    public Clock Clock { get; } = new();

                    public PlaceOrder? Order { get; set; }
                }
                """),
            ("src/Features/Basket/Checkout.cs", "namespace Shop.Features.Basket;\n\npublic class Checkout\n{\n    public Shop.Features.Orders.PlaceOrder? Order { get; set; }\n}\n"),
            ("src/Shared/Clock.cs", "namespace Shop.Shared;\n\npublic class Clock { }\n"));

        var findings = result.Of(RuleId);
        findings.Select(x => $"{x.Subject.File}:{x.Subject.Line}").ShouldBe(["src/Features/Basket/AddItem.cs:2", "src/Features/Basket/Checkout.cs:5"]);
        findings[0].Message.ShouldStartWith(
            "`using Shop.Features.Orders;` in the `Basket` slice uses the `Orders` slice's code, and a slice may use only its own code and code in no slice: move what both need out of the slices, into shared code.");
        result.Findings.ShouldNotContain(x => x.Rule == "config/ruleInvalid");
    }

    [Fact]
    public void A_TypeScript_slice_importing_another_slices_module_is_a_finding()
    {
        var result = Run(On("src/features"),
            ("src/features/orders/place.ts", "export function place(): number { return 1; }\n"),
            ("src/features/basket/add.ts", "import { place } from '../orders/place';\nimport { now } from '../../shared/clock';\n\nexport const added = place() + now();\n"),
            ("src/shared/clock.ts", "export function now(): number { return 0; }\n"));

        result.Of(RuleId).Select(x => $"{x.Subject.File}:{x.Subject.Line}").ShouldBe(["src/features/basket/add.ts:1"]);
    }

    [Fact]
    public void A_Java_slice_importing_or_naming_another_slices_class_is_a_finding_and_shared_code_is_free()
    {
        var result = Run(On("src/main/java/com/shop/features"),
            ("src/main/java/com/shop/features/orders/PlaceOrder.java", "package com.shop.features.orders;\n\npublic class PlaceOrder {\n}\n"),
            ("src/main/java/com/shop/features/basket/AddItem.java", """
                package com.shop.features.basket;

                import com.shop.features.orders.PlaceOrder;
                import com.shop.shared.Clock;

                public class AddItem {
                    private final Clock clock = new Clock();

                    private PlaceOrder order;
                }
                """),
            ("src/main/java/com/shop/features/basket/Checkout.java",
                "package com.shop.features.basket;\n\npublic class Checkout {\n    private com.shop.features.orders.PlaceOrder order;\n}\n"),
            ("src/main/java/com/shop/shared/Clock.java", "package com.shop.shared;\n\npublic class Clock {\n}\n"));

        var findings = result.Of(RuleId);
        findings.Select(x => $"{x.Subject.File}:{x.Subject.Line}").ShouldBe(
            ["src/main/java/com/shop/features/basket/AddItem.java:3", "src/main/java/com/shop/features/basket/Checkout.java:4"]);
        findings[0].Message.ShouldStartWith("`import com.shop.features.orders.PlaceOrder;` in the `basket` slice uses the `orders` slice's code");
    }

    [Fact]
    public void A_rule_with_no_folders_of_code_under_it_has_no_slices()
    {
        var result = Run(On("src/Features"), ("src/Features/Readme.cs", "namespace Shop.Features;\n\npublic class Readme { }\n"));

        result.Findings.ShouldContain(x => x.Rule == "config/ruleInvalid" && x.Message.Contains("it has no slices"));
    }
}
