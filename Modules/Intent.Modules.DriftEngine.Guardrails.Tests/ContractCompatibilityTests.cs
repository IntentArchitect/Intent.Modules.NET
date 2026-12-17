using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine;
using Intent.Modules.DriftEngine.Guardrails.Tests.Harness;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// Contract Compatibility (guardrails plan, decisions 8 and 25 to 27): a rule element on a folder or project whose endpoints
/// and messages, those whose code is under it, change only additively since the base, compared as modelled: the Intent
/// metadata at the merge-base against the model now.
/// </summary>
public class ContractCompatibilityTests
{
    private const string Rule = "guardrails/contractCompatibility";

    private const string MetadataFolder = "intent/Ordering/Intent.Metadata";

    /// <summary>The rule on the Ordering API's folder.</summary>
    private static readonly string OnApi = GuardrailsRun.Folder("src/Ordering.API",
        GuardrailsRun.Rule("contracts", "Contract Compatibility", "Ordering API contract", new Dictionary<string, string> { ["Reason"] = "Mobile clients call it" }));

    /// <summary>The code the claims locate each endpoint's and message's element in.</summary>
    private static readonly (string, string)[] Code =
    [
        ("src/Ordering.API/Application/Commands/CreateOrderCommand.cs", "namespace Ordering.API.Application.Commands;\n\npublic record CreateOrderCommand(System.Guid CustomerId, string CardNumber);\n"),
        ("src/Ordering.API/Application/Queries/GetOrderByIdQuery.cs", "namespace Ordering.API.Application.Queries;\n\npublic record GetOrderByIdQuery(System.Guid Id);\n"),
        ("src/Ordering.API/Application/Queries/PreviewOrderQuery.cs", "namespace Ordering.API.Application.Queries;\n\npublic record PreviewOrderQuery;\n"),
        ("src/Ordering.API/Application/Queries/OrderDto.cs", "namespace Ordering.API.Application.Queries;\n\npublic record OrderDto(System.Guid Id, decimal Total);\n"),
        ("src/Ordering.API/IntegrationEvents/OrderStartedIntegrationEvent.cs", "namespace Ordering.API.IntegrationEvents;\n\npublic record OrderStartedIntegrationEvent(string UserId, string BuyerName, int OrderId);\n")
    ];

    /// <summary>
    /// Ordering.API, with <c>POST api/orders</c> taking a CustomerId and CardNumber and returning an OrderDto with an Id and
    /// Total, <c>GET api/orders/{id}</c> in versions 1 (deprecated) and 2, and a preview endpoint.
    /// </summary>
    private static JsonNode Base() => JsonNode.Parse("""
        {
          "packages": [{
            "id": "api", "name": "Ordering.API", "type": "Services Package",
            "elements": [
              { "id": "versions", "type": "Api Version", "name": "Versions", "children": [
                { "id": "v1", "type": "Version", "name": "1.0", "stereotypes": { "Version Settings": { "Is Deprecated": "true" } } },
                { "id": "v2", "type": "Version", "name": "2.0" },
                { "id": "v3", "type": "Version", "name": "3.0-preview" } ] },
              { "id": "order-dto", "type": "DTO", "name": "OrderDto", "children": [
                { "id": "order-dto-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } },
                { "id": "order-dto-total", "type": "DTO-Field", "name": "Total", "typeRef": { "type": "decimal" } } ] },
              { "id": "create-order", "type": "Command", "name": "CreateOrderCommand", "typeRef": { "element": "order-dto" },
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/orders" } },
                "children": [
                  { "id": "create-order-customer", "type": "DTO-Field", "name": "CustomerId", "typeRef": { "type": "guid" } },
                  { "id": "create-order-card", "type": "DTO-Field", "name": "CardNumber", "typeRef": { "type": "string" } } ] },
              { "id": "get-order", "type": "Query", "name": "GetOrderByIdQuery", "typeRef": { "element": "order-dto" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/orders/{id}" }, "Api Version Settings": { "Applicable Versions": [ { "ref": "v1" }, { "ref": "v2" } ] } },
                "children": [ { "id": "get-order-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } } ] },
              { "id": "preview-order", "type": "Query", "name": "PreviewOrderQuery", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/orders/preview" }, "Api Version Settings": { "Applicable Versions": [ { "ref": "v3" } ] } } }
            ]
          }]
        }
        """)!;

