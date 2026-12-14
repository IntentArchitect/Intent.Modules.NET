# parameter.source

Where a Parameter is bound from: the `Parameter Settings` stereotype's Source (`From Header`, `From Route`, `From Query`, `From Body`, `From Form`). A Source of `Default`, or no stereotype, states nothing: the model leaves the binding to the framework, so there's no claim. Against the code's binding attribute: `[FromHeader]`, `[FromRoute]`, `[FromQuery]`, `[FromBody]` or `[FromForm]`; over Spring MVC, `@PathVariable`, `@RequestParam`, `@RequestBody` and `@RequestHeader`. With no attribute, it is where ASP.NET binds the parameter (the user's decision, 2026-11-14, replacing 2026-11-13's: the Services model is a logical projection of the endpoint, so a parameter the route names is a route parameter, attribute or not): a name in the route template is the route, a simple type the query string, any other type the body, for a Minimal API, an `[ApiController]` and a Web API 2 controller alike. A parameter injected from services isn't bound from the request at all. `parameter.source` is `stated: whenSet`.

The fixtures adapt eShopCustom's `Ordering.API/Apis/OrdersApi.cs` and the Java spike's `OrdersController`.

## verified-from-attribute

`requestId` is `From Header` in the model and `[FromHeader(...)]` in the code. Traces ESC-SVC-28 (the attribute).

```json case
{ "phase": 4, "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "cancel-order-command", "type": "Command", "name": "CancelOrderCommand", "typeRef": { "type": "bool" },
            "children": [
              { "id": "cancel-order-command-order-number", "type": "DTO-Field", "name": "OrderNumber", "typeRef": { "type": "int" } }
            ] },
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" } },
                "children": [
                  { "id": "request-id", "type": "Parameter", "name": "requestId", "typeRef": { "type": "guid" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Header", "Header Name": "x-requestid" } } },
                  { "id": "command", "type": "Parameter", "name": "command", "typeRef": { "element": "cancel-order-command" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                ] },
              { "id": "get-order", "type": "Operation", "name": "GetOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "{orderId}" } },
                "children": [
                  { "id": "order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Route" } } }
                ] },
              { "id": "get-orders-by-user", "type": "Operation", "name": "GetOrdersByUserAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET" } },
                "children": [
                  { "id": "status", "type": "Parameter", "name": "status", "typeRef": { "type": "string", "nullable": true },
                    "stereotypes": { "Parameter Settings": { "Source": "From Query" } } }
                ] }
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
        api.MapGet("{orderId:int}", GetOrderAsync);
        api.MapGet("/", GetOrdersByUserAsync);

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

    public static async Task<Ok<Order>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
    {
        return TypedResults.Ok(await services.Queries.GetOrderAsync(orderId));
    }

    public static async Task<Ok<IEnumerable<OrderSummary>>> GetOrdersByUserAsync(string? status, [AsParameters] OrderServices services)
    {
        var userId = services.IdentityService.GetUserIdentity();
        return TypedResults.Ok(await services.Queries.GetOrdersFromUserAsync(userId, status));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "request-id", "outcome": "verified", "expected": "From Header", "actual": "From Header",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:17" }
  ]
}
```

## verified-route-template

`orderId` has no attribute. The endpoint's pattern `{orderId:int}` names it, so ASP.NET binds it from the route, as the model says. Traces ESC-SVC-28 (the route template).

```json case
{ "phase": 4, "base": "verified-from-attribute", "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R2", "R4"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "order-id", "outcome": "verified", "expected": "From Route", "actual": "From Route", "at": "src/Ordering.API/Apis/OrdersApi.cs:27" }
  ]
}
```

## verified-simple-type

`status` is a `string?` with no attribute that no route names. ASP.NET binds a simple type from the query string, as the model says. Traces ESC-SVC-28 (simple types).

```json case
{ "phase": 4, "base": "verified-from-attribute", "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R2", "R4"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "status", "outcome": "verified", "expected": "From Query", "actual": "From Query", "at": "src/Ordering.API/Apis/OrdersApi.cs:32" }
  ]
}
```

