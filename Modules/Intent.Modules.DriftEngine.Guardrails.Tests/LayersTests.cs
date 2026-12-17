using Intent.Modules.DriftEngine.Guardrails.Tests.Harness;
using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// Layer (guardrails plan, decision 24): a Layer is placed on the folder or project holding its code, and its code may use its
/// own Layer, the Layers it May Depend On and code under no Layer, through imports, qualified names and project references,
/// in every language.
/// </summary>
public class LayersTests
{
    private const string Rule = "guardrails/layer";

    private const string Order = """
        namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

        public class Order
        {
            public int Id { get; private set; }
        }
        """;

    private const string OrderingContext = """
        using eShop.Ordering.Domain.AggregatesModel.OrderAggregate;
        using Microsoft.EntityFrameworkCore;

        namespace eShop.Ordering.Infrastructure;

        public class OrderingContext : DbContext
        {
            public DbSet<Order> Orders { get; set; }
        }
        """;

    /// <summary>Domain and Infrastructure Layers on their projects' folders, Infrastructure May Depend On Domain.</summary>
    private static readonly string Layers = Folder("src", $"{Layer("Ordering.Domain", "domain-layer", "Domain")}, {Layer("Ordering.Infrastructure", "infrastructure-layer", "Infrastructure")}");

    private static readonly string InfrastructureOnDomain = MayDependOn("infrastructure-layer", "domain-layer");

