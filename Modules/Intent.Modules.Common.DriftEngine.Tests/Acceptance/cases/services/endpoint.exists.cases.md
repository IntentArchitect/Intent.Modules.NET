# endpoint.exists

Whether an Operation's endpoint is mapped. An Operation with `Http Settings` states an endpoint is there; an Operation without them states it isn't. The endpoint is found by its handler method's name, by `.WithName` on a lambda, by verb and route for an unnamed lambda, or, over Spring MVC, by the method `camel(Name)` carrying a `*Mapping` annotation. `endpoint.exists` is an existence kind: a modelled endpoint the code lacks is contradicted (R8), and the claims on its route, verb, status and parameters are blocked behind it.

The fixtures adapt eShopCustom's `Ordering.API/Apis/OrdersApi.cs` and `Catalog.API/Apis/CatalogApi.cs`, and the Java spike's `OrdersController`.

## verified-by-handler-name

`CancelOrderAsync` is mapped by `MapPut`, naming the handler method. Traces ESC-SVC-19.

```json case
{ "phase": 4, "kinds": ["endpoint.exists"], "traces": ["ESC-SVC-19"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync);

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(
        [FromHeader(Name = "x-requestid")] Guid requestId,
        CancelOrderCommand command,
        [AsParameters] OrderServices services)
    {
        var requestCancelOrder = new IdentifiedCommand<CancelOrderCommand, bool>(command, requestId);
        var commandResult = await services.Mediator.Send(requestCancelOrder);

        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "cancel-order", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:9" }
  ]
}
```

## verified-by-with-name

A lambda endpoint has no method name to match; `.WithName("ListItems")` names it, and the Operation is `ListItems`. Traces ESC-SVC-19.

```json case
{ "phase": 4, "base": "verified-by-handler-name", "without": ["src/Ordering.API/Apis/OrdersApi.cs"], "kinds": ["endpoint.exists"], "traces": ["ESC-SVC-19"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Catalog.API",
        "elements": [
          { "id": "catalog-api", "type": "Service", "name": "CatalogApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/catalog" } },
            "children": [
              { "id": "list-items", "type": "Operation", "name": "ListItems",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "items" } } },
              { "id": "get-item-by-id", "type": "Operation", "name": "GetItemById",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "items/{id}" } },
                "children": [
                  { "id": "get-item-by-id-id", "type": "Parameter", "name": "id", "typeRef": { "type": "int" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Catalog", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Catalog.API/Apis/CatalogApi.cs
namespace Catalog.API.Apis;

public static class CatalogApi
{
    public static IEndpointRouteBuilder MapCatalogApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/catalog");

        api.MapGet("/items", async ([AsParameters] PaginationRequest paginationRequest, [AsParameters] CatalogServices services) =>
            await services.Queries.GetItemsAsync(paginationRequest))
            .WithName("ListItems");

        api.MapGet("/items/{id:int}", async (int id, [AsParameters] CatalogServices services) =>
            await services.Queries.GetItemAsync(id));

        return app;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "list-items", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Catalog.API/Apis/CatalogApi.cs:9" }
  ]
}
```

## verified-unnamed-lambda-by-verb-and-route

The second lambda has neither a method name nor `.WithName`. It is `GetItemById`'s endpoint because it is the one `GET` mapped on `items/{id}` (the `int` constraint dropped, as the `route` comparer drops it). Traces ESC-SVC-19.

```json case
{ "phase": 4, "base": "verified-by-with-name", "kinds": ["endpoint.exists"], "traces": ["ESC-SVC-19"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "get-item-by-id", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Catalog.API/Apis/CatalogApi.cs:13" }
  ]
}
```

## contradicted-missing

The router no longer maps `CancelOrderAsync`; only the handler method is left. The endpoint is contradicted, one finding saying it isn't in the code (R8). Traces ESC-SVC-19.