## verified-complex-type

`command` is a `CancelOrderCommand` with no attribute. ASP.NET binds a complex type from the body, as the model says. Traces ESC-SVC-28 (complex types).

```json case
{ "phase": 4, "base": "verified-from-attribute", "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R2", "R4"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "command", "outcome": "verified", "expected": "From Body", "actual": "From Body", "at": "src/Ordering.API/Apis/OrdersApi.cs:18" }
  ]
}
```

## contradicted-route-template

The model binds `orderId` from the query string, but the endpoint's pattern `{orderId:int}` names it, so ASP.NET binds it from the route: the diagram doesn't show the endpoint as it is. Traces ESC-SVC-28 (the route template).

```json case
{ "phase": 4, "base": "verified-from-attribute", "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R1", "R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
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
              { "id": "get-order", "type": "Operation", "name": "GetOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "{orderId}" } },
                "children": [
                  { "id": "order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Query" } } }
                ] }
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
    { "kind": "parameter.source", "element": "order-id", "outcome": "contradicted", "expected": "From Query", "actual": "From Route", "at": "src/Ordering.API/Apis/OrdersApi.cs:27" }
  ],
  "findings": [
    { "rule": "claim/parameter.source", "severity": "error", "subject": "order-id", "messageContains": "From Route" }
  ]
}
```

## verified-controllers

