using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// The rules that read the model to find what to check: Endpoint Security (every endpoint states its security), Read-Only
/// Queries (a query's code writes no entity) and Aggregate Boundaries (aggregates refer to each other by id).
/// </summary>
public class ModelRulesTests
{
    private static IReadOnlyList<string> Messages(Common.DriftEngine.RunResult result, string rule) =>
        result.Of(rule).Select(x => x.Message[..x.Message.IndexOf(" Rule:", StringComparison.Ordinal)]).ToList();

    [Fact]
    public void An_endpoint_served_from_the_folder_that_states_no_security_is_a_finding()
    {
        var services = """
            {
              "Services": {
                "packages": [{
                  "id": "api", "name": "Shop.Api", "type": "Services Package",
                  "elements": [
                    { "id": "create-order", "type": "Command", "name": "CreateOrderCommand",
                      "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/orders" }, "Secured": { } } },
                    { "id": "get-order", "type": "Query", "name": "GetOrderQuery", "typeRef": { "type": "string" },
                      "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/orders/{id}" } } },
                    { "id": "public", "type": "Folder", "name": "Public", "stereotypes": { "Unsecured": { } }, "children": [
                      { "id": "get-catalog", "type": "Query", "name": "GetCatalogQuery", "typeRef": { "type": "string" },
                        "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/catalog" } } } ] },
                    { "id": "get-report", "type": "Query", "name": "GetReportQuery", "typeRef": { "type": "string" },
                      "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/reports" } } }
                  ]
                }]
              }
            }
            """;
        var result = RunWithModel(services, Folder("src/Shop.Api", Rule("security", "Endpoint Security", "Every endpoint states its security", new Dictionary<string, string>())),
            ("src/Shop.Api/Orders/CreateOrderCommand.cs", "namespace Shop.Api.Orders;\n\npublic record CreateOrderCommand;\n"),
            ("src/Shop.Api/Orders/GetOrderQuery.cs", "namespace Shop.Api.Orders;\n\npublic record GetOrderQuery(int Id);\n"),
            ("src/Shop.Api/Public/GetCatalogQuery.cs", "namespace Shop.Api.Public;\n\npublic record GetCatalogQuery;\n"),
            // Served from another project: not this rule's.
            ("src/Shop.Reports/GetReportQuery.cs", "namespace Shop.Reports;\n\npublic record GetReportQuery;\n"));

        var finding = result.Of("guardrails/endpointSecurity").ShouldHaveSingleItem();
        finding.Message.ShouldStartWith("`GET api/orders/{id}` (GetOrderQuery) states no security: mark it, or a folder or service above it, Secured with its roles or policy, or Unsecured if anyone may call it.");
        finding.Area.ShouldBe("Services");
        finding.Subject.Element.ShouldBe("get-order");
    }

    private const string Shop = """
        {
          "Domain": {
            "packages": [{
              "id": "domain", "name": "Shop.Domain", "type": "Domain Package",
              "elements": [
                { "id": "order", "type": "Class", "name": "Order" },
                { "id": "order-item", "type": "Class", "name": "OrderItem" },
                { "id": "buyer", "type": "Class", "name": "Buyer" },
                { "id": "order-repo", "type": "Repository", "name": "OrderRepository", "typeRef": { "element": "order" } },
                { "id": "order-item-repo", "type": "Repository", "name": "OrderItemRepository", "typeRef": { "element": "order-item" } }
              ]
            }],
            "associations": [
              { "id": "order-items", "type": "Association", "source": { "element": "order", "multiplicity": "1" }, "target": { "element": "order-item", "name": "Items", "multiplicity": "*" } }
            ]
          },
          "Services": {
            "packages": [{
              "id": "app", "name": "Shop.Application", "type": "Services Package",
              "elements": [
                { "id": "get-order", "type": "Query", "name": "GetOrderQuery", "typeRef": { "type": "string" } },
                { "id": "get-orders", "type": "Query", "name": "GetOrdersQuery", "typeRef": { "type": "string" } }
              ]
            }]
          }
        }
        """;