    [Fact]
    public void Additive_changes_pass_a_request_gaining_an_optional_field_and_a_response_gaining_any()
    {
        var now = Base();
        Element(now, "create-order")["children"]!.AsArray().Add(JsonNode.Parse("""{ "id": "create-order-note", "type": "DTO-Field", "name": "Note", "typeRef": { "type": "string", "nullable": true } }"""));
        Element(now, "order-dto")["children"]!.AsArray().Add(JsonNode.Parse("""{ "id": "order-dto-status", "type": "DTO-Field", "name": "Status", "typeRef": { "type": "string" } }"""));
        // A camel-cased name is the same on the wire.
        Element(now, "create-order-card")["name"] = "cardNumber";
        var result = Run(now);
        result.Of(Rule).ShouldBeEmpty();
        result.Findings.ShouldNotContain(x => x.Rule == "scope/changeRulesNotRun" || x.Rule == "config/ruleInvalid");
    }

    [Fact]
    public void A_request_losing_or_retyping_a_field_or_gaining_a_required_one_and_a_response_losing_a_field_or_going_nullable_break_it()
    {
        var now = Base();
        var fields = Element(now, "create-order")["children"]!.AsArray();
        fields.Remove(fields.Single(x => x!["id"]!.GetValue<string>() == "create-order-card"));
        Element(now, "create-order-customer")["typeRef"] = JsonNode.Parse("""{ "type": "string" }""");
        fields.Add(JsonNode.Parse("""{ "id": "create-order-currency", "type": "DTO-Field", "name": "Currency", "typeRef": { "type": "string" } }"""));
        var dto = Element(now, "order-dto")["children"]!.AsArray();
        dto.Remove(dto.Single(x => x!["id"]!.GetValue<string>() == "order-dto-total"));
        Element(now, "order-dto-id")["typeRef"] = JsonNode.Parse("""{ "type": "guid", "nullable": true }""");

        var findings = Run(now).Of(Rule);
        findings.Select(x => x.Message[..x.Message.IndexOf(" Rule:", StringComparison.Ordinal)]).ShouldBe(
        [
            "`POST api/orders` (CreateOrderCommand) no longer takes `CardNumber` (body), which it took at `origin/main`, so a client sending it breaks. Put it back.",
            "`POST api/orders` (CreateOrderCommand)'s `CustomerId` (body) is `string` now, and was `guid` at `origin/main`, so a client using it as before breaks. Keep its type, and add a new field for the new one.",
            "`POST api/orders` (CreateOrderCommand) now requires `Currency` (body), so a client that doesn't send it breaks. Make it optional (nullable).",
            "`POST api/orders` (CreateOrderCommand)'s response's `Id` may be null now, and never was at `origin/main`, so a client reading it as before breaks. Keep it required.",
            "`POST api/orders` (CreateOrderCommand)'s response has no `Total` now, which it had at `origin/main`, so a client reading it breaks. Put it back.",
            "`GET api/orders/{id}` (GetOrderByIdQuery)'s response's `Id` may be null now, and never was at `origin/main`, so a client reading it as before breaks. Keep it required.",
            "`GET api/orders/{id}` (GetOrderByIdQuery)'s response has no `Total` now, which it had at `origin/main`, so a client reading it breaks. Put it back."
        ], ignoreOrder: true);
        // Each names the endpoint's element, in the Services designer, and the rule.
        findings.ShouldAllBe(x => x.Area == "Services");
        findings.First(x => x.Message.Contains("CardNumber")).Subject.Element.ShouldBe("create-order");
        findings[0].Message.ShouldContain("Rule: `Ordering API contract` on `src/Ordering.API` (Mobile clients call it).");
    }

