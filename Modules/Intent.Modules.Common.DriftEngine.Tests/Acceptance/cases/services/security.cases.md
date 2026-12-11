# security

Whether an endpoint is secured: `Secured`, `Unsecured` or `None`, from the `Secured` and `Unsecured` stereotypes on the Operation or inherited from its Service, against the code's authorization: `RequireAuthorization` and `AllowAnonymous` on a group or an endpoint, `[Authorize]` and `[AllowAnonymous]` on a class or a method, Spring's `@PreAuthorize`, or a Blazor page's `@attribute [Authorize]`. `security` is `stated: always`: an endpoint whose code says nothing about authorization states `None`, so it can verify or contradict from silence.

The fixtures adapt eShopCustom's `Ordering.API` (`OrdersApi.cs`, `Program.cs`), its `Basket.API` gRPC service and `WebApp` pages, and the Java spike's `OrdersController`.

## verified-on-group

The Service is `Secured`, and its Operations inherit it. The router's group calls `RequireAuthorization()`, and each endpoint inherits that from its group, so `CancelOrderAsync` reads `Secured` at the group. Traces ESC-SVC-15.

```json case
{ "phase": 4, "kinds": ["security"], "traces": ["ESC-SVC-15"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" }, "Secured": {} },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" } } },
              { "id": "get-order", "type": "Operation", "name": "GetOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "{orderId}" } },
                "children": [
                  { "id": "get-order-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" } }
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
        var api = app.MapGroup("api/orders").RequireAuthorization();

        api.MapPut("/cancel", CancelOrderAsync);
        api.MapGet("{orderId:int}", GetOrderAsync);

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }

    public static async Task<Ok<Order>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
    {
        return TypedResults.Ok(await services.Queries.GetOrderAsync(orderId));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "cancel-order", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:7" },
    { "kind": "security", "element": "get-order", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:7" }
  ]
}
```

## verified-chained-in-program

As in eShopCustom, the router's group has no authorization of its own: `Program.cs` chains `.RequireAuthorization()` on the call to `MapOrdersApiV1()`, which returns the group, so the requirement applies to the group and every endpoint in it. The reading is located in `Program.cs`. Traces ESC-SVC-14.

```json case
{ "phase": 4, "base": "verified-on-group", "kinds": ["security"], "traces": ["ESC-SVC-14"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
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

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }

    public static async Task<Ok<Order>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
    {
        return TypedResults.Ok(await services.Queries.GetOrderAsync(orderId));
    }
}
```

```csharp file src/Ordering.API/Program.cs
var builder = WebApplication.CreateBuilder(args);

builder.AddApplicationServices();

var app = builder.Build();

var orders = app.NewVersionedApi("Orders");

orders.MapOrdersApiV1().RequireAuthorization();

app.Run();
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "cancel-order", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/Ordering.API/Program.cs:9" }
  ]
}
```

## verified-unsecured-endpoint

`GetOrderAsync` is `Unsecured` in the model, overriding its Service, and its endpoint calls `.AllowAnonymous()`, overriding its group. `CancelOrderAsync` still inherits `Secured` from both. Traces ESC-SVC-15.

```json case
{ "phase": 4, "base": "verified-on-group", "kinds": ["security"], "traces": ["ESC-SVC-15"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" }, "Secured": {} },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" } } },
              { "id": "get-order", "type": "Operation", "name": "GetOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "{orderId}" }, "Unsecured": {} },
                "children": [
                  { "id": "get-order-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" } }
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
        var api = app.MapGroup("api/orders").RequireAuthorization();

        api.MapPut("/cancel", CancelOrderAsync);
        api.MapGet("{orderId:int}", GetOrderAsync).AllowAnonymous();

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }

    public static async Task<Ok<Order>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
    {
        return TypedResults.Ok(await services.Queries.GetOrderAsync(orderId));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "get-order", "outcome": "verified", "expected": "Unsecured", "actual": "Unsecured",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:10" },
    { "kind": "security", "element": "cancel-order", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:7" }
  ]
}
```

## contradicted-not-secured

The model secures the Service, and nothing in the code requires authorization: no group call, no endpoint call, nothing chained in `Program.cs`. Saying nothing states `None`, so the claim is contradicted from silence. Traces ESC-SVC-15.