    [Fact]
    public void An_import_of_a_Layer_it_may_depend_on_or_of_a_library_passes()
    {
        var result = Run(Layers, InfrastructureOnDomain,
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", Order),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext));
        result.Of(Rule).ShouldBeEmpty();
        result.Findings.ShouldNotContain(x => x.Rule == "config/ruleInvalid");
        // A May Depend On is the Layer rule's to read, so the engine doesn't report it as a link nothing checks.
        result.Findings.ShouldNotContain(x => x.Rule == "engine/noVocabulary");
    }

    [Fact]
    public void An_import_of_a_Layer_it_may_not_depend_on_is_a_finding_at_the_import()
    {
        var result = Run(Layers, InfrastructureOnDomain,
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", "using eShop.Ordering.Infrastructure;\n\n" + Order),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext));
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        finding.Subject.File.ShouldBe("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs");
        finding.Subject.Line.ShouldBe(1);
        finding.Message.ShouldStartWith(
            "`using eShop.Ordering.Infrastructure;` uses the `Infrastructure` Layer's code, and the `Domain` Layer may not depend on `Infrastructure`: move the code that needs it into a Layer that may, or depend on an abstraction in a Layer this one may use. A May Depend On from `Domain` to `Infrastructure` changes the architecture, so ask before adding one. Rule: `Domain` on `src/Ordering.Domain`.");
    }

    [Fact(DisplayName = "A crossing names the Layer element that found it, its line of code, and the Layers it runs from and to")]
    public void A_crossing_names_its_Layer_its_line_of_code_and_the_Layers_it_runs_from_and_to()
    {
        var result = Run(Layers, InfrastructureOnDomain,
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", "using eShop.Ordering.Infrastructure;\n\n" + Order),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext));
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        finding.RuleId.ShouldBe("domain-layer");
        finding.CodeLine.ShouldBe("using eShop.Ordering.Infrastructure;");
        (finding.FromLayer, finding.ToLayer).ShouldBe(("domain-layer", "infrastructure-layer"));
    }

    [Fact(DisplayName = "Each Layer is an area of the code inside the Layer whose folder holds its own, and may use the Layers it May Depend On")]
    public void Each_Layer_is_an_area_inside_the_Layer_holding_its_folder_and_may_use_what_it_May_Depend_On()
    {
        var layers = $"{Layer("src", "app-layer", "Application")}, {Layers}";
        var result = Run(layers, InfrastructureOnDomain,
            ("src/Shared/Clock.cs", "namespace eShop.Shared;\n\npublic class Clock { }\n"),
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", Order),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext));
        result.Layers.Select(x => (x.Id, x.Name, x.Folder, x.ParentId, x.Role)).ShouldBe(
        [
            ("app-layer", "Application", "src", null, "Layer"),
            ("domain-layer", "Domain", "src/Ordering.Domain", "app-layer", "Layer"),
            ("infrastructure-layer", "Infrastructure", "src/Ordering.Infrastructure", "app-layer", "Layer")
        ], ignoreOrder: true);
        result.Layers.Single(x => x.Id == "infrastructure-layer").MayUse.ShouldBe(["domain-layer"]);
        result.Layers.Single(x => x.Id == "domain-layer").MayUse.ShouldBeEmpty();
    }

    [Fact]
    public void Every_import_form_reaching_another_Layer_is_named_and_one_within_the_Layer_never_is()
    {
        var result = Run(Layers, InfrastructureOnDomain,
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", """
                using static eShop.Ordering.Infrastructure.OrderingContext;
                using Context = eShop.Ordering.Infrastructure.OrderingContext;

                namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

                public class Order
                {
                    public int Id { get; private set; }
                }
                """),
            ("src/Ordering.Domain/GlobalUsings.cs", "global using eShop.Ordering.Domain.SeedWork;\nglobal using eShop.Ordering.Infrastructure;\n"),
            ("src/Ordering.Domain/SeedWork/Entity.cs", "namespace eShop.Ordering.Domain.SeedWork;\n\npublic abstract class Entity { }\n"),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext));
        result.Of(Rule).Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe(
        [
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", 1),
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", 2),
            ("src/Ordering.Domain/GlobalUsings.cs", 2)
        ]);
    }

    [Fact]
    public void A_file_is_the_deepest_Layers_so_a_Layer_inside_another_owns_its_own_files()
    {
        // Application sits inside the API project and may depend only on Domain; API may depend on Infrastructure too.
        var layers = Folder("src", $$"""
            {{Layer("Ordering.Domain", "domain-layer", "Domain")}},
            {{Layer("Ordering.Infrastructure", "infrastructure-layer", "Infrastructure")}},
            { "id": "folder-api", "type": "Folder", "name": "Ordering.API", "children": [
              {{LayerElement("api-layer", "API")}},
              {{Layer("Application", "application-layer", "Application")}} ] }
            """);
        var arrows = string.Join(", ", MayDependOn("api-layer", "infrastructure-layer"), MayDependOn("api-layer", "application-layer"),
            MayDependOn("application-layer", "domain-layer"), MayDependOn("infrastructure-layer", "domain-layer"));
        var result = Run(layers, arrows,
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", Order),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext),
            ("src/Ordering.API/Program.cs", "using eShop.Ordering.Infrastructure;\nusing eShop.Ordering.API.Application.Commands;\n\nnamespace eShop.Ordering.API;\n\npublic class Program { }\n"),
            ("src/Ordering.API/Application/Commands/CreateOrderCommandHandler.cs", """
                using eShop.Ordering.Domain.AggregatesModel.OrderAggregate;
                using eShop.Ordering.Infrastructure;

                namespace eShop.Ordering.API.Application.Commands;

                public class CreateOrderCommandHandler { }
                """));
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        (finding.Subject.File, finding.Subject.Line).ShouldBe(("src/Ordering.API/Application/Commands/CreateOrderCommandHandler.cs", 2));
        finding.Message.ShouldContain("the `Application` Layer may not depend on `Infrastructure`");
    }

    [Fact]
    public void A_name_written_qualified_by_another_Layers_namespace_is_a_finding_unless_an_import_of_it_answers()
    {
        var result = Run(Layers, InfrastructureOnDomain,
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", """
                namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

                public class Order
                {
                    public eShop.Ordering.Infrastructure.OrderingContext? Context { get; set; }
                }
                """),
            ("src/Ordering.Domain/AggregatesModel/BuyerAggregate/Buyer.cs", """
                using eShop.Ordering.Infrastructure;

                namespace eShop.Ordering.Domain.AggregatesModel.BuyerAggregate;

                public class Buyer
                {
                    public eShop.Ordering.Infrastructure.OrderingContext? Context { get; set; }
                }
                """),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext));
        result.Of(Rule).Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe(
        [
            ("src/Ordering.Domain/AggregatesModel/BuyerAggregate/Buyer.cs", 1),
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", 5)
        ]);
    }

    [Fact]
    public void A_project_reference_to_another_Layers_project_is_a_finding_in_the_project_file()
    {
        var result = Run(Layers, InfrastructureOnDomain,
            ("src/Ordering.Domain/Ordering.Domain.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <ItemGroup>
                    <ProjectReference Include="..\Ordering.Infrastructure\Ordering.Infrastructure.csproj" />
                  </ItemGroup>
                </Project>
                """),
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", Order),
            ("src/Ordering.Infrastructure/Ordering.Infrastructure.csproj", """
                <Project Sdk="Microsoft.NET.Sdk">
                  <ItemGroup>
                    <ProjectReference Include="..\Ordering.Domain\Ordering.Domain.csproj" />
                  </ItemGroup>
                </Project>
                """),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext));
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        (finding.Subject.File, finding.Subject.Line).ShouldBe(("src/Ordering.Domain/Ordering.Domain.csproj", 3));
        finding.Message.ShouldStartWith("`src/Ordering.Domain/Ordering.Domain.csproj`'s reference to the project `src/Ordering.Infrastructure/Ordering.Infrastructure.csproj` uses the `Infrastructure` Layer's code");
    }

    [Fact]
    public void In_TypeScript_an_import_reaches_the_file_its_module_resolves_to()
    {
        var layers = Folder("src/web/src/app", $"{Layer("domain", "domain-layer", "Domain")}, {Layer("infra", "infrastructure-layer", "Infrastructure")}");
        var result = Run(layers, InfrastructureOnDomain,
            ("src/web/src/app/domain/order.ts", "import { OrderRepository } from '../infra/order-repository';\n\nexport class Order {\n  constructor(private readonly repository: OrderRepository) {}\n}\n"),
            ("src/web/src/app/infra/order-repository.ts", "import { Order } from '../domain/order';\n\nexport class OrderRepository {\n  save(order: Order): void {}\n}\n"));
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        (finding.Subject.File, finding.Subject.Line).ShouldBe(("src/web/src/app/domain/order.ts", 1));
    }

    [Fact]
    public void In_Python_an_import_reaches_the_module_it_names()
    {
        var layers = Folder("src/shop", $"{Layer("domain", "domain-layer", "Domain")}, {Layer("infra", "infrastructure-layer", "Infrastructure")}");
        var result = Run(layers, InfrastructureOnDomain,
            ("src/shop/__init__.py", ""),
            ("src/shop/domain/__init__.py", ""),
            ("src/shop/domain/order.py", "from shop.infra.repository import OrderRepository\n\n\nclass Order:\n    pass\n"),
            ("src/shop/infra/__init__.py", ""),
            ("src/shop/infra/repository.py", "from shop.domain.order import Order\n\n\nclass OrderRepository:\n    def save(self, order: Order) -> None:\n        pass\n"));
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        (finding.Subject.File, finding.Subject.Line).ShouldBe(("src/shop/domain/order.py", 1));
    }

    [Fact]
    public void In_Java_an_import_reaches_the_class_it_names()
    {
        var layers = Folder("src/main/java/com/shop", $"{Layer("domain", "domain-layer", "Domain")}, {Layer("infra", "infrastructure-layer", "Infrastructure")}");
        var result = Run(layers, InfrastructureOnDomain,
            ("src/main/java/com/shop/domain/Order.java", "package com.shop.domain;\n\nimport com.shop.infra.OrderRepository;\n\npublic class Order {\n    private OrderRepository repository;\n}\n"),
            ("src/main/java/com/shop/infra/OrderRepository.java", "package com.shop.infra;\n\nimport com.shop.domain.Order;\n\npublic class OrderRepository {\n    public void save(Order order) { }\n}\n"));
        var finding = result.Of(Rule).ShouldHaveSingleItem();
        (finding.Subject.File, finding.Subject.Line).ShouldBe(("src/main/java/com/shop/domain/Order.java", 3));
    }

    [Fact]
    public void A_Rule_Exception_excepts_a_file_and_a_Layer_owning_no_code_is_a_configuration_error()
    {
        var layers = Folder("src", $$"""
            {{Layer("Ordering.Domain", "domain-layer", "Domain", """{ "id": "legacy", "type": "Rule Exception", "name": "Legacy", "stereotypes": { "Rule Exception": { "Match": "src/Ordering.Domain/Legacy/**", "Reason": "Moves to Infrastructure next quarter" } } }""")}},
            {{Layer("Ordering.Infrastructure", "infrastructure-layer", "Infrastructure")}},
            {{Layer("Ordering.Empty", "empty-layer", "Empty")}}
            """);
        var result = Run(layers, InfrastructureOnDomain,
            ("src/Ordering.Domain/Legacy/OrderExporter.cs", "using eShop.Ordering.Infrastructure;\n\nnamespace eShop.Ordering.Domain.Legacy;\n\npublic class OrderExporter { }\n"),
            ("src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs", Order),
            ("src/Ordering.Infrastructure/OrderingContext.cs", OrderingContext));
        result.Of(Rule).ShouldBeEmpty();
        result.Findings.Single(x => x.Rule == "config/ruleInvalid").Message.ShouldStartWith(
            "The `Empty` on `src/Ordering.Empty` rule can't run: it owns no code the Drift Scope reads under `src/Ordering.Empty`, so nothing is checked.");
    }

    /// <summary>A Layer on a folder at this path, one Folder element per segment.</summary>
    private static string Layer(string path, string id, string name, string exceptions = "") => GuardrailsRun.Folder(path, LayerElement(id, name, exceptions));

    private static string LayerElement(string id, string name, string exceptions = "") =>
        GuardrailsRun.Rule(id, "Layer", name, new Dictionary<string, string>(), exceptions);

    private static string MayDependOn(string from, string to) =>
        $$"""{ "id": "{{from}}-on-{{to}}", "type": "May Depend On", "source": { "element": "{{from}}" }, "target": { "element": "{{to}}" } }""";
}