Controllers bind alike. `BasketController` is an `[ApiController]`: `id` is named by the action's route under the controller's, so it is the route; `filter` is a simple type, the query string; `item` is complex, the body. `LegacyBasketController` is a Web API 2 controller (it derives from `System.Web.Http`'s `ApiController`): `id` is named by its `[RoutePrefix]`, which routes the action because the action has a `[Route]` of its own, and `item` is complex, the body. Traces ESC-SVC-28.

```json case
{ "phase": 4, "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R2", "R4"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Basket.API",
        "elements": [
          { "id": "basket-item", "type": "DTO", "name": "BasketItem" },
          { "id": "basket-controller", "type": "Service", "name": "BasketController",
            "stereotypes": { "Http Service Settings": { "Route": "api/basket" } },
            "children": [
              { "id": "update", "type": "Operation", "name": "Update",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "{id}" } },
                "children": [
                  { "id": "update-id", "type": "Parameter", "name": "id", "typeRef": { "type": "int" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Route" } } },
                  { "id": "update-filter", "type": "Parameter", "name": "filter", "typeRef": { "type": "string" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Query" } } },
                  { "id": "update-item", "type": "Parameter", "name": "item", "typeRef": { "element": "basket-item" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                ] }
            ] },
          { "id": "legacy-controller", "type": "Service", "name": "LegacyBasketController",
            "stereotypes": { "Http Service Settings": { "Route": "api/legacy/{id}" } },
            "children": [
              { "id": "legacy-update", "type": "Operation", "name": "Update",
                "stereotypes": { "Http Settings": { "Verb": "PUT" } },
                "children": [
                  { "id": "legacy-id", "type": "Parameter", "name": "id", "typeRef": { "type": "int" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Route" } } },
                  { "id": "legacy-item", "type": "Parameter", "name": "item", "typeRef": { "element": "basket-item" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Basket", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Basket.API/Controllers/BasketController.cs
namespace Basket.API.Controllers;

public class BasketItem
{
    public int Quantity { get; set; }
}

[ApiController]
[Route("api/basket")]
public class BasketController : ControllerBase
{
    [HttpPut("{id}")]
    public IActionResult Update(int id, string filter, BasketItem item) => Ok();
}

[RoutePrefix("api/legacy/{id}")]
public class LegacyBasketController : ApiController
{
    [HttpPut]
    [Route("")]
    public IHttpActionResult Update(int id, BasketItem item) => Ok();
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "update-id", "outcome": "verified", "actual": "From Route" },
    { "kind": "parameter.source", "element": "update-filter", "outcome": "verified", "actual": "From Query" },
    { "kind": "parameter.source", "element": "update-item", "outcome": "verified", "actual": "From Body" },
    { "kind": "parameter.source", "element": "legacy-id", "outcome": "verified", "actual": "From Route" },
    { "kind": "parameter.source", "element": "legacy-item", "outcome": "verified", "actual": "From Body" }
  ]
}
```

## several-routes-the-modelled-one

A Web API 2 action answers two routes, and only the second names `fileName`: by the first, `fileName` comes from the query string, by the second from the route. The diagram shows one route, the first, and binds `fileName` from the query string, as that route does. Traces ESC-SVC-28 (the route template).

```json case
{ "phase": 4, "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R2", "R4"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Rules.Api",
        "elements": [
          { "id": "rules-controller", "type": "Service", "name": "RulesController",
            "stereotypes": { "Http Service Settings": { "Route": "api/rules" } },
            "children": [
              { "id": "run", "type": "Operation", "name": "RunAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "run" } },
                "children": [
                  { "id": "file-name", "type": "Parameter", "name": "fileName", "typeRef": { "type": "string" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Query" } } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Rules", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Rules.Api/Controllers/RulesController.cs
namespace Rules.Api.Controllers;

[RoutePrefix("api/rules")]
public class RulesController : ApiController
{
    [HttpGet]
    [Route("run")]
    [Route("run/{fileName}")]
    public IHttpActionResult RunAsync(string fileName) => Ok();
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "file-name", "outcome": "verified", "actual": "From Query" }
  ]
}
```

## default-not-claimed

`orderId` has no `Parameter Settings`: its Source is `Default`, so the model leaves the binding to the framework and states no source. There is no claim, whatever the code binds it from (the user's decision, 2026-11-13: a parameter the code binds by inference is modelled `Default`, and only a stated Source is checked). Traces ESC-SVC-28 (the model's Default).

```json case
{ "phase": 4, "base": "verified-from-attribute", "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R2", "R30"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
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
              { "id": "get-order", "type": "Operation", "name": "GetOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "{orderId}" } },
                "children": [
                  { "id": "order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" } }
                ] }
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
    { "kind": "parameter.source", "element": "order-id", "absent": true }
  ]
}
```

## contradicted

The model binds `requestId` from the query string, and the code binds it from a header.

```json case
{ "phase": 4, "base": "verified-from-attribute", "kinds": ["parameter.source"], "traces": ["ESC-SVC-28"], "requirements": ["R1", "R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "cancel-order-command", "type": "Command", "name": "CancelOrderCommand", "typeRef": { "type": "bool" },
            "children": [
              { "id": "cancel-order-command-order-number", "type": "DTO-Field", "name": "OrderNumber", "typeRef": { "type": "int" } }
            ] },
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" } },
                "children": [
                  { "id": "request-id", "type": "Parameter", "name": "requestId", "typeRef": { "type": "guid" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Query" } } },
                  { "id": "command", "type": "Parameter", "name": "command", "typeRef": { "element": "cancel-order-command" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                ] }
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
    { "kind": "parameter.source", "element": "request-id", "outcome": "contradicted", "expected": "From Query", "actual": "From Header",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:17" }
  ],
  "findings": [
    { "rule": "claim/parameter.source", "severity": "error", "subject": "request-id", "messageContains": "From Header" }
  ]
}
```

## contradicted-injected

The model has a request Parameter `identityService` bound from the body, but the code takes it with `[FromServices]`: it is injected from the container, not bound from the request, so the model's Parameter is wrong. Traces ESC-SVC-27.

```json case
{ "phase": 4, "base": "verified-from-attribute", "kinds": ["parameter.source"], "traces": ["ESC-SVC-27"], "requirements": ["R1"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "identity-service", "type": "Service", "name": "IdentityService",
            "children": [
              { "id": "get-user-identity", "type": "Operation", "name": "GetUserIdentity", "typeRef": { "type": "string" } }
            ] },
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "get-orders-by-user", "type": "Operation", "name": "GetOrdersByUserAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET" } },
                "children": [
                  { "id": "identity-service-parameter", "type": "Parameter", "name": "identityService", "typeRef": { "element": "identity-service" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                ] }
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

        api.MapGet("/", GetOrdersByUserAsync);

        return api;
    }

    public static async Task<Ok<IEnumerable<OrderSummary>>> GetOrdersByUserAsync(
        [FromServices] IIdentityService identityService,
        [AsParameters] OrderServices services)
    {
        var userId = identityService.GetUserIdentity();
        return TypedResults.Ok(await services.Queries.GetOrdersFromUserAsync(userId));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "identity-service-parameter", "outcome": "contradicted", "expected": "From Body", "actual": "From Services",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:15" }
  ],
  "findings": [
    { "rule": "claim/parameter.source", "severity": "error", "subject": "identity-service-parameter", "messageContains": "From Services" }
  ]
}
```

## blocked-when-endpoint-missing

Nothing maps `CancelOrderAsync`. Its endpoint is contradicted, and its parameters' bindings, which depend on it, are can't verify, `blocked`.

```json case
{ "phase": 4, "base": "verified-from-attribute", "kinds": ["parameter.source", "endpoint.exists"], "cases": ["engine/blocked"], "requirements": ["R5", "R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapGet("{orderId:int}", GetOrderAsync);
        api.MapGet("/", GetOrdersByUserAsync);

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

    public static async Task<Ok<Order>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
    {
        return TypedResults.Ok(await services.Queries.GetOrderAsync(orderId));
    }

    public static async Task<Ok<IEnumerable<OrderSummary>>> GetOrdersByUserAsync(string? status, [AsParameters] OrderServices services)
    {
        var userId = services.IdentityService.GetUserIdentity();
        return TypedResults.Ok(await services.Queries.GetOrdersFromUserAsync(userId, status));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "endpoint.exists", "element": "cancel-order", "outcome": "contradicted", "expected": "present", "actual": "absent" },
    { "kind": "parameter.source", "element": "request-id", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "endpoint.exists" },
    { "kind": "parameter.source", "element": "command", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "endpoint.exists" }
  ],
  "findings": [
    { "rule": "claim/endpoint.exists", "severity": "error", "subject": "cancel-order", "messageContains": "isn't in the code" },
    { "rule": "claim/parameter.source", "count": 0, "note": "Blocked claims have no finding of their own" }
  ]
}
```

## java-sources

Over Spring MVC: `@PathVariable`, `@RequestHeader`, `@RequestBody` and `@RequestParam` are `From Route`, `From Header`, `From Body` and `From Query`. Traces JAV-SVC-09.

```json case
{ "phase": 4, "kinds": ["parameter.source"], "traces": ["JAV-SVC-09"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "cancel-order-input", "type": "DTO", "name": "CancelOrderInput",
            "children": [
              { "id": "cancel-order-input-reason", "type": "DTO-Field", "name": "Reason", "typeRef": { "type": "string" } }
            ] },
          { "id": "order-summary-dto", "type": "DTO", "name": "OrderSummaryDto",
            "children": [
              { "id": "order-summary-dto-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } }
            ] },
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrder",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "/api/orders/{orderId}/cancel" } },
                "children": [
                  { "id": "order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Route" } } },
                  { "id": "request-id", "type": "Parameter", "name": "requestId", "typeRef": { "type": "string" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Header", "Header Name": "x-requestid" } } },
                  { "id": "body", "type": "Parameter", "name": "body", "typeRef": { "element": "cancel-order-input" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
                ] },
              { "id": "get-orders", "type": "Operation", "name": "GetOrders", "typeRef": { "element": "order-summary-dto", "collection": true },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "/api/orders" } },
                "children": [
                  { "id": "status", "type": "Parameter", "name": "status", "typeRef": { "type": "string", "nullable": true },
                    "stereotypes": { "Parameter Settings": { "Source": "From Query" } } }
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
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestHeader;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;
import java.util.UUID;

@RestController
public class OrdersController {
    private final OrderService orders;

    public OrdersController(OrderService orders) {
        this.orders = orders;
    }

    @PostMapping("/api/orders/{orderId}/cancel")
    public ResponseEntity<Void> cancelOrder(
            @PathVariable UUID orderId,
            @RequestHeader("x-requestid") String requestId,
            @RequestBody CancelOrderInput body) {
        orders.cancel(orderId, body.reason());
        return ResponseEntity.noContent().build();
    }

    @GetMapping("/api/orders")
    public List<OrderSummaryDto> getOrders(@RequestParam(required = false) String status) {
        return orders.list(status);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "order-id", "outcome": "verified", "expected": "From Route", "actual": "From Route",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:25" },
    { "kind": "parameter.source", "element": "request-id", "outcome": "verified", "expected": "From Header", "actual": "From Header",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:26" },
    { "kind": "parameter.source", "element": "body", "outcome": "verified", "expected": "From Body", "actual": "From Body",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:27" },
    { "kind": "parameter.source", "element": "status", "outcome": "verified", "expected": "From Query", "actual": "From Query",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:33" }
  ]
}
```

## java-default-not-claimed

The same controller, with `cancelOrder`'s `orderId` and `body` Parameters given no `Parameter Settings`, so their Source is `Default`. The model states no source for either, so neither has a claim, though the code's `@PathVariable` and `@RequestBody` state one (the user's decision, 2026-11-13: only a stated Source is checked; a code-only binding is the opt-in "must be modelled" rule). Traces JAV-SVC-09 (the model's Default).

```json case
{ "phase": 4, "base": "java-sources", "kinds": ["parameter.source"], "traces": ["JAV-SVC-09"], "requirements": ["R2", "R30", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "cancel-order-input", "type": "DTO", "name": "CancelOrderInput",
            "children": [
              { "id": "cancel-order-input-reason", "type": "DTO-Field", "name": "Reason", "typeRef": { "type": "string" } }
            ] },
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrder",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "/api/orders/{orderId}/cancel" } },
                "children": [
                  { "id": "order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } },
                  { "id": "request-id", "type": "Parameter", "name": "requestId", "typeRef": { "type": "string" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Header", "Header Name": "x-requestid" } } },
                  { "id": "body", "type": "Parameter", "name": "body", "typeRef": { "element": "cancel-order-input" } }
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

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "order-id", "absent": true },
    { "kind": "parameter.source", "element": "body", "absent": true }
  ]
}
```

## request-field-bound-by-its-handlers-parameter

A Query with Http Settings states where each field of it comes from in the request, in the field's Parameter Settings. The controller action that dispatches the Query binds the field through its parameter of the field's name, without case (`pageNo` for `PageNo`): its source and the query string name it is read by.

```json case
{ "phase": 4, "kinds": ["parameter.source", "parameter.name"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "get-products", "type": "Query", "name": "GetProductsQuery", "typeRef": { "type": "string" },
            "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/products" } },
            "children": [
              { "id": "get-products-page-no", "type": "DTO-Field", "name": "PageNo", "typeRef": { "type": "int" },
                "stereotypes": { "Parameter Settings": { "Source": "From Query", "Query String Name": "page" } } },
              { "id": "get-products-tenant", "type": "DTO-Field", "name": "Tenant", "typeRef": { "type": "string" },
                "stereotypes": { "Parameter Settings": { "Source": "From Header", "Header Name": "X-Tenant" } } }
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

```csharp file src/Application/Products/GetProductsQuery.cs
using MediatR;

namespace Shop.Application.Products;

public class GetProductsQuery : IRequest<string>
{
    public GetProductsQuery(int pageNo, string tenant)
    {
        PageNo = pageNo;
        Tenant = tenant;
    }

    public int PageNo { get; set; }
    public string Tenant { get; set; }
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

    [HttpGet("api/products")]
    public async Task<ActionResult<string>> GetProducts([FromQuery(Name = "page")] int pageNo, [FromHeader(Name = "X-Tenant")] string tenant, CancellationToken cancellationToken = default)
    {
        return Ok(await _mediator.Send(new GetProductsQuery(pageNo, tenant), cancellationToken));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "get-products-page-no", "outcome": "verified", "expected": "From Query", "actual": "From Query", "at": "src/Api/Controllers/ProductsController.cs:18" },
    { "kind": "parameter.name", "element": "get-products-page-no", "outcome": "verified", "expected": "page", "actual": "page" },
    { "kind": "parameter.source", "element": "get-products-tenant", "outcome": "verified", "expected": "From Header", "actual": "From Header" },
    { "kind": "parameter.name", "element": "get-products-tenant", "outcome": "verified", "expected": "X-Tenant", "actual": "X-Tenant" }
  ],
  "findings": [
    { "rule": "engine/noVocabulary", "count": 0 }
  ]
}
```

## request-field-bound-elsewhere

The action binds the page number from a header, under another name. The field's source is contradicted, and so is its query string name: the name the code binds it by is the header's, `X-Page`.

```json case
{ "phase": 4, "base": "request-field-bound-by-its-handlers-parameter", "kinds": ["parameter.source", "parameter.name"], "requirements": ["R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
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

    [HttpGet("api/products")]
    public async Task<ActionResult<string>> GetProducts([FromHeader(Name = "X-Page")] int pageNo, [FromHeader(Name = "X-Tenant")] string tenant, CancellationToken cancellationToken = default)
    {
        return Ok(await _mediator.Send(new GetProductsQuery(pageNo, tenant), cancellationToken));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "get-products-page-no", "outcome": "contradicted", "expected": "From Query", "actual": "From Header" },
    { "kind": "parameter.name", "element": "get-products-page-no", "outcome": "contradicted", "expected": "page", "actual": "X-Page" },
    { "kind": "parameter.source", "element": "get-products-tenant", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/parameter.source", "severity": "error", "subject": "get-products-page-no" }
  ]
}
```

## request-taken-whole-from-the-body

The action takes the Command itself, from the body, and its fields come with it: a field the model says is From Body is bound where the parameter that is the whole request is.

```json case
{ "phase": 4, "kinds": ["parameter.source"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "create-product", "type": "Command", "name": "CreateProductCommand",
            "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "api/products" } },
            "children": [
              { "id": "create-product-name", "type": "DTO-Field", "name": "Name", "typeRef": { "type": "string" },
                "stereotypes": { "Parameter Settings": { "Source": "From Body" } } }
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

```csharp file src/Application/Products/CreateProductCommand.cs
using MediatR;

namespace Shop.Application.Products;

public class CreateProductCommand : IRequest
{
    public string Name { get; set; } = "";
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

    [HttpPost("api/products")]
    public async Task<ActionResult> CreateProduct([FromBody] CreateProductCommand command, CancellationToken cancellationToken = default)
    {
        await _mediator.Send(command, cancellationToken);
        return Created();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "create-product-name", "outcome": "verified", "expected": "From Body", "actual": "From Body", "at": "src/Api/Controllers/ProductsController.cs:18" }
  ]
}
```

## request-field-bound-by-a-minimal-api-lambda

A Minimal API lambda dispatches the Query, binding its field from the query string under the name the model gives.

```json case
{ "phase": 4, "kinds": ["parameter.source", "parameter.name"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "get-products", "type": "Query", "name": "GetProductsQuery", "typeRef": { "type": "string" },
            "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "api/products" } },
            "children": [
              { "id": "get-products-page-no", "type": "DTO-Field", "name": "PageNo", "typeRef": { "type": "int" },
                "stereotypes": { "Parameter Settings": { "Source": "From Query", "Query String Name": "page" } } }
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

```csharp file src/Application/Products/GetProductsQuery.cs
using MediatR;

namespace Shop.Application.Products;

public class GetProductsQuery : IRequest<string>
{
    public GetProductsQuery(int pageNo)
    {
        PageNo = pageNo;
    }

    public int PageNo { get; set; }
}
```

```csharp file src/Api/Endpoints/ProductEndpoints.cs
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Products;

namespace Shop.Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/products");

        group.MapGet("", async ([FromQuery(Name = "page")] int pageNo, ISender sender) => await sender.Send(new GetProductsQuery(pageNo)));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.source", "element": "get-products-page-no", "outcome": "verified", "expected": "From Query", "actual": "From Query" },
    { "kind": "parameter.name", "element": "get-products-page-no", "outcome": "verified", "expected": "page", "actual": "page" }
  ]
}
```