```json case
{ "phase": 4, "base": "verified-on-group", "kinds": ["security"], "traces": ["ESC-SVC-15"], "requirements": ["R1", "R3"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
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

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }

    public static async Task<Ok<Order>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
    {
        return TypedResults.Ok(await services.Queries.GetOrderAsync(orderId));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "cancel-order", "outcome": "contradicted", "expected": "Secured", "actual": "None", "fromSilence": true }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "subject": "cancel-order", "messageContains": "None" }
  ]
}
```

## contradicted-code-secures-unmodelled-endpoint

The other direction. Only `CancelOrderAsync` is `Secured` in the model; `GetOrderAsync` has neither stereotype, on itself or its Service, so the model says it is `None`. The code requires authorization on both endpoints, so `GetOrderAsync` is contradicted. Traces ESC-SVC-15.

```json case
{ "phase": 4, "base": "verified-on-group", "kinds": ["security"], "traces": ["ESC-SVC-15"], "requirements": ["R1"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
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
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" }, "Secured": {} } },
              { "id": "get-order", "type": "Operation", "name": "GetOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "{orderId}" } },
                "children": [
                  { "id": "get-order-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" } }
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

        api.MapPut("/cancel", CancelOrderAsync).RequireAuthorization();
        api.MapGet("{orderId:int}", GetOrderAsync).RequireAuthorization();

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }

    public static async Task<Ok<Order>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
    {
        return TypedResults.Ok(await services.Queries.GetOrderAsync(orderId));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "cancel-order", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:9" },
    { "kind": "security", "element": "get-order", "outcome": "contradicted", "expected": "None", "actual": "Secured",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:10" }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "subject": "get-order" }
  ]
}
```

## verified-none-from-silence

The same model, and only `CancelOrderAsync`'s endpoint requires authorization. `GetOrderAsync`'s code says nothing, which states `None`, as the model does: verified from silence.

```json case
{ "phase": 4, "base": "contradicted-code-secures-unmodelled-endpoint", "kinds": ["security"], "requirements": ["R3"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync).RequireAuthorization();
        api.MapGet("{orderId:int}", GetOrderAsync);

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }

    public static async Task<Ok<Order>> GetOrderAsync(int orderId, [AsParameters] OrderServices services)
    {
        return TypedResults.Ok(await services.Queries.GetOrderAsync(orderId));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "get-order", "outcome": "verified", "expected": "None", "actual": "None", "fromSilence": true }
  ],
  "findings": [
    { "rule": "claim/security", "subject": "get-order", "count": 0 }
  ]
}
```

## no-rule

Only the core and Services packs are active, so nothing reads how an endpoint is secured. Every security claim is can't verify, `noRule`, never a silent skip (principle 2). They share that one cause, so they are one error naming both operations, not one each.

```json case
{ "phase": 1, "base": "verified-on-group", "kinds": ["security"], "cases": ["engine/noRule"], "requirements": ["R5"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "cancel-order", "outcome": "cantVerify", "reason": "noRule" }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "messageContains": "Security can't be verified for 2 Operations (noRule). There's no rule" },
    { "rule": "claim/security", "severity": "error", "messageContains": "`OrdersApi.CancelOrderAsync`" }
  ]
}
```

## grpc-class-and-override

eShopCustom's gRPC services carry its own `gRPC Service` stereotype, which no stock pack knows, so the house pack brings vocabulary for their Operations, and its module's claim reader (`house.readers`) reads them, since ASP.NET Core's reads only controllers and Minimal APIs: `[AllowAnonymous]` or `[Authorize]` on the method, else inherited from the class, else `None`. The class is `[Authorize]`, and `GetBasket` overrides it with `[AllowAnonymous]`; the model secures the Service and marks `GetBasket` `Unsecured`. Traces ESC-SVC-16, its attribute part: a `.RequireAuthorization()` chained on `MapGrpcService<BasketService>()` in another file needs a cross-file rule (a plug-in, as for ESC-SVC-14) that no stock pack declares for gRPC, so it isn't shown here.