```json case
{ "phase": 4, "base": "verified-by-handler-name", "kinds": ["endpoint.exists"], "traces": ["ESC-SVC-19"], "requirements": ["R8", "R11"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(
        [FromHeader(Name = "x-requestid")] Guid requestId,
        CancelOrderCommand command,
        [AsParameters] OrderServices services)
    {
        var requestCancelOrder = new IdentifiedCommand<CancelOrderCommand, bool>(command, requestId);
        var commandResult = await services.Mediator.Send(requestCancelOrder);

        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "cancel-order", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/endpoint.exists", "severity": "error", "subject": "cancel-order", "messageContains": "isn't in the code" }
  ]
}
```

## contradicted-mapped-without-http-settings

The Operation has no `Http Settings`, so the model says it isn't an endpoint, but the router maps it. The claim is contradicted, with the model side `absent` and the code side `present` at the `MapPut`. Traces ESC-SVC-20.

```json case
{ "phase": 4, "base": "verified-by-handler-name", "kinds": ["endpoint.exists"], "traces": ["ESC-SVC-20"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrderAsync" }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "cancel-order", "outcome": "contradicted", "expected": "absent", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:9" }
  ],
  "findings": [
    { "rule": "claim/endpoint.exists", "severity": "error", "subject": "cancel-order" }
  ]
}
```

## blocked-when-router-missing

The router class itself isn't in the code. `type.exists` on the Service is contradicted, and the endpoint, which depends on its router, is can't verify, `blocked`: only the missing router is reported.

```json case
{ "phase": 4, "base": "verified-by-handler-name", "without": ["src/Ordering.API/Apis/OrdersApi.cs"], "kinds": ["endpoint.exists", "type.exists"], "cases": ["engine/blocked"], "requirements": ["R5", "R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "orders-api", "outcome": "contradicted" },
    { "kind": "endpoint.exists", "element": "cancel-order", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "type.exists" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "severity": "error", "subject": "orders-api", "messageContains": "isn't in the code" },
    { "rule": "claim/endpoint.exists", "count": 0, "note": "A blocked claim has no finding of its own" }
  ]
}
```

## java-verified

Over Spring MVC, the Operation `CancelOrder` is the controller method `cancelOrder` (its name in camel case) with a `@PostMapping`. The method's node starts at its first annotation. Traces JAV-SVC-04.

```json case
{ "phase": 4, "kinds": ["endpoint.exists"], "traces": ["JAV-SVC-04"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrder",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "/api/orders/{orderId}/cancel" } },
                "children": [
                  { "id": "cancel-order-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/eshop/backend/api/OrdersController.java
package com.eshop.backend.api;

import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
public class OrdersController {
    private final OrderService orders;

    public OrdersController(OrderService orders) {
        this.orders = orders;
    }

    @PostMapping("/api/orders/{orderId}/cancel")
    public ResponseEntity<Void> cancelOrder(@PathVariable UUID orderId) {
        orders.cancel(orderId);
        return ResponseEntity.noContent().build();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "cancel-order", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:18" }
  ]
}
```

## java-contradicted-without-mapping

The method `cancelOrder` is still there, but nothing maps it: without a `*Mapping` annotation it isn't an endpoint, so the claim is contradicted. Traces JAV-SVC-04.

```json case
{ "phase": 4, "base": "java-verified", "kinds": ["endpoint.exists"], "traces": ["JAV-SVC-04"], "requirements": ["R8", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```java file src/main/java/com/eshop/backend/api/OrdersController.java
package com.eshop.backend.api;

import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
public class OrdersController {
    private final OrderService orders;

    public OrdersController(OrderService orders) {
        this.orders = orders;
    }