    private static readonly (string, string)[] ShopCode =
    [
        ("src/Shop.Domain/Order.cs", """
            using System.Collections.Generic;

            namespace Shop.Domain;

            public class Order
            {
                public int Id { get; set; }

                public bool Viewed { get; private set; }

                public List<OrderItem> Items { get; } = [];

                public Buyer Buyer { get; set; } = null!;

                public int BuyerId { get; set; }

                public void MarkViewed() => Viewed = true;
            }
            """),
        ("src/Shop.Domain/OrderItem.cs", "namespace Shop.Domain;\n\npublic class OrderItem\n{\n    public Order Order { get; set; } = null!;\n}\n"),
        ("src/Shop.Domain/Buyer.cs", "namespace Shop.Domain;\n\npublic class Buyer { }\n"),
        ("src/Shop.Domain/IOrderRepository.cs", "namespace Shop.Domain;\n\npublic interface IOrderRepository { }\n"),
        ("src/Shop.Domain/IOrderItemRepository.cs", "namespace Shop.Domain;\n\npublic interface IOrderItemRepository { }\n"),
        ("src/Shop.Application/ShopContext.cs", """
            using Microsoft.EntityFrameworkCore;
            using Shop.Domain;

            namespace Shop.Application;

            public class ShopContext : DbContext
            {
                public DbSet<Order> Orders => Set<Order>();
            }
            """),
        ("src/Shop.Application/GetOrderQuery.cs", "namespace Shop.Application;\n\npublic record GetOrderQuery(int Id);\n\npublic record GetOrdersQuery;\n"),
        ("src/Shop.Application/GetOrderHandler.cs", """
            using System.Collections.Generic;
            using System.Linq;
            using Shop.Domain;

            namespace Shop.Application;

            public class GetOrderHandler(ShopContext db)
            {
                public Order? Handle(GetOrderQuery query)
                {
                    var order = db.Orders.Find(query.Id);
                    order?.MarkViewed();
                    db.SaveChanges();
                    return order;
                }

                public List<Order> Handle(GetOrdersQuery query) => db.Orders.Where(x => x.Id > 0).ToList();
            }
            """)
    ];

    [Fact]
    public void A_query_whose_code_changes_an_entity_is_a_finding_and_one_that_only_reads_is_not()
    {
        var result = RunWithModel(Shop, Rule("queries", "Read-Only Queries", "Queries only read", new Dictionary<string, string>()), ShopCode);

        var finding = result.Of("guardrails/readOnlyQueries").ShouldHaveSingleItem();
        finding.Message.ShouldStartWith("`GetOrderQuery` is a query, but its code updates `Order` here: a query only reads, so move the change into a command.");
        finding.Subject.File.ShouldBe("src/Shop.Application/GetOrderHandler.cs");
        finding.Subject.Line.ShouldBe(12);
    }

    [Fact]
    public void An_entity_holding_another_aggregates_entity_and_a_repository_of_a_part_are_findings()
    {
        var result = RunWithModel(Shop, Folder("src/Shop.Domain", Rule("aggregates", "Aggregate Boundaries", "Aggregates by id", new Dictionary<string, string>())), ShopCode);

        Messages(result, "guardrails/aggregateBoundaries").ShouldBe(
        [
            "`Order.Buyer` holds a `Buyer`, which is the `Buyer` aggregate's: refer to it by its id, and load it through that aggregate's repository where it is needed.",
            "`OrderItemRepository` is a repository of `OrderItem`, which is part of the `Order` aggregate: load and save it through `Order`'s repository, and remove this one."
        ], ignoreOrder: true);
        result.Of("guardrails/aggregateBoundaries").Single(x => x.Message.Contains("OrderItemRepository")).Subject.Element.ShouldBe("order-item-repo");
    }

