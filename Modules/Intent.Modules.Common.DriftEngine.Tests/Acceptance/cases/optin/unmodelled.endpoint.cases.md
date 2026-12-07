# optin/unmodelled.endpoint

The opt-in rule that reports a Minimal API endpoint, a lambda or a method group the code maps, that no Operation's `endpoint.exists` claim located (rules.md, "Opt-in must be modelled rules"). It is named by its verb and route. A controller's actions are public methods, which [unmodelled.member](unmodelled.member.cases.md) reports, and a router or controller no Service describes is [unmodelled.type](unmodelled.type.cases.md)'s, so this rule reports only what neither can: an endpoint written as a lambda. An endpoint is an Operation of its service, as an action is, so by principle 1 it is off until a Must Be Modelled rule chooses Members, it reads only in-scope code, and each finding can be excepted with a reason (R49).

## on

The `Orders` Service models `CancelOrder`, which `OrdersApi` maps to the method group `CancelOrderAsync`, so it is located. `GET /cardtypes` is a lambda no Operation describes: reported, named by its verb and route.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.endpoint"], "requirements": ["R49"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.Services",
        "elements": [
          { "id": "orders", "type": "Service", "name": "Orders",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrder",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" } } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Members"] } } }
        ] }]
    }
  }
}
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync);
        api.MapGet("/cardtypes", async (OrderServices services) => TypedResults.Ok(await services.Queries.GetCardTypesAsync()));

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.endpoint", "severity": "error", "subject": "src/Ordering.API/Apis/OrdersApi.cs:10", "messageContains": "The endpoint `GET /api/orders/cardtypes` in `OrdersApi` isn't in the model." },
    { "rule": "optin/unmodelled.endpoint", "subject": "src/Ordering.API/Apis/OrdersApi.cs:9", "count": 0, "note": "Modelled, so located" }
  ]
}
```

## mapped-in-a-helper

`MapOrdersApi` hands its route group to a helper of its own, `MapPing`, which maps `GET /ping` on it: the endpoint is reported where the helper maps it, with the group's route, as one mapped in place would be.

```json case
{ "phase": 4, "base": "on", "cases": ["optin/unmodelled.endpoint"], "requirements": ["R49"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync);
        MapPing(api);

        return api;
    }

    private static void MapPing(RouteGroupBuilder api)
    {
        api.MapGet("/ping", () => "pong");
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.endpoint", "severity": "error", "subject": "src/Ordering.API/Apis/OrdersApi.cs:17", "messageContains": "The endpoint `GET /api/orders/ping` in `OrdersApi` isn't in the model." },
    { "rule": "optin/unmodelled.endpoint", "subject": "src/Ordering.API/Apis/OrdersApi.cs:9", "count": 0, "note": "Modelled, so located" }
  ]
}
```

## map-methods-verbs-the-designer-cant-state

From eShop's WebhookClient: `MapMethods("/check", [HttpMethods.Options], ...)` answers a webhook's OPTIONS check. An Operation's Http Settings has no OPTIONS verb, so no Operation can describe it and it isn't reported; `MapMethods` given `HttpMethods.Put`, a verb the designer offers, is, named by that verb.

```json case
{ "phase": "later", "base": "on", "cases": ["optin/unmodelled.endpoint"], "requirements": ["R49"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync);
        api.MapMethods("/check", [HttpMethods.Options], (HttpResponse response) => TypedResults.Ok());
        api.MapMethods("/ship", [HttpMethods.Put], (int id) => TypedResults.Ok());

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.endpoint", "severity": "error", "subject": "src/Ordering.API/Apis/OrdersApi.cs:11", "messageContains": "The endpoint `PUT /api/orders/ship` in `OrdersApi` isn't in the model." },
    { "rule": "optin/unmodelled.endpoint", "subject": "src/Ordering.API/Apis/OrdersApi.cs:10", "count": 0, "note": "OPTIONS: no Operation can state it" }
  ]
}
```

## off-by-default

The same model and code with no Must Be Modelled rule choosing Members: nothing is reported.

```json case
{ "phase": 4, "base": "on", "cases": ["optin/unmodelled.endpoint"], "requirements": ["R49"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.Services",
        "elements": [
          { "id": "orders", "type": "Service", "name": "Orders",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrder",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" } } }
            ] }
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
  "findings": [
    { "rule": "optin/unmodelled.endpoint", "count": 0 }
  ]
}
```