    [Fact]
    public void A_removed_or_moved_endpoint_breaks_it_unless_its_version_was_deprecated_and_a_preview_changes_freely()
    {
        var now = Base();
        var elements = now["packages"]![0]!["elements"]!.AsArray();
        elements.Remove(elements.Single(x => x!["id"]!.GetValue<string>() == "create-order"));
        // Version 1 was deprecated at the base, so dropping it is allowed; the preview's route may change.
        Element(now, "get-order")["stereotypes"]!["Api Version Settings"]!["Applicable Versions"] = JsonNode.Parse("""[ { "ref": "v2" } ]""");
        Element(now, "preview-order")["stereotypes"]!["Http Settings"]!["Route"] = "api/orders/draft";

        // Its code is gone too: the base's code says it was the API's.
        var finding = Run(now, deleted: "src/Ordering.API/Application/Commands/CreateOrderCommand.cs").Of(Rule).ShouldHaveSingleItem();
        finding.Message.ShouldStartWith("`POST api/orders` (CreateOrderCommand) was there at `origin/main` and is gone, so a client calling it breaks.");
        // Accepting the break is an approval, which says what the person did, as a decision log reads, with no branch, person or date.
        finding.Message.ShouldContain("{ \"kind\": \"approval\", \"rule\": \"guardrails/contractCompatibility\", \"file\": \"\", \"key\": \"removed POST api/orders\", \"description\": \"Removed the endpoint `POST api/orders` (CreateOrderCommand).\" }");
        // The endpoint is gone, so the finding names the package it was in.
        finding.Subject.Element.ShouldBe("api");

        var moved = Base();
        Element(moved, "get-order")["stereotypes"]!["Http Settings"]!["Route"] = "api/v2/orders/{orderId}";
        Run(moved).Of(Rule).Select(x => x.Message[..x.Message.IndexOf(", so", StringComparison.Ordinal)]).ShouldBe(
        [
            "`GET api/orders/{id}` (version 2.0) (GetOrderByIdQuery) was there at `origin/main` and is now `GET api/v2/orders/{orderId}`"
        ]);
    }

    [Fact]
    public void A_services_route_joins_its_operations_without_its_query_string()
    {
        var service = JsonNode.Parse("""
            {
              "packages": [{
                "id": "api", "name": "Ordering.API", "type": "Services Package",
                "elements": [
                  { "id": "orders-api", "type": "Service", "name": "OrdersApi",
                    "stereotypes": { "Http Service Settings": { "Route": "api/orders?api-version={version}" } },
                    "children": [
                      { "id": "cancel", "type": "Operation", "name": "CancelOrderAsync",
                        "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" } },
                        "children": [ { "id": "cancel-request", "type": "Parameter", "name": "requestId", "typeRef": { "type": "guid" } } ] } ] }
                ]
              }]
            }
            """)!;
        var now = service.DeepClone();
        Element(now, "cancel")["stereotypes"]!["Http Settings"]!["Verb"] = "POST";
        var code = ("src/Ordering.API/Apis/OrdersApi.cs", "namespace Ordering.API.Apis;\n\npublic static class OrdersApi\n{\n    public static void CancelOrderAsync(System.Guid requestId) { }\n}\n");
        Run(now, service, extra: code).Of(Rule).ShouldHaveSingleItem().Message.ShouldStartWith(
            "`PUT api/orders/cancel` (CancelOrderAsync) was there at `origin/main` and is now `POST api/orders/cancel`, so a client calling it breaks.");
    }