    [Fact]
    public void A_Spring_endpoint_served_from_the_folder_that_states_no_security_is_a_finding()
    {
        var services = """
            {
              "Services": {
                "packages": [{
                  "id": "api", "name": "shop-api", "type": "Services Package",
                  "elements": [
                    { "id": "orders", "type": "Service", "name": "OrdersController", "children": [
                      { "id": "place-order", "type": "Operation", "name": "PlaceOrder",
                        "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/orders" }, "Secured": { } } },
                      { "id": "get-order", "type": "Operation", "name": "GetOrder", "typeRef": { "type": "string" },
                        "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/orders/{id}" } },
                        "children": [ { "id": "get-order-id", "type": "Parameter", "name": "id", "typeRef": { "type": "long" } } ] } ] },
                    { "id": "public", "type": "Folder", "name": "Public", "stereotypes": { "Unsecured": { } }, "children": [
                      { "id": "catalog", "type": "Service", "name": "CatalogController", "children": [
                        { "id": "get-catalog", "type": "Operation", "name": "GetCatalog", "typeRef": { "type": "string" },
                          "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/catalog" } } } ] } ] },
                    { "id": "reports", "type": "Service", "name": "ReportsController", "children": [
                      { "id": "get-report", "type": "Operation", "name": "GetReport", "typeRef": { "type": "string" },
                        "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/reports" } } } ] }
                  ]
                }]
              }
            }
            """;
        var result = RunWithModel(services, Folder("src/shop-api", Rule("security", "Endpoint Security", "Every endpoint states its security", new Dictionary<string, string>())),
            ("src/shop-api/src/main/java/com/shop/api/OrdersController.java", """
                package com.shop.api;

                import org.springframework.security.access.prepost.PreAuthorize;
                import org.springframework.web.bind.annotation.GetMapping;
                import org.springframework.web.bind.annotation.PathVariable;
                import org.springframework.web.bind.annotation.PostMapping;
                import org.springframework.web.bind.annotation.RestController;

                @RestController
                public class OrdersController {
                    @PostMapping("/api/orders")
                    @PreAuthorize("isAuthenticated()")
                    public void placeOrder() {
                    }

                    @GetMapping("/api/orders/{id}")
                    public String getOrder(@PathVariable long id) {
                        return "";
                    }
                }
                """),
            ("src/shop-api/src/main/java/com/shop/api/CatalogController.java", """
                package com.shop.api;

                import org.springframework.web.bind.annotation.GetMapping;
                import org.springframework.web.bind.annotation.RestController;

                @RestController
                public class CatalogController {
                    @GetMapping("/api/catalog")
                    public String getCatalog() {
                        return "";
                    }
                }
                """),
            // Served from another module: not this rule's.
            ("src/shop-reports/src/main/java/com/shop/reports/ReportsController.java", """
                package com.shop.reports;

                import org.springframework.web.bind.annotation.GetMapping;
                import org.springframework.web.bind.annotation.RestController;

                @RestController
                public class ReportsController {
                    @GetMapping("/api/reports")
                    public String getReport() {
                        return "";
                    }
                }
                """));

        var finding = result.Of("guardrails/endpointSecurity").ShouldHaveSingleItem();
        finding.Message.ShouldStartWith("`GET api/orders/{id}` (GetOrder) states no security");
        finding.Subject.Element.ShouldBe("get-order");
    }