    public ResponseEntity<Void> cancelOrder(UUID orderId) {
        orders.cancel(orderId);
        return ResponseEntity.noContent().build();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "cancel-order", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/endpoint.exists", "severity": "error", "subject": "cancel-order", "messageContains": "isn't in the code" }
  ]
}
```

## top-level-statements

Minimal API endpoints mapped in C# top-level statements belong to the `Program` class the compiler makes of them, which the code never declares. A Service named `Program` is that class, and its Operation `Root` the lambda `.WithName("Root")` names, read as any router's endpoint is: its verb, its route and what the lambda returns.

```json case
{ "phase": 4, "kinds": ["type.exists", "member.exists", "endpoint.exists", "operation.verb", "operation.route", "operation.returns"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Api",
        "elements": [
          { "id": "program", "type": "Service", "name": "Program",
            "children": [
              { "id": "root", "type": "Operation", "name": "Root", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "/" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root-folder", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Shop.Api/Program.cs
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapControllers();

app.MapGet("/", () => "Hello World!")
    .WithName("Root");

app.Run();
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "program", "outcome": "verified", "at": "src/Shop.Api/Program.cs:1" },
    { "kind": "member.exists", "element": "root", "outcome": "verified", "at": "src/Shop.Api/Program.cs:6" },
    { "kind": "endpoint.exists", "element": "root", "outcome": "verified", "at": "src/Shop.Api/Program.cs:6" },
    { "kind": "operation.verb", "element": "root", "outcome": "verified", "actual": "GET" },
    { "kind": "operation.route", "element": "root", "outcome": "verified", "actual": "" },
    { "kind": "operation.returns", "element": "root", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "count": 0 },
    { "rule": "claim/operation.route", "count": 0 }
  ]
}
```

## top-level-statements-contradicted

The top-level `MapGet` moves to `/hello`, which the Operation's route contradicts.

```json case
{ "phase": 4, "base": "top-level-statements", "kinds": ["operation.route"], "requirements": ["R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Shop.Api/Program.cs
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapControllers();

app.MapGet("/hello", () => "Hello World!")
    .WithName("Root");

app.Run();
```

```json expect
{
  "claims": [
    { "kind": "operation.route", "element": "root", "outcome": "contradicted", "actual": "hello", "at": "src/Shop.Api/Program.cs:6" }
  ],
  "findings": [
    { "rule": "claim/operation.route", "severity": "error", "subject": "root" }
  ]
}
```

## top-level-statements-with-partial-program

A test project's `WebApplicationFactory<Program>` needs `Program` public, so the code adds `public partial class Program { }` to its top-level statements: the endpoints are that declared class's.

```json case
{ "phase": 4, "base": "top-level-statements", "kinds": ["type.exists", "endpoint.exists"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Shop.Api/Program.cs
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Hello World!")
    .WithName("Root");

app.Run();

public partial class Program { }
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "program", "outcome": "verified", "at": "src/Shop.Api/Program.cs:9" },
    { "kind": "endpoint.exists", "element": "root", "outcome": "verified", "at": "src/Shop.Api/Program.cs:4" }
  ]
}
```

## command-and-query-dispatched-by-controller-actions

A Command and a Query with Http Settings are endpoints too, served by the controller action that dispatches them: it passes one to a call, as it sends it to its mediator. Their HTTP claims are read from that action: the verb, the whole route (a request has no Service whose route comes first), and its security. The Command's `Secured` selects the Security Configuration's Roles, and the action requires them as an interpolated string of the code's constants. The Query states no security, and nothing secures its action.

```json case
{ "phase": 4, "kinds": ["endpoint.exists", "operation.verb", "operation.route", "security", "security.roles"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "security-configuration", "type": "Security Configuration", "name": "Security Configuration",
            "children": [
              { "id": "admin-role", "type": "Role", "name": "Admin" },
              { "id": "product-role", "type": "Role", "name": "Product" }
            ] },
          { "id": "products", "type": "Folder", "name": "Products",
            "children": [
              { "id": "activate-product", "type": "Command", "name": "ActivateProductCommand",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "api/products/{id}/activate" }, "Secured": { "Security Roles": [{ "ref": "admin-role" }, { "ref": "product-role" }] } },
                "children": [
                  { "id": "activate-product-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } }
                ] },
              { "id": "get-product", "type": "Query", "name": "GetProductByIdQuery", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/products/{id}" } },
                "children": [
                  { "id": "get-product-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Application/Security/Permissions.cs
namespace Shop.Application.Security;

public static class Permissions
{
    public const string RoleAdmin = "Admin";
    public const string RoleProduct = "Product";
}
```

```csharp file src/Application/Products/ActivateProductCommand.cs
using MediatR;

namespace Shop.Application.Products;

public class ActivateProductCommand : IRequest
{
    public ActivateProductCommand(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; set; }
}
```

```csharp file src/Application/Products/GetProductByIdQuery.cs
using MediatR;

namespace Shop.Application.Products;

public class GetProductByIdQuery : IRequest<string>
{
    public GetProductByIdQuery(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; set; }
}
```

```csharp file src/Api/Controllers/ProductsController.cs
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Products;
using Shop.Application.Security;

namespace Shop.Api.Controllers;

[ApiController]
public class ProductsController : ControllerBase
{
    private readonly ISender _mediator;

    public ProductsController(ISender mediator)
    {
        _mediator = mediator;
    }

    [HttpPut("api/products/{id}/activate")]
    [Authorize(Roles = $"{Permissions.RoleAdmin},{Permissions.RoleProduct}")]
    public async Task<ActionResult> ActivateProduct([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new ActivateProductCommand(id: id), cancellationToken);
        return NoContent();
    }

    [HttpGet("api/products/{id}")]
    public async Task<ActionResult<string>> GetProductById([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetProductByIdQuery(id: id), cancellationToken);
        return Ok(result);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "activate-product", "outcome": "verified" },
    { "kind": "operation.verb", "element": "activate-product", "outcome": "verified", "expected": "PUT", "actual": "PUT", "at": "src/Api/Controllers/ProductsController.cs:19" },
    { "kind": "operation.route", "element": "activate-product", "outcome": "verified", "expected": "api/products/{id}/activate", "actual": "api/products/{id}/activate", "at": "src/Api/Controllers/ProductsController.cs:19" },
    { "kind": "security", "element": "activate-product", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/Api/Controllers/ProductsController.cs:20" },
    { "kind": "security.roles", "element": "activate-product", "outcome": "verified", "expected": "Admin, Product", "actual": "Admin, Product", "at": "src/Api/Controllers/ProductsController.cs:20" },
    { "kind": "endpoint.exists", "element": "get-product", "outcome": "verified" },
    { "kind": "operation.verb", "element": "get-product", "outcome": "verified", "expected": "GET", "actual": "GET" },
    { "kind": "operation.route", "element": "get-product", "outcome": "verified", "expected": "api/products/{id}", "actual": "api/products/{id}" },
    { "kind": "security", "element": "get-product", "outcome": "verified", "expected": "None", "actual": "None" },
    { "kind": "security.roles", "element": "get-product", "absent": true }
  ],
  "findings": [
    { "rule": "claim/endpoint.exists", "count": 0 },
    { "rule": "claim/operation.route", "count": 0 },
    { "rule": "claim/security.roles", "count": 0 },
    { "rule": "engine/noVocabulary", "count": 0 }
  ]
}
```

## java-command-and-query-dispatched-by-controller-handlers

Over Spring MVC, a Command and a Query with Http Settings are served by the controller handler that passes one to a call, as it hands it to the request's handler class. Their HTTP claims are read from that handler: the verb, the whole route (the controller's `@RequestMapping` joined with the handler's), its security and its status, and a field's binding from the handler's parameter of its name, or its `@RequestBody` when it takes the request whole.

```json case
{ "phase": 4, "kinds": ["endpoint.exists", "operation.verb", "operation.route", "operation.status", "security", "security.roles", "parameter.source"], "requirements": ["R2", "R10", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "shop-application",
        "elements": [
          { "id": "security-configuration", "type": "Security Configuration", "name": "Security Configuration",
            "children": [
              { "id": "admin-role", "type": "Role", "name": "Admin" },
              { "id": "product-role", "type": "Role", "name": "Product" }
            ] },
          { "id": "activate-product", "type": "Command", "name": "ActivateProductCommand",
            "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "api/products/{id}/activate" }, "Secured": { "Security Roles": [{ "ref": "admin-role" }, { "ref": "product-role" }] } },
            "children": [
              { "id": "activate-product-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Parameter Settings": { "Source": "From Route" } } }
            ] },
          { "id": "create-product", "type": "Command", "name": "CreateProductCommand", "typeRef": { "type": "guid" },
            "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/products", "Success Response Code": "201" }, "Unsecured": { } },
            "children": [
              { "id": "create-product-name", "type": "DTO-Field", "name": "Name", "typeRef": { "type": "string" }, "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
            ] },
          { "id": "get-product", "type": "Query", "name": "GetProductByIdQuery", "typeRef": { "type": "string" },
            "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/products/{id}" } },
            "children": [
              { "id": "get-product-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/shop/application/products/ActivateProductCommand.java
package com.shop.application.products;

import java.util.UUID;

public record ActivateProductCommand(UUID id) {
}
```

```java file src/main/java/com/shop/application/products/CreateProductCommand.java
package com.shop.application.products;

public record CreateProductCommand(String name) {
}
```

```java file src/main/java/com/shop/application/products/GetProductByIdQuery.java
package com.shop.application.products;

import java.util.UUID;

public record GetProductByIdQuery(UUID id) {
}
```

```java file src/main/java/com/shop/application/products/ProductHandlers.java
package com.shop.application.products;

import java.util.UUID;

public class ProductHandlers {
    public void handle(ActivateProductCommand command) {
    }

    public UUID handle(CreateProductCommand command) {
        return UUID.randomUUID();
    }

    public String handle(GetProductByIdQuery query) {
        return query.id().toString();
    }
}
```

```java file src/main/java/com/shop/api/ProductsController.java
package com.shop.api;

import com.shop.application.products.ActivateProductCommand;
import com.shop.application.products.CreateProductCommand;
import com.shop.application.products.GetProductByIdQuery;
import com.shop.application.products.ProductHandlers;
import org.springframework.http.HttpStatus;
import org.springframework.security.access.prepost.PreAuthorize;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.PutMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.ResponseStatus;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
@RequestMapping("/api/products")
public class ProductsController {
    private final ProductHandlers products;

    public ProductsController(ProductHandlers products) {
        this.products = products;
    }

    @PutMapping("/{id}/activate")
    @PreAuthorize("hasAnyRole('Admin', 'Product')")
    public void activateProduct(@PathVariable UUID id) {
        products.handle(new ActivateProductCommand(id));
    }

    @PostMapping
    @ResponseStatus(HttpStatus.CREATED)
    @PreAuthorize("permitAll()")
    public UUID createProduct(@RequestBody CreateProductCommand command) {
        return products.handle(command);
    }

    @GetMapping("/{id}")
    public String getProductById(@PathVariable UUID id) {
        return products.handle(new GetProductByIdQuery(id));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "activate-product", "outcome": "verified" },
    { "kind": "operation.verb", "element": "activate-product", "outcome": "verified", "expected": "PUT", "actual": "PUT", "at": "src/main/java/com/shop/api/ProductsController.java:29" },
    { "kind": "operation.route", "element": "activate-product", "outcome": "verified", "expected": "api/products/{id}/activate", "actual": "api/products/{id}/activate", "at": "src/main/java/com/shop/api/ProductsController.java:29" },
    { "kind": "security", "element": "activate-product", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/main/java/com/shop/api/ProductsController.java:30" },
    { "kind": "security.roles", "element": "activate-product", "outcome": "verified", "expected": "Admin, Product", "actual": "Admin, Product" },
    { "kind": "parameter.source", "element": "activate-product-id", "outcome": "verified", "expected": "From Route", "actual": "From Route", "at": "src/main/java/com/shop/api/ProductsController.java:31" },
    { "kind": "endpoint.exists", "element": "create-product", "outcome": "verified" },
    { "kind": "operation.verb", "element": "create-product", "outcome": "verified", "expected": "POST", "actual": "POST" },
    { "kind": "operation.route", "element": "create-product", "outcome": "verified", "expected": "api/products", "actual": "api/products" },
    { "kind": "operation.status", "element": "create-product", "outcome": "verified" },
    { "kind": "security", "element": "create-product", "outcome": "verified", "expected": "Unsecured", "actual": "Unsecured" },
    { "kind": "parameter.source", "element": "create-product-name", "outcome": "verified", "expected": "From Body", "actual": "From Body", "at": "src/main/java/com/shop/api/ProductsController.java:38" },
    { "kind": "endpoint.exists", "element": "get-product", "outcome": "verified" },
    { "kind": "operation.verb", "element": "get-product", "outcome": "verified", "expected": "GET", "actual": "GET" },
    { "kind": "operation.route", "element": "get-product", "outcome": "verified", "expected": "api/products/{id}", "actual": "api/products/{id}" },
    { "kind": "security", "element": "get-product", "outcome": "verified", "expected": "None", "actual": "None" }
  ],
  "findings": [
    { "rule": "claim/endpoint.exists", "count": 0 },
    { "rule": "claim/operation.route", "count": 0 },
    { "rule": "claim/parameter.source", "count": 0 },
    { "rule": "engine/noVocabulary", "count": 0 }
  ]
}
```

## java-command-not-dispatched

A Command with Http Settings that no Spring controller handler passes on isn't an endpoint in the code.

```json case
{ "phase": 4, "base": "java-command-and-query-dispatched-by-controller-handlers", "kinds": ["endpoint.exists"], "requirements": ["R8", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```java file src/main/java/com/shop/api/ProductsController.java
package com.shop.api;

import com.shop.application.products.CreateProductCommand;
import com.shop.application.products.GetProductByIdQuery;
import com.shop.application.products.ProductHandlers;
import org.springframework.http.HttpStatus;
import org.springframework.security.access.prepost.PreAuthorize;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.ResponseStatus;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
@RequestMapping("/api/products")
public class ProductsController {
    private final ProductHandlers products;

    public ProductsController(ProductHandlers products) {
        this.products = products;
    }

    @PostMapping
    @ResponseStatus(HttpStatus.CREATED)
    @PreAuthorize("permitAll()")
    public UUID createProduct(@RequestBody CreateProductCommand command) {
        return products.handle(command);
    }

    @GetMapping("/{id}")
    public String getProductById(@PathVariable UUID id) {
        return products.handle(new GetProductByIdQuery(id));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "activate-product", "outcome": "contradicted", "expected": "present", "actual": "absent",
      "at": "src/main/java/com/shop/application/products/ActivateProductCommand.java:5" },
    { "kind": "endpoint.exists", "element": "create-product", "outcome": "verified" }
  ]
}
```

## command-route-under-its-controllers-route

The controller has a route of its own and the action's template is relative to it. The Command's Route is the whole route, so the two are read together.

```json case
{ "phase": 4, "base": "command-and-query-dispatched-by-controller-actions", "kinds": ["operation.route"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Api/Controllers/ProductsController.cs
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Products;
using Shop.Application.Security;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly ISender _mediator;

    public ProductsController(ISender mediator)
    {
        _mediator = mediator;
    }

    [HttpPut("{id}/activate")]
    [Authorize(Roles = $"{Permissions.RoleAdmin},{Permissions.RoleProduct}")]
    public async Task<ActionResult> ActivateProduct([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new ActivateProductCommand(id: id), cancellationToken);
        return NoContent();
    }

    [HttpGet("/api/products/{id}")]
    public async Task<ActionResult<string>> GetProductById([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetProductByIdQuery(id: id), cancellationToken);
        return Ok(result);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.route", "element": "activate-product", "outcome": "verified", "expected": "api/products/{id}/activate", "actual": "api/products/{id}/activate" },
    { "kind": "operation.route", "element": "get-product", "outcome": "verified", "expected": "api/products/{id}", "actual": "api/products/{id}" }
  ]
}
```

## command-no-endpoint-dispatches

No action dispatches the Command any more. Its endpoint is contradicted, and its verb, route and security wait on it, so they aren't reported again.

```json case
{ "phase": 4, "base": "command-and-query-dispatched-by-controller-actions", "kinds": ["endpoint.exists"], "requirements": ["R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Api/Controllers/ProductsController.cs
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Products;

namespace Shop.Api.Controllers;

[ApiController]
public class ProductsController : ControllerBase
{
    private readonly ISender _mediator;

    public ProductsController(ISender mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("api/products/{id}")]
    public async Task<ActionResult<string>> GetProductById([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetProductByIdQuery(id: id), cancellationToken);
        return Ok(result);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "activate-product", "outcome": "contradicted" },
    { "kind": "endpoint.exists", "element": "get-product", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/endpoint.exists", "severity": "error", "subject": "activate-product", "messageContains": "no controller action or Minimal API handler dispatches `ActivateProductCommand`" },
    { "rule": "claim/operation.verb", "subject": "activate-product", "count": 0 },
    { "rule": "claim/security.roles", "subject": "activate-product", "count": 0 }
  ]
}
```

## command-roles-contradicted

The action requires only `Admin`, and the Command's own type says nothing more. A role the model selects is missing.

```json case
{ "phase": 4, "base": "command-and-query-dispatched-by-controller-actions", "kinds": ["security.roles"], "requirements": ["R10", "R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Api/Controllers/ProductsController.cs
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Products;
using Shop.Application.Security;

namespace Shop.Api.Controllers;

[ApiController]
public class ProductsController : ControllerBase
{
    private readonly ISender _mediator;

    public ProductsController(ISender mediator)
    {
        _mediator = mediator;
    }

    [HttpPut("api/products/{id}/activate")]
    [Authorize(Roles = Permissions.RoleAdmin)]
    public async Task<ActionResult> ActivateProduct([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new ActivateProductCommand(id: id), cancellationToken);
        return NoContent();
    }

    [HttpGet("api/products/{id}")]
    public async Task<ActionResult<string>> GetProductById([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetProductByIdQuery(id: id), cancellationToken);
        return Ok(result);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "activate-product", "outcome": "contradicted", "expected": "Admin, Product", "actual": "Admin", "at": "src/Api/Controllers/ProductsController.cs:20" }
  ],
  "findings": [
    { "rule": "claim/security.roles", "severity": "error", "subject": "activate-product", "messageContains": "Product" }
  ]
}
```

## command-secured-by-its-own-type

The action has no `[Authorize]`, but the Command's own type does, as its dispatch pipeline's authorization reads it. The Command is secured, with the roles its type names.

```json case
{ "phase": 4, "base": "command-and-query-dispatched-by-controller-actions", "kinds": ["security", "security.roles"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Application/Products/ActivateProductCommand.cs
using MediatR;
using Shop.Application.Common.Security;
using Shop.Application.Security;

namespace Shop.Application.Products;

[Authorize(Roles = $"{Permissions.RoleAdmin},{Permissions.RoleProduct}")]
public class ActivateProductCommand : IRequest
{
    public ActivateProductCommand(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; set; }
}
```

```csharp file src/Api/Controllers/ProductsController.cs
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Products;

namespace Shop.Api.Controllers;

[ApiController]
public class ProductsController : ControllerBase
{
    private readonly ISender _mediator;

    public ProductsController(ISender mediator)
    {
        _mediator = mediator;
    }

    [HttpPut("api/products/{id}/activate")]
    public async Task<ActionResult> ActivateProduct([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new ActivateProductCommand(id: id), cancellationToken);
        return NoContent();
    }

    [HttpGet("api/products/{id}")]
    public async Task<ActionResult<string>> GetProductById([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(new GetProductByIdQuery(id: id), cancellationToken);
        return Ok(result);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "activate-product", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/Application/Products/ActivateProductCommand.cs:7" },
    { "kind": "security.roles", "element": "activate-product", "outcome": "verified", "expected": "Admin, Product", "actual": "Admin, Product" }
  ]
}
```

## command-secured-by-its-package

The Command states no security of its own; its Services Package is `Secured` with the role `Admin`. The package's security is the Command's, as it is every Command's, Query's and Operation's in it.

```json case
{ "phase": 4, "kinds": ["security", "security.roles"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "stereotypes": { "Secured": { "Roles": "Admin" } },
        "elements": [
          { "id": "activate-product", "type": "Command", "name": "ActivateProductCommand",
            "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "api/products/{id}/activate" } },
            "children": [
              { "id": "activate-product-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Application/Products/ActivateProductCommand.cs
using MediatR;

namespace Shop.Application.Products;

public class ActivateProductCommand : IRequest
{
    public ActivateProductCommand(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; set; }
}
```

```csharp file src/Api/Controllers/ProductsController.cs
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Products;

namespace Shop.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
public class ProductsController : ControllerBase
{
    private readonly ISender _mediator;

    public ProductsController(ISender mediator)
    {
        _mediator = mediator;
    }

    [HttpPut("api/products/{id}/activate")]
    public async Task<ActionResult> ActivateProduct([FromRoute] Guid id, CancellationToken cancellationToken = default)
    {
        await _mediator.Send(new ActivateProductCommand(id: id), cancellationToken);
        return NoContent();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "activate-product", "outcome": "verified", "expected": "Secured", "actual": "Secured" },
    { "kind": "security.roles", "element": "activate-product", "outcome": "verified", "expected": "Admin", "actual": "Admin" }
  ],
  "findings": [
    { "rule": "engine/noVocabulary", "count": 0 }
  ]
}
```

## query-dispatched-by-a-minimal-api-handler

A Minimal API lambda dispatches the Query. Its endpoint is that mapping, and its Route is the group's prefix and the pattern together.

```json case
{ "phase": 4, "kinds": ["endpoint.exists", "operation.verb", "operation.route"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "get-product", "type": "Query", "name": "GetProductByIdQuery", "typeRef": { "type": "string" },
            "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/products/{id}" } },
            "children": [
              { "id": "get-product-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Application/Products/GetProductByIdQuery.cs
using MediatR;

namespace Shop.Application.Products;

public class GetProductByIdQuery : IRequest<string>
{
    public GetProductByIdQuery(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; set; }
}
```

```csharp file src/Api/Endpoints/ProductEndpoints.cs
using MediatR;
using Shop.Application.Products;

namespace Shop.Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/products");

        group.MapGet("{id}", async (Guid id, ISender sender) => await sender.Send(new GetProductByIdQuery(id)));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "get-product", "outcome": "verified", "at": "src/Api/Endpoints/ProductEndpoints.cs:12" },
    { "kind": "operation.verb", "element": "get-product", "outcome": "verified", "expected": "GET", "actual": "GET" },
    { "kind": "operation.route", "element": "get-product", "outcome": "verified", "expected": "api/products/{id}", "actual": "api/products/{id}" }
  ]
}
```

## request-without-http-settings-is-no-endpoint

A Command without Http Settings is a request the application sends itself: it states no endpoint, so nothing is claimed about one.

```json case
{ "phase": 4, "kinds": ["endpoint.exists"], "requirements": ["R4"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "recalculate-prices", "type": "Command", "name": "RecalculatePricesCommand" }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Application/Products/RecalculatePricesCommand.cs
using MediatR;

namespace Shop.Application.Products;

public class RecalculatePricesCommand : IRequest
{
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "recalculate-prices", "absent": true },
    { "kind": "security", "element": "recalculate-prices", "absent": true }
  ]
}
```
