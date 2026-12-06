using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// Naming and Placement and Required Shape (guardrails plan, decision 32): the types a rule picks by name, base type or
/// attribute are named and placed as it says, or derive from and carry what it says, in every language.
/// </summary>
public class TypeRulesTests
{
    private static string Naming(IReadOnlyDictionary<string, string> settings) => Rule("naming", "Naming and Placement", "Naming", settings);

    private static string Shape(IReadOnlyDictionary<string, string> settings) => Rule("shape", "Required Shape", "Shape", settings);

    private static IReadOnlyList<string> Messages(Common.DriftEngine.RunResult result, string rule) =>
        result.Of(rule).Select(x => x.Message[..x.Message.IndexOf(" Rule:", StringComparison.Ordinal)]).ToList();

    [Fact]
    public void Types_deriving_from_a_base_must_be_named_like_its_pattern()
    {
        var result = Run(Naming(new Dictionary<string, string> { ["Types Deriving From"] = "IRequestHandler<,>", ["Must Be Named"] = "*Handler" }),
            ("src/App/PlaceOrderHandler.cs", "using MediatR;\n\nnamespace App;\n\npublic class PlaceOrderHandler : IRequestHandler<PlaceOrder, int> { }\n"),
            ("src/App/CancelOrderProcessor.cs", "namespace App;\n\npublic class CancelOrderProcessor : MediatR.IRequestHandler<CancelOrder> { }\n"));

        Messages(result, "guardrails/namingAndPlacement").ShouldBe(
            ["`CancelOrderProcessor` derives from `IRequestHandler`, so its name must be like `*Handler`: rename it."]);
    }

    [Fact]
    public void Types_named_like_a_pattern_must_live_under_its_folders()
    {
        var result = Run(Folder("src", Naming(new Dictionary<string, string> { ["Types Named"] = "*Controller", ["Must Live Under"] = "Shop.Api/**" })),
            ("src/Shop.Api/OrdersController.cs", "namespace Shop.Api;\n\npublic class OrdersController { }\n"),
            ("src/Shop.Application/BasketController.cs", "namespace Shop.Application;\n\npublic class BasketController { }\n"));

        Messages(result, "guardrails/namingAndPlacement").ShouldBe(
            ["`BasketController` is named like `*Controller`, so it must live under `Shop.Api/**` in `src`, but it is in `src/Shop.Application/BasketController.cs`: move it."]);
    }

    [Fact]
    public void Java_annotations_and_Python_bases_pick_types_too()
    {
        var result = Run(string.Join(", ",
                Naming(new Dictionary<string, string> { ["Types Carrying"] = "RestController", ["Must Be Named"] = "*Controller" }),
                Rule("dtos", "Naming and Placement", "DTOs", new Dictionary<string, string> { ["Types Deriving From"] = "BaseModel", ["Must Be Named"] = "*Dto" })),
            ("src/java/Orders.java", "package shop;\n\nimport org.springframework.web.bind.annotation.RestController;\n\n@RestController\npublic class Orders { }\n"),
            ("src/api/models.py", "from pydantic import BaseModel\n\n\nclass Order(BaseModel):\n    id: int\n\n\nclass OrderDto(BaseModel):\n    id: int\n"));

        Messages(result, "guardrails/namingAndPlacement").ShouldBe(
        [
            "`Order` derives from `BaseModel`, so its name must be like `*Dto`: rename it.",
            "`Orders` carries `RestController`, so its name must be like `*Controller`: rename it."
        ], ignoreOrder: true);
    }

    [Fact]
    public void A_rule_that_picks_no_types_says_so()
    {
        var result = Run(Naming(new Dictionary<string, string> { ["Must Be Named"] = "*Handler" }), ("src/App/A.cs", "namespace App;\n\npublic class A { }\n"));

        result.Findings.ShouldContain(x => x.Rule == "config/ruleInvalid" && x.Message.Contains("it picks no types"));
    }

    [Fact]
    public void Picked_types_must_derive_from_its_bases_through_their_own()
    {
        var result = Run(Folder("src/Shop.Domain/Entities", Shape(new Dictionary<string, string> { ["Types Named"] = "*", ["Must Derive From"] = "Entity" })),
            ("src/Shop.Domain/SeedWork/Entity.cs", "namespace Shop.Domain.SeedWork;\n\npublic abstract class Entity { }\n\npublic abstract class AggregateRoot : Entity { }\n"),
            ("src/Shop.Domain/Entities/Order.cs", "using Shop.Domain.SeedWork;\n\nnamespace Shop.Domain.Entities;\n\npublic class Order : AggregateRoot { }\n"),
            ("src/Shop.Domain/Entities/Customer.cs", "namespace Shop.Domain.Entities;\n\npublic class Customer { }\n"));

        Messages(result, "guardrails/requiredShape").ShouldBe(
            ["`Customer` is named like `*`, so it must derive from `Entity`, but it doesn't: derive it from `Entity`."]);
    }

    [Fact]
    public void Picked_types_must_carry_its_attributes_and_decorators()
    {
        var result = Run(string.Join(", ",
                Shape(new Dictionary<string, string> { ["Types Deriving From"] = "ControllerBase", ["Must Carry"] = "ApiController" }),
                Rule("components", "Required Shape", "Components", new Dictionary<string, string> { ["Types Named"] = "*Component", ["Must Carry"] = "Component" })),
            ("src/Shop.Api/OrdersController.cs", "using Microsoft.AspNetCore.Mvc;\n\nnamespace Shop.Api;\n\n[ApiController]\npublic class OrdersController : ControllerBase { }\n"),
            ("src/Shop.Api/BasketController.cs", "using Microsoft.AspNetCore.Mvc;\n\nnamespace Shop.Api;\n\npublic class BasketController : ControllerBase { }\n"),
            ("src/web/order.component.ts", "import { Component } from '@angular/core';\n\n@Component({ selector: 'app-order', template: '' })\nexport class OrderComponent { }\n\nexport class BasketComponent { }\n"));

        Messages(result, "guardrails/requiredShape").ShouldBe(
        [
            "`BasketController` derives from `ControllerBase`, so it must carry `ApiController`, but it doesn't: add it.",
            "`BasketComponent` is named like `*Component`, so it must carry `Component`, but it doesn't: add it."
        ], ignoreOrder: true);
    }
}