    [Fact]
    public void Only_what_is_served_under_the_rules_folder_is_covered_and_without_git_the_rule_doesnt_run()
    {
        var now = Base();
        var elements = now["packages"]![0]!["elements"]!.AsArray();
        elements.Remove(elements.Single(x => x!["id"]!.GetValue<string>() == "create-order"));
        var elsewhere = GuardrailsRun.Folder("src/Basket.API", GuardrailsRun.Rule("basket", "Contract Compatibility", "Basket contract", new Dictionary<string, string>()));
        Run(now, rule: elsewhere).Of("guardrails/contractCompatibility").ShouldBeEmpty();

        var root = Directory.CreateTempSubdirectory("guardrails-nogit-").FullName;
        try
        {
            MetadataFiles.Write(Path.Combine(root, MetadataFolder, "Services"), Base());
            var result = GuardrailsRun.RunWithServices(root, now, Path.Combine(root, MetadataFolder), OnApi);
            result.Of(Rule).ShouldBeEmpty();
            result.Findings.ShouldContain(x => x.Rule == "scope/changeRulesNotRun");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Ordering's messages: OrderStartedIntegrationEvent with a UserId, BuyerName and OrderId.</summary>
    private static JsonNode Messages() => JsonNode.Parse("""
        {
          "packages": [{
            "id": "messages", "name": "Ordering.Messages", "type": "Eventing Package",
            "elements": [
              { "id": "order-started", "type": "Message", "name": "OrderStartedIntegrationEvent", "children": [
                { "id": "order-started-user", "type": "Property", "name": "UserId", "typeRef": { "type": "string" } },
                { "id": "order-started-buyer", "type": "Property", "name": "BuyerName", "typeRef": { "type": "string" } },
                { "id": "order-started-order", "type": "Property", "name": "OrderId", "typeRef": { "type": "int" } } ] }
            ]
          }]
        }
        """)!;

    [Fact]
    public void A_messages_removed_or_changed_field_breaks_it_only_where_a_subscriber_in_the_solution_reads_it()
    {
        var now = Messages();
        var fields = Element(now, "order-started")["children"]!.AsArray();
        fields.Remove(fields.Single(x => x!["id"]!.GetValue<string>() == "order-started-buyer"));
        Element(now, "order-started-order")["typeRef"] = JsonNode.Parse("""{ "type": "string" }""");
        fields.Add(JsonNode.Parse("""{ "id": "order-started-total", "type": "Property", "name": "Total", "typeRef": { "type": "decimal" } }"""));

        var subscribers = Directory.CreateTempSubdirectory("guardrails-subscribers-").FullName;
        try
        {
            // Basket reads only the UserId; Webhooks the UserId and BuyerName. Neither reads the OrderId.
            var basket = Subscriber(subscribers, "basket", "eShop.Basket", "public string UserId { get; set; } = \"\";");
            var webhooks = Subscriber(subscribers, "webhooks", "eShop.Webhooks", "public string UserId { get; set; } = \"\";\n    public string BuyerName { get; set; } = \"\";");
            var finding = Run(now, Messages(), [basket, webhooks]).Of(Rule).ShouldHaveSingleItem();
            finding.Message.ShouldStartWith(
                "`OrderStartedIntegrationEvent` has no `BuyerName` now, which it had at `origin/main`, and `eShop.Webhooks` reads it, so its handling breaks. Put it back, or take it out of that subscriber's copy first.");
            finding.Subject.Element.ShouldBe("order-started");

            // A subscriber whose copy isn't found reads every field; a removed message breaks every subscriber.
            var payments = GuardrailsRun.Application("payments", "eShop.PaymentProcessor", Path.Combine(subscribers, "none"), Subscription("payments"));
            var gone = Messages();
            gone["packages"]![0]!["elements"] = new JsonArray();
            Run(gone, Messages(), [basket, payments]).Of(Rule).ShouldHaveSingleItem().Message.ShouldStartWith(
                "`OrderStartedIntegrationEvent` was there at `origin/main` and is gone, and `eShop.Basket` and `eShop.PaymentProcessor` subscribe to it, so their handling breaks.");
            Run(now, Messages(), [payments]).Of(Rule).Select(x => x.Message[..x.Message.IndexOf(" now", StringComparison.Ordinal)]).ShouldBe(
            [
                "`OrderStartedIntegrationEvent` has no `BuyerName`",
                "`OrderStartedIntegrationEvent`'s `OrderId` is `string`"
            ], ignoreOrder: true);

            // With no subscriber in the solution, nothing it publishes is read.
            Run(now, Messages()).Of(Rule).ShouldBeEmpty();
        }
        finally
        {
            Directory.Delete(subscribers, recursive: true);
        }
    }

    /// <summary>The rule on a Spring API module's folder.</summary>
    private static readonly string OnJavaApi = GuardrailsRun.Folder("src/shop-api",
        GuardrailsRun.Rule("contracts", "Contract Compatibility", "Shop API contract", new Dictionary<string, string>()));

    /// <summary>A Spring controller serving <c>POST /api/orders</c>, taking a PlaceOrderRequest and returning an OrderDto.</summary>
    private static readonly (string, string)[] JavaCode =
    [
        ("src/shop-api/src/main/java/com/shop/api/OrdersController.java", """
            package com.shop.api;

            import java.math.BigDecimal;
            import java.util.UUID;

            import org.springframework.web.bind.annotation.PostMapping;
            import org.springframework.web.bind.annotation.RequestBody;
            import org.springframework.web.bind.annotation.RestController;

            @RestController
            public class OrdersController {
                @PostMapping("/api/orders")
                public OrderDto placeOrder(@RequestBody PlaceOrderRequest request) {
                    return new OrderDto(UUID.randomUUID(), BigDecimal.ZERO);
                }
            }
            """),
        ("src/shop-api/src/main/java/com/shop/api/PlaceOrderRequest.java",
            "package com.shop.api;\n\nimport java.util.UUID;\n\npublic record PlaceOrderRequest(UUID customerId, String cardNumber) {\n}\n"),
        ("src/shop-api/src/main/java/com/shop/api/OrderDto.java",
            "package com.shop.api;\n\nimport java.math.BigDecimal;\nimport java.util.UUID;\n\npublic record OrderDto(UUID id, BigDecimal total) {\n}\n")
    ];

    /// <summary>The Spring API's model: OrdersController's PlaceOrder takes a PlaceOrderRequest body and returns an OrderDto.</summary>
    private static JsonNode JavaBase() => JsonNode.Parse("""
        {
          "packages": [{
            "id": "api", "name": "shop-api", "type": "Services Package",
            "elements": [
              { "id": "order-dto", "type": "DTO", "name": "OrderDto", "children": [
                { "id": "order-dto-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } },
                { "id": "order-dto-total", "type": "DTO-Field", "name": "Total", "typeRef": { "type": "decimal" } } ] },
              { "id": "place-order-request", "type": "DTO", "name": "PlaceOrderRequest", "children": [
                { "id": "request-customer", "type": "DTO-Field", "name": "CustomerId", "typeRef": { "type": "guid" } },
                { "id": "request-card", "type": "DTO-Field", "name": "CardNumber", "typeRef": { "type": "string" } } ] },
              { "id": "orders", "type": "Service", "name": "OrdersController", "children": [
                { "id": "place-order", "type": "Operation", "name": "PlaceOrder", "typeRef": { "element": "order-dto" },
                  "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/orders" } },
                  "children": [ { "id": "place-order-request-body", "type": "Parameter", "name": "request", "typeRef": { "element": "place-order-request" } } ] } ] }
            ]
          }]
        }
        """)!;

    [Fact]
    public void A_Spring_endpoint_served_under_the_rules_folder_losing_a_request_or_response_field_breaks_it()
    {
        var now = JavaBase();
        var request = Element(now, "place-order-request")["children"]!.AsArray();
        request.Remove(request.Single(x => x!["id"]!.GetValue<string>() == "request-card"));
        var dto = Element(now, "order-dto")["children"]!.AsArray();
        dto.Remove(dto.Single(x => x!["id"]!.GetValue<string>() == "order-dto-total"));

        Run(now, JavaBase(), rule: OnJavaApi, code: JavaCode).Of(Rule).Select(x => x.Message[..x.Message.IndexOf(" Rule:", StringComparison.Ordinal)]).ShouldBe(
        [
            "`POST api/orders` (PlaceOrder) no longer takes `CardNumber` (body), which it took at `origin/main`, so a client sending it breaks. Put it back.",
            "`POST api/orders` (PlaceOrder)'s response has no `Total` now, which it had at `origin/main`, so a client reading it breaks. Put it back."
        ], ignoreOrder: true);

        // Served from another module, it isn't the rule's.
        var elsewhere = GuardrailsRun.Folder("src/shop-admin", GuardrailsRun.Rule("admin", "Contract Compatibility", "Admin contract", new Dictionary<string, string>()));
        Run(now, JavaBase(), rule: elsewhere, code: JavaCode).Of(Rule).ShouldBeEmpty();
    }

    [Fact]
    public void A_Java_subscribers_copy_of_a_message_says_which_fields_it_reads()
    {
        var now = Messages();
        var fields = Element(now, "order-started")["children"]!.AsArray();
        fields.Remove(fields.Single(x => x!["id"]!.GetValue<string>() == "order-started-buyer"));
        Element(now, "order-started-order")["typeRef"] = JsonNode.Parse("""{ "type": "string" }""");

        var subscribers = Directory.CreateTempSubdirectory("guardrails-subscribers-").FullName;
        try
        {
            // Its record reads the UserId and BuyerName, not the OrderId.
            var output = Path.Combine(subscribers, "notifications");
            Directory.CreateDirectory(Path.Combine(output, "src", "main", "java", "com", "shop", "notifications"));
            File.WriteAllText(Path.Combine(output, "src", "main", "java", "com", "shop", "notifications", "OrderStartedIntegrationEvent.java"),
                "package com.shop.notifications;\n\npublic record OrderStartedIntegrationEvent(String userId, String buyerName) {\n}\n");
            var notifications = GuardrailsRun.Application("notifications", "shop-notifications", output, Subscription("notifications"));

            Run(now, Messages(), [notifications]).Of(Rule).ShouldHaveSingleItem().Message.ShouldStartWith(
                "`OrderStartedIntegrationEvent` has no `BuyerName` now, which it had at `origin/main`, and `shop-notifications` reads it, so its handling breaks.");
        }
        finally
        {
            Directory.Delete(subscribers, recursive: true);
        }
    }

    /// <summary>A subscriber of OrderStartedIntegrationEvent whose code holds its own copy with these members.</summary>
    private static SolutionApplication Subscriber(string folder, string id, string name, string members)
    {
        var output = Path.Combine(folder, id);
        Directory.CreateDirectory(Path.Combine(output, "src"));
        File.WriteAllText(Path.Combine(output, "src", "OrderStartedIntegrationEvent.cs"),
            $"namespace {name}.IntegrationEvents;\n\npublic class OrderStartedIntegrationEvent\n{{\n    {members}\n}}\n");
        return GuardrailsRun.Application(id, name, output, Subscription(id));
    }

    /// <summary>A subscriber's Services designer: a handler subscribing to Ordering's message, which it references.</summary>
    private static JsonNode Subscription(string id) => JsonNode.Parse($$"""
        {
          "packages": [
            { "id": "{{id}}-api", "name": "{{id}}.API", "type": "Services Package", "elements": [
              { "id": "{{id}}-handler", "type": "Integration Event Handler", "name": "OrderStartedIntegrationEventHandler" } ] },
            { "id": "messages", "name": "Ordering.Messages", "type": "Eventing Package", "elements": [
              { "id": "order-started", "type": "Message", "name": "OrderStartedIntegrationEvent" } ] }
          ],
          "associations": [
            { "id": "{{id}}-subscription", "type": "Subscribe Integration Event", "source": { "element": "{{id}}-handler" }, "target": { "element": "order-started" } }
          ]
        }
        """)!;

    /// <summary>
    /// The run with <paramref name="now"/> as the model and the rule on the API's folder unless another is given, against a
    /// repository whose base holds the code and <paramref name="then"/>'s metadata, less a file since deleted.
    /// </summary>
    private static RunResult Run(JsonNode now, JsonNode? then = null, IReadOnlyList<SolutionApplication>? solution = null, string? deleted = null, string? rule = null,
        (string, string)? extra = null, (string, string)[]? code = null)
    {
        code ??= Code;
        using var repository = new GitRepository(extra is { } more ? [.. code, more] : code);
        MetadataFiles.Write(Path.Combine(repository.Root, MetadataFolder, "Services"), then ?? Base());
        repository.Git("add", ".");
        repository.Git("commit", "-q", "-m", "contract");
        repository.Git("update-ref", "refs/remotes/origin/main", "HEAD");
        if (deleted is not null)
        {
            repository.Delete(deleted);
        }

        return GuardrailsRun.RunWithServices(repository.Root, now, Path.Combine(repository.Root, MetadataFolder), rule ?? OnApi, solution);
    }

    private static JsonNode Element(JsonNode designer, string id) =>
        Find(designer["packages"]![0]!["elements"]!.AsArray(), id) ?? throw new InvalidOperationException($"No element {id}");

    private static JsonNode? Find(JsonArray elements, string id)
    {
        foreach (var element in elements.Select(x => x!))
        {
            if (element["id"]!.GetValue<string>() == id)
            {
                return element;
            }

            if (element["children"] is JsonArray children && Find(children, id) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