```json case
{ "phase": 4, "kinds": ["security"], "traces": ["ESC-SVC-16"], "requirements": ["R2", "R28", "R46"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "house.eshop", "house.readers"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Basket.API",
        "elements": [
          { "id": "basket-service", "type": "Service", "name": "BasketService",
            "stereotypes": { "gRPC Service": {}, "Secured": {} },
            "children": [
              { "id": "get-basket", "type": "Operation", "name": "GetBasket",
                "stereotypes": { "Unsecured": {} } },
              { "id": "update-basket", "type": "Operation", "name": "UpdateBasket" }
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

```json pack
{
  "id": "house.eshop",
  "version": "1.0.0",
  "requires": [{ "id": "intent.services", "version": "^1.0.0" }],
  "languages": ["csharp"],
  "designers": ["Services"],
  "vocabulary": {
    "Services": {
      "entries": [
        {
          "kind": "security",
          "for": { "element": "Operation", "where": "parent.hasStereotype('gRPC Service')" },
          "value": "if(hasStereotype('Unsecured'), 'Unsecured', if(hasStereotype('Secured') || parent.hasStereotype('Secured'), 'Secured', 'None'))",
          "bindings": { "Service": "parent.name", "Operation": "name" },
          "own": ["Operation"],
          "source": "the Secured and Unsecured stereotypes on the gRPC Service and its Operation"
        }
      ]
    }
  }
}
```

```csharp file src/Basket.API/Grpc/BasketService.cs
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;

namespace eShop.Basket.API.Grpc;

[Authorize]
public class BasketService(IBasketRepository repository) : Basket.BasketBase
{
    [AllowAnonymous]
    public override async Task<CustomerBasketResponse> GetBasket(GetBasketRequest request, ServerCallContext context)
    {
        var data = await repository.GetBasketAsync(context.GetUserIdentity());
        return MapToCustomerBasketResponse(data);
    }