    private static readonly (string, string)[] JavaShopCode =
    [
        ("src/shop-domain/src/main/java/com/shop/domain/Order.java", """
            package com.shop.domain;

            import jakarta.persistence.Entity;
            import jakarta.persistence.Id;
            import jakarta.persistence.ManyToOne;
            import jakarta.persistence.OneToMany;

            import java.util.ArrayList;
            import java.util.List;

            @Entity
            public class Order {
                @Id
                private Long id;

                private boolean viewed;

                @OneToMany(mappedBy = "order")
                private List<OrderItem> items = new ArrayList<>();

                @ManyToOne
                private Buyer buyer;

                public void markViewed() {
                    this.viewed = true;
                }
            }
            """),
        ("src/shop-domain/src/main/java/com/shop/domain/OrderItem.java", """
            package com.shop.domain;

            import jakarta.persistence.Entity;
            import jakarta.persistence.Id;
            import jakarta.persistence.ManyToOne;

            @Entity
            public class OrderItem {
                @Id
                private Long id;

                @ManyToOne
                private Order order;
            }
            """),
        ("src/shop-domain/src/main/java/com/shop/domain/Buyer.java",
            "package com.shop.domain;\n\nimport jakarta.persistence.Entity;\nimport jakarta.persistence.Id;\n\n@Entity\npublic class Buyer {\n    @Id\n    private Long id;\n}\n"),
        ("src/shop-domain/src/main/java/com/shop/domain/OrderRepository.java",
            "package com.shop.domain;\n\nimport org.springframework.data.jpa.repository.JpaRepository;\n\npublic interface OrderRepository extends JpaRepository<Order, Long> {\n}\n"),
        ("src/shop-domain/src/main/java/com/shop/domain/OrderItemRepository.java",
            "package com.shop.domain;\n\nimport org.springframework.data.jpa.repository.JpaRepository;\n\npublic interface OrderItemRepository extends JpaRepository<OrderItem, Long> {\n}\n"),
        ("src/shop-application/src/main/java/com/shop/application/GetOrderQuery.java",
            "package com.shop.application;\n\npublic record GetOrderQuery(long id) {\n}\n"),
        ("src/shop-application/src/main/java/com/shop/application/GetOrdersQuery.java",
            "package com.shop.application;\n\npublic record GetOrdersQuery() {\n}\n"),
        ("src/shop-application/src/main/java/com/shop/application/GetOrderHandler.java", """
            package com.shop.application;

            import com.shop.domain.Order;
            import com.shop.domain.OrderRepository;

            import java.util.List;

            public class GetOrderHandler {
                private final OrderRepository orders;

                public GetOrderHandler(OrderRepository orders) {
                    this.orders = orders;
                }

                public Order handle(GetOrderQuery query) {
                    Order order = orders.findById(query.id()).orElseThrow();
                    order.markViewed();
                    orders.save(order);
                    return order;
                }

                public List<Order> handle(GetOrdersQuery query) {
                    return orders.findAll();
                }
            }
            """)
    ];

    [Fact]
    public void A_Java_query_whose_handler_changes_an_entity_is_a_finding_and_one_that_only_reads_is_not()
    {
        var result = RunWithModel(Shop, Rule("queries", "Read-Only Queries", "Queries only read", new Dictionary<string, string>()), JavaShopCode);

        var finding = result.Of("guardrails/readOnlyQueries").ShouldHaveSingleItem();
        finding.Message.ShouldStartWith("`GetOrderQuery` is a query, but its code updates `Order` here");
        finding.Subject.File.ShouldBe("src/shop-application/src/main/java/com/shop/application/GetOrderHandler.java");
        // Spring Data states the update where it saves what it loaded and changed.
        finding.Subject.Line.ShouldBe(18);
    }

    [Fact]
    public void A_Java_entity_holding_another_aggregates_entity_and_a_repository_of_a_part_are_findings()
    {
        var result = RunWithModel(Shop, Folder("src/shop-domain", Rule("aggregates", "Aggregate Boundaries", "Aggregates by id", new Dictionary<string, string>())), JavaShopCode);

        Messages(result, "guardrails/aggregateBoundaries").ShouldBe(
        [
            "`Order.buyer` holds a `Buyer`, which is the `Buyer` aggregate's: refer to it by its id, and load it through that aggregate's repository where it is needed.",
            "`OrderItemRepository` is a repository of `OrderItem`, which is part of the `Order` aggregate: load and save it through `Order`'s repository, and remove this one."
        ], ignoreOrder: true);
    }
}