    public override async Task<CustomerBasketResponse> UpdateBasket(UpdateBasketRequest request, ServerCallContext context)
    {
        var response = await repository.UpdateBasketAsync(MapToCustomerBasket(context.GetUserIdentity(), request));
        return MapToCustomerBasketResponse(response);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "get-basket", "outcome": "verified", "expected": "Unsecured", "actual": "Unsecured",
      "at": "src/Basket.API/Grpc/BasketService.cs:9" },
    { "kind": "security", "element": "update-basket", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/Basket.API/Grpc/BasketService.cs:6" }
  ]
}
```

## grpc-stock

eShop's Basket API serves a gRPC service, which ASP.NET Core secures as it does any endpoint, and the stock gRPC stack (`intent.grpc`) reads it with no house pack: the Services designer's Secured and Unsecured on an Operation no HTTP setting exposes, else its Service's, else `None`. `GetBasket` is `[AllowAnonymous]`; `UpdateBasket` rejects a caller that isn't authenticated through its class's `ThrowNotAuthenticated()`, which throws an `RpcException` with `StatusCode.Unauthenticated`, and `DeleteBasket` throws it itself. `OrderingService` has none of that, but its `MapGrpcService<OrderingService>()` is chained with `RequireAuthorization("Ordering")`, which secures every rpc with that policy. A Service that is no gRPC service and no HTTP setting exposes (`PricingService`, called in process) states nothing: its claim is blocked, with no finding, though the app serves HTTP endpoints too (`MapGet("/hc", ...)`), so ASP.NET Core's reader is active and, as in a real run, asked first: it answers only for an operation an HTTP setting exposes.

```json case
{ "phase": 4, "kinds": ["security", "security.policy"], "requirements": ["R2", "R28"], "packs": ["intent.core", "intent.services", "intent.grpc", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Basket.API",
        "elements": [
          { "id": "basket-service", "type": "Service", "name": "BasketService",
            "children": [
              { "id": "get-basket", "type": "Operation", "name": "GetBasket", "stereotypes": { "Unsecured": {} } },
              { "id": "update-basket", "type": "Operation", "name": "UpdateBasket", "stereotypes": { "Secured": {} } },
              { "id": "delete-basket", "type": "Operation", "name": "DeleteBasket", "stereotypes": { "Secured": {} } }
            ] },
          { "id": "ordering-service", "type": "Service", "name": "OrderingService", "stereotypes": { "Secured": { "Policy": "Ordering" } },
            "children": [
              { "id": "get-orders", "type": "Operation", "name": "GetOrders" }
            ] },
          { "id": "pricing-service", "type": "Service", "name": "PricingService", "stereotypes": { "Secured": {} },
            "children": [
              { "id": "price", "type": "Operation", "name": "Price" }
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

```csharp file src/Basket.API/Grpc/BasketService.cs
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;

namespace eShop.Basket.API.Grpc;

public class BasketService : Basket.BasketBase
{
    [AllowAnonymous]
    public override Task<CustomerBasketResponse> GetBasket(GetBasketRequest request, ServerCallContext context) =>
        Task.FromResult(new CustomerBasketResponse());

    public override Task<CustomerBasketResponse> UpdateBasket(UpdateBasketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(context.Peer))
        {
            ThrowNotAuthenticated();
        }

        return Task.FromResult(new CustomerBasketResponse());
    }

    public override Task<DeleteBasketResponse> DeleteBasket(DeleteBasketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(context.Peer))
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "The caller is not authenticated."));
        }

        return Task.FromResult(new DeleteBasketResponse());
    }

    private static void ThrowNotAuthenticated() => throw new RpcException(new Status(StatusCode.Unauthenticated, "The caller is not authenticated."));
}
```

```csharp file src/Basket.API/Grpc/OrderingService.cs
using Grpc.Core;

namespace eShop.Basket.API.Grpc;

public class OrderingService : Ordering.OrderingBase
{
    public override Task<OrdersResponse> GetOrders(OrdersRequest request, ServerCallContext context) =>
        Task.FromResult(new OrdersResponse());
}
```

```csharp file src/Basket.API/Services/PricingService.cs
namespace eShop.Basket.API.Services;

public class PricingService
{
    public decimal Price(decimal amount) => amount;
}
```

```csharp file src/Basket.API/Program.cs
using eShop.Basket.API.Grpc;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGrpcService<BasketService>();
app.MapGrpcService<OrderingService>().RequireAuthorization("Ordering");
app.MapGet("/hc", () => "ok");

app.Run();
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "get-basket", "outcome": "verified", "expected": "Unsecured", "actual": "Unsecured", "at": "src/Basket.API/Grpc/BasketService.cs:8" },
    { "kind": "security", "element": "update-basket", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/Basket.API/Grpc/BasketService.cs:16" },
    { "kind": "security", "element": "delete-basket", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/Basket.API/Grpc/BasketService.cs:26" },
    { "kind": "security", "element": "get-orders", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/Basket.API/Program.cs:7" },
    { "kind": "security.policy", "element": "get-orders", "outcome": "verified", "expected": "Ordering", "actual": "Ordering" },
    { "kind": "member.exists", "element": "price", "outcome": "verified", "at": "src/Basket.API/Services/PricingService.cs:5" },
    { "kind": "security", "element": "price", "outcome": "cantVerify", "reason": "blocked" }
  ],
  "findings": [
    { "rule": "claim/security", "count": 0 }
  ]
}
```

## grpc-stock-no-longer-rejects

A planted drift: `UpdateBasket` stops rejecting a caller that isn't authenticated, so nothing secures it while the model says it is Secured. One finding.

```json case
{ "phase": 4, "base": "grpc-stock", "kinds": ["security"], "requirements": ["R3", "R14"], "packs": ["intent.core", "intent.services", "intent.grpc", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Basket.API/Grpc/BasketService.cs
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;

namespace eShop.Basket.API.Grpc;

public class BasketService : Basket.BasketBase
{
    [AllowAnonymous]
    public override Task<CustomerBasketResponse> GetBasket(GetBasketRequest request, ServerCallContext context) =>
        Task.FromResult(new CustomerBasketResponse());

    public override Task<CustomerBasketResponse> UpdateBasket(UpdateBasketRequest request, ServerCallContext context)
    {
        return Task.FromResult(new CustomerBasketResponse());
    }

    public override Task<DeleteBasketResponse> DeleteBasket(DeleteBasketRequest request, ServerCallContext context)
    {
        if (string.IsNullOrEmpty(context.Peer))
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, "The caller is not authenticated."));
        }

        return Task.FromResult(new DeleteBasketResponse());
    }

    private static void ThrowNotAuthenticated() => throw new RpcException(new Status(StatusCode.Unauthenticated, "The caller is not authenticated."));
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "update-basket", "outcome": "contradicted", "expected": "Secured", "actual": "None" },
    { "kind": "security", "element": "delete-basket", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "subject": "update-basket" }
  ]
}
```

## blazor-page-authorize

A Blazor page is secured if and only if it is `[Authorize]`. The `intent.ui` pack gives the User Interface designer's vocabulary for a component's `Secured` stereotype, and the Blazor reader reads the `.razor` file's `@attribute [Authorize]`; a page without it states `None`. The `Orders` page is `Secured` and its file has the attribute. Traces ESC-FE-14.

```json case
{ "phase": 4, "kinds": ["security"], "traces": ["ESC-FE-14"], "requirements": ["R2", "R28", "R38"], "packs": ["intent.core", "intent.services", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "WebApp",
        "elements": [
          { "id": "pages", "type": "Folder", "name": "Pages",
            "children": [
              { "id": "orders-page", "type": "Component", "name": "Orders",
                "stereotypes": { "Page": { "Route": "/user/orders" }, "Secured": {} } },
              { "id": "catalog-page", "type": "Component", "name": "Catalog",
                "stereotypes": { "Page": { "Route": "/" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "WebApp", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```razor file src/WebApp/Components/Pages/Orders.razor
@page "/user/orders"
@attribute [Authorize]
@inject OrderingService OrderingService

<PageTitle>Orders | AdventureWorks</PageTitle>

<h1>Orders</h1>
```

```razor file src/WebApp/Components/Pages/Catalog.razor
@page "/"
@inject CatalogService CatalogService

<PageTitle>AdventureWorks</PageTitle>

<h1>Ready for a new adventure?</h1>
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "orders-page", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/WebApp/Components/Pages/Orders.razor:2" },
    { "kind": "security", "element": "catalog-page", "outcome": "verified", "expected": "None", "actual": "None", "fromSilence": true }
  ]
}
```

## blazor-page-authorize-unmodelled

The `Catalog` page gains `@attribute [Authorize]`, and the model doesn't secure it: the "only if" half, contradicted. Traces ESC-FE-14.

```json case
{ "phase": 4, "base": "blazor-page-authorize", "kinds": ["security"], "traces": ["ESC-FE-14"], "requirements": ["R1"], "packs": ["intent.core", "intent.services", "intent.ui"], "language": "csharp" }
```

```razor file src/WebApp/Components/Pages/Catalog.razor
@page "/"
@attribute [Authorize]
@inject CatalogService CatalogService

<PageTitle>AdventureWorks</PageTitle>

<h1>Ready for a new adventure?</h1>
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "catalog-page", "outcome": "contradicted", "expected": "None", "actual": "Secured",
      "at": "src/WebApp/Components/Pages/Catalog.razor:2" }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "subject": "catalog-page" }
  ]
}
```

## java-pre-authorize

Over Spring MVC, the controller's `@PreAuthorize("isAuthenticated()")` secures every method, and `getOrderById`'s own `@PreAuthorize("permitAll()")` overrides it. The model secures the Service and marks `GetOrderById` `Unsecured`. Traces JAV-SVC-13.

```json case
{ "phase": 4, "kinds": ["security"], "traces": ["JAV-SVC-13"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "stereotypes": { "Secured": {} },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrder",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "/api/orders/{orderId}/cancel" } },
                "children": [
                  { "id": "cancel-order-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } }
                ] },
              { "id": "get-order-by-id", "type": "Operation", "name": "GetOrderById",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "/api/orders/{orderId}" }, "Unsecured": {} },
                "children": [
                  { "id": "get-order-by-id-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } }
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
import org.springframework.security.access.prepost.PreAuthorize;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
@PreAuthorize("isAuthenticated()")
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

    @GetMapping("/api/orders/{orderId}")
    @PreAuthorize("permitAll()")
    public OrderDto getOrderById(@PathVariable UUID orderId) {
        return orders.getById(orderId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "cancel-order", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:13" },
    { "kind": "security", "element": "get-order-by-id", "outcome": "verified", "expected": "Unsecured", "actual": "Unsecured",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:28" }
  ]
}
```

## mvc-view-has-no-security

An MVC view carries no authorization of its own: the action that renders it does, and the Services model states that on the controller's Operation. So the MVC reader (`intent.mvc`) reads every view's security as `None`, and the grants page, which only the `[Authorize]` `GrantsController` renders, is still `None`: the action's attribute isn't the view's. A Razor Page is its own endpoint, so its `@attribute [Authorize]` (or its page model's) secures it.

```json case
{ "phase": 4, "kinds": ["security"], "requirements": ["R2", "R28", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Identity.API", "type": "User Interface Package",
        "elements": [
          { "id": "grants", "type": "Page", "name": "Index", "stereotypes": { "Page": { } } },
          { "id": "diagnostics", "type": "Page", "name": "Diagnostics", "stereotypes": { "Page": { }, "Secured": { } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```xml file src/Identity.API/Identity.API.csproj
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```csharp file src/Identity.API/Program.cs
var app = WebApplication.CreateBuilder(args).Build();
app.MapDefaultControllerRoute();
app.MapRazorPages();
app.Run();
```

```csharp file src/Identity.API/Quickstart/GrantsController.cs
namespace Identity.API.Quickstart;

[Authorize]
public class GrantsController : Controller
{
    public IActionResult Index() => View();
}
```

```cshtml file src/Identity.API/Views/Grants/Index.cshtml
<h1>Client Application Permissions</h1>
```

```cshtml file src/Identity.API/Pages/Diagnostics.cshtml
@page
@attribute [Authorize]
<h1>Authentication Cookie</h1>
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "grants", "outcome": "verified", "expected": "None", "actual": "None", "at": "src/Identity.API/Views/Grants/Index.cshtml:1" },
    { "kind": "security", "element": "diagnostics", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/Identity.API/Pages/Diagnostics.cshtml:2" }
  ],
  "noOtherFindings": true
}
```

## mvc-view-secured-in-model

A planted drift: the model secures the grants page, as its action is. The view states no security, so one finding, saying where the model states it instead.

```json case
{ "phase": 4, "base": "mvc-view-has-no-security", "kinds": ["security"], "requirements": ["R14"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Identity.API", "type": "User Interface Package",
        "elements": [
          { "id": "grants", "type": "Page", "name": "Index", "stereotypes": { "Page": { }, "Secured": { } } },
          { "id": "diagnostics", "type": "Page", "name": "Diagnostics", "stereotypes": { "Page": { }, "Secured": { } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "grants", "outcome": "contradicted", "expected": "Secured", "actual": "None" }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "subject": "grants", "messageContains": "An MVC view carries no authorization of its own: the controller action that renders it does, and the Services model states it on that operation. Leave the view's security unset." }
  ],
  "noOtherFindings": true
}
```

## maui-view-has-no-security

A .NET MAUI view carries no authorization of its own (`intent.maui`): the app decides what to show, and the API it calls secures its operations. A page and a component the model leaves unsecured verify as `None`.

```json case
{ "phase": 4, "kinds": ["security"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "orders", "type": "Page", "name": "OrdersView", "stereotypes": { "Page": { } } },
          { "id": "badge", "type": "Component", "name": "BadgeView" }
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

```xml file src/Shop/Views/OrdersView.xaml
<ContentPage x:Class="Shop.Views.OrdersView"
             xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:views="clr-namespace:Shop.Views">
    <views:BadgeView />
</ContentPage>
```

```csharp file src/Shop/Views/OrdersView.xaml.cs
namespace Shop.Views;

public partial class OrdersView : ContentPage
{
}

public class BadgeView : ContentView
{
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "orders", "outcome": "verified", "expected": "None", "actual": "None", "at": "src/Shop/Views/OrdersView.xaml:1" },
    { "kind": "security", "element": "badge", "outcome": "verified", "expected": "None", "actual": "None", "at": "src/Shop/Views/OrdersView.xaml.cs:7" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## maui-secured-view

The model secures the orders page, which no MAUI view can state: one finding, saying to leave its security unset.

```json case
{ "phase": 4, "base": "maui-view-has-no-security", "kinds": ["security"], "requirements": ["R3", "R14"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "orders", "type": "Page", "name": "OrdersView", "stereotypes": { "Page": { }, "Secured": { } } },
          { "id": "badge", "type": "Component", "name": "BadgeView" }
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

```json expect
{
  "claims": [
    { "kind": "security", "element": "orders", "outcome": "contradicted", "expected": "Secured", "actual": "None" }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "subject": "orders", "messageContains": "A MAUI view carries no authorization of its own: the app decides what to show, and the API it calls secures its operations. Leave the element's security unset." }
  ],
  "noOtherFindings": true
}
```

## global-authorize-filter

A global `AuthorizeFilter` in MVC's filters secures every controller action that says nothing itself, as ASP.NET Core applies it; `[AllowAnonymous]` still opens one. From an adopted application's `Startup` (`opt.Filters.Add(new AuthorizeFilter(policy))` in `AddMvc`).

```json case
{ "phase": 4, "kinds": ["security"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Api",
        "elements": [
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "get-orders", "type": "Operation", "name": "GetOrders",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "" }, "Secured": {} } },
              { "id": "get-catalog", "type": "Operation", "name": "GetCatalog",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "catalog" }, "Unsecured": {} } }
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

```csharp file src/Api/Program.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers(options =>
{
    var policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.Filters.Add(new AuthorizeFilter(policy));
});

var app = builder.Build();
app.MapControllers();
app.Run();
```

```csharp file src/Api/Controllers/OrdersController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    [HttpGet]
    public IActionResult GetOrders() => Ok();

    [HttpGet("catalog")]
    [AllowAnonymous]
    public IActionResult GetCatalog() => Ok();
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "get-orders", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/Api/Program.cs:8" },
    { "kind": "security", "element": "get-catalog", "outcome": "verified", "expected": "Unsecured", "actual": "Unsecured", "at": "src/Api/Controllers/OrdersController.cs:14" }
  ],
  "findings": [
    { "rule": "claim/security", "count": 0 }
  ]
}
```

## global-authorize-filter-removed

Without the global filter, the action that says nothing is unsecured, which the model's Secured contradicts.

```json case
{ "phase": 4, "base": "global-authorize-filter", "kinds": ["security"], "requirements": ["R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Api/Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers();
app.Run();
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "get-orders", "outcome": "contradicted", "expected": "Secured", "actual": "None" },
    { "kind": "security", "element": "get-catalog", "outcome": "verified", "actual": "Unsecured" }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "subject": "get-orders" }
  ]
}
```

## controllers-mapping-requires-authorization

`RequireAuthorization()` chained on the controllers' mapping secures every controller action the same way, and the authorization fallback policy secures any endpoint that states no authorization of its own.

```json case
{ "phase": 4, "base": "global-authorize-filter", "kinds": ["security"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Api/Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();

var app = builder.Build();
app.MapControllers().RequireAuthorization();
app.Run();
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "get-orders", "outcome": "verified", "actual": "Secured", "at": "src/Api/Program.cs:5" },
    { "kind": "security", "element": "get-catalog", "outcome": "verified", "actual": "Unsecured" }
  ],
  "findings": [
    { "rule": "claim/security", "count": 0 }
  ]
}
```

## authorization-fallback-policy

The authorization `FallbackPolicy` applies to an endpoint that states no authorization of its own.

```json case
{ "phase": 4, "base": "global-authorize-filter", "kinds": ["security"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Api/Program.cs
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

var app = builder.Build();
app.MapControllers();
app.Run();
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "get-orders", "outcome": "verified", "actual": "Secured", "at": "src/Api/Program.cs:7" },
    { "kind": "security", "element": "get-catalog", "outcome": "verified", "actual": "Unsecured" }
  ],
  "findings": [
    { "rule": "claim/security", "count": 0 }
  ]
}
```

## java-central-security-rules

Over Spring MVC, a Spring Boot app (a Spring modular monolith's `WebSecurityConfig`) secures its endpoints centrally: `http.authorizeHttpRequests(r -> r.requestMatchers(publicPaths).permitAll().requestMatchers("/admin/**").hasRole("ADMIN").requestMatchers(HttpMethod.GET, "/products").permitAll()...anyRequest().authenticated())`, where `publicPaths` is a local `String[]`. Spring Security decides a request by the first rule that matches its verb and path, so a handler with no security annotation of its own is `Unsecured` (`/registration`, `GET /products`), `Secured` with role `ADMIN` (`/admin/products/{page}`), or `Secured` by the last rule (`/orders`). An annotation on the handler still decides it: `@PreAuthorize("hasRole('ADMIN')")` on `POST /products` overrides the rules.

```json case
{ "phase": 4, "kinds": ["security", "security.roles"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "BookStore",
        "elements": [
          { "id": "registration", "type": "Service", "name": "RegistrationController", "stereotypes": { "Unsecured": {} },
            "children": [
              { "id": "show-registration", "type": "Operation", "name": "showRegistration", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "registration" } } }
            ] },
          { "id": "products", "type": "Service", "name": "ProductController",
            "children": [
              { "id": "list-products", "type": "Operation", "name": "listProducts", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "products" }, "Unsecured": {} } },
              { "id": "create-product", "type": "Operation", "name": "createProduct", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "products" }, "Secured": { "Roles": "ADMIN" } } }
            ] },
          { "id": "admin", "type": "Service", "name": "AdminProductController", "stereotypes": { "Secured": { "Roles": "ADMIN" } },
            "children": [
              { "id": "admin-products", "type": "Operation", "name": "showProducts", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "products/{page}" } },
                "children": [
                  { "id": "admin-products-page", "type": "Parameter", "name": "page", "typeRef": { "type": "int" } }
                ] }
            ] },
          { "id": "orders", "type": "Service", "name": "OrderController", "stereotypes": { "Secured": {} },
            "children": [
              { "id": "show-orders", "type": "Operation", "name": "showOrders", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "orders" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "BookStore", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/bookstore/config/WebSecurityConfig.java
package com.bookstore.config;

import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.http.HttpMethod;
import org.springframework.security.config.annotation.web.builders.HttpSecurity;
import org.springframework.security.web.SecurityFilterChain;

@Configuration
class WebSecurityConfig {
    @Bean
    SecurityFilterChain securityFilterChain(HttpSecurity http) throws Exception {
        String[] publicPaths = {
            "/error",
            "/webjars/**",
            "/login",
            "/registration"
        };
        http.securityMatcher("/**");

        http.authorizeHttpRequests(r -> r.requestMatchers(publicPaths)
                .permitAll()
                .requestMatchers("/admin/**")
                .hasRole("ADMIN")
                .requestMatchers(HttpMethod.GET, "/products")
                .permitAll()
                .anyRequest()
                .authenticated());

        return http.build();
    }
}
```

```java file src/main/java/com/bookstore/web/RegistrationController.java
package com.bookstore.web;

import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.GetMapping;

@Controller
class RegistrationController {
    @GetMapping("/registration")
    String showRegistration() {
        return "registration";
    }
}
```

```java file src/main/java/com/bookstore/web/ProductController.java
package com.bookstore.web;

import org.springframework.security.access.prepost.PreAuthorize;
import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PostMapping;

@Controller
class ProductController {
    @GetMapping("/products")
    String listProducts() {
        return "products";
    }

    @PostMapping("/products")
    @PreAuthorize("hasRole('ADMIN')")
    String createProduct() {
        return "redirect:/products";
    }
}
```

```java file src/main/java/com/bookstore/web/AdminProductController.java
package com.bookstore.web;

import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RequestMapping;

@Controller
@RequestMapping("/admin")
class AdminProductController {
    @GetMapping("/products/{page}")
    String showProducts(@PathVariable int page) {
        return "admin/products";
    }
}
```

```java file src/main/java/com/bookstore/web/OrderController.java
package com.bookstore.web;

import org.springframework.stereotype.Controller;
import org.springframework.web.bind.annotation.GetMapping;

@Controller
class OrderController {
    @GetMapping("/orders")
    String showOrders() {
        return "orders";
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "show-registration", "outcome": "verified", "expected": "Unsecured", "actual": "Unsecured", "at": "src/main/java/com/bookstore/config/WebSecurityConfig.java:21" },
    { "kind": "security", "element": "list-products", "outcome": "verified", "expected": "Unsecured", "actual": "Unsecured" },
    { "kind": "security", "element": "create-product", "outcome": "verified", "expected": "Secured", "actual": "Secured", "at": "src/main/java/com/bookstore/web/ProductController.java:16" },
    { "kind": "security", "element": "admin-products", "outcome": "verified", "expected": "Secured", "actual": "Secured" },
    { "kind": "security.roles", "element": "admin-products", "outcome": "verified", "expected": "ADMIN", "actual": "ADMIN" },
    { "kind": "security", "element": "show-orders", "outcome": "verified", "expected": "Secured", "actual": "Secured" }
  ]
}
```

## java-central-security-rules-contradicted

A planted drift: `/registration` drops out of the public paths, so the last rule, `anyRequest().authenticated()`, decides it, and the model says it is open to anyone. One finding.

```json case
{ "phase": 4, "base": "java-central-security-rules", "kinds": ["security"], "requirements": ["R3", "R14"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```java file src/main/java/com/bookstore/config/WebSecurityConfig.java
package com.bookstore.config;

import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.http.HttpMethod;
import org.springframework.security.config.annotation.web.builders.HttpSecurity;
import org.springframework.security.web.SecurityFilterChain;

@Configuration
class WebSecurityConfig {
    @Bean
    SecurityFilterChain securityFilterChain(HttpSecurity http) throws Exception {
        String[] publicPaths = {
            "/error",
            "/webjars/**",
            "/login"
        };
        http.securityMatcher("/**");

        http.authorizeHttpRequests(r -> r.requestMatchers(publicPaths)
                .permitAll()
                .requestMatchers("/admin/**")
                .hasRole("ADMIN")
                .requestMatchers(HttpMethod.GET, "/products")
                .permitAll()
                .anyRequest()
                .authenticated());

        return http.build();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security", "element": "show-registration", "outcome": "contradicted", "expected": "Unsecured", "actual": "Secured" },
    { "kind": "security", "element": "list-products", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/security", "severity": "error", "subject": "show-registration" }
  ]
}
```
