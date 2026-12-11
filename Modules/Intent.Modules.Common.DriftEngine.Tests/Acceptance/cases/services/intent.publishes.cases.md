# intent.publishes

A `Publish Integration Event` from an Operation, Command or handler subscription to a Message, against the code: the source's handler publishes a new instance of that message, `Publish(new X(...))`, here through NServiceBus's `IMessageSession` or `IMessageHandlerContext`. The claim is the association's. `intent.publishes` is an existence kind: a modelled publish the code lacks is contradicted (R8). A publish the model lacks is the `unmodelled.interaction` opt-in rule's.

The fixtures adapt eShopCustom's `Ordering.API` endpoints and integration event handlers, moved onto NServiceBus.

## verified

`CreateOrderAsync` publishes `OrderStartedIntegrationEvent` through the injected `IMessageSession`. Traces ESC-SVC-39 (from an operation).

```json case
{ "phase": 4, "kinds": ["intent.publishes"], "traces": ["ESC-SVC-39"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Ordering.API",
          "elements": [
            { "id": "orders-api", "type": "Service", "name": "OrdersApi",
              "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
              "children": [
                { "id": "create-order", "type": "Operation", "name": "CreateOrderAsync",
                  "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "/" } } }
              ] }
          ]
        },
        {
          "id": "eventing", "name": "Ordering.Eventing", "type": "Eventing Package",
          "elements": [
            { "id": "order-started", "type": "Message", "name": "OrderStartedIntegrationEvent" }
          ]
        }
      ],
      "associations": [
        { "id": "create-order-publishes-order-started", "type": "Publish Integration Event",
          "source": { "element": "create-order" }, "target": { "element": "order-started" } }
      ]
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

        api.MapPost("/", CreateOrderAsync);

        return api;
    }

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession)
    {
        var orderId = Guid.NewGuid();

        await messageSession.Publish(new OrderStartedIntegrationEvent(orderId, request.UserId));

        return TypedResults.Ok(orderId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.publishes", "element": "create-order-publishes-order-started", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:18" }
  ]
}
```

## verified-each-of-what-own-method-returns

The endpoint publishes each event the code's own `StartedEvents.For` returns, in a loop: `foreach (var started in ...)` is an `OrderStartedIntegrationEvent`, the item of the `IReadOnlyList<OrderStartedIntegrationEvent>` it loops over, as C# types it. The publish is in a callback the endpoint hands a library, which runs as part of it.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.publishes"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPost("/", CreateOrderAsync);

        return api;
    }

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession)
    {
        var orderId = Guid.NewGuid();

        await Task.Run(() => PublishStarted(orderId, request.UserId, messageSession));

        return TypedResults.Ok(orderId);
    }

    private static async Task PublishStarted(Guid orderId, string userId, IMessageSession messageSession)
    {
        foreach (var started in StartedEvents.For(orderId, userId))
        {
            await messageSession.Publish(started);
        }
    }
}

public static class StartedEvents
{
    public static IReadOnlyList<OrderStartedIntegrationEvent> For(Guid orderId, string userId) => [new OrderStartedIntegrationEvent(orderId, userId)];
}
```

```json expect
{
  "claims": [
    { "kind": "intent.publishes", "element": "create-order-publishes-order-started", "outcome": "verified", "expected": "present", "actual": "present" }
  ]
}
```

## contradicted

The endpoint no longer publishes anything. Traces ESC-SVC-39.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.publishes"], "traces": ["ESC-SVC-39"], "requirements": ["R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPost("/", CreateOrderAsync);

        return api;
    }

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession)
    {
        var orderId = Guid.NewGuid();

        return TypedResults.Ok(orderId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.publishes", "element": "create-order-publishes-order-started", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.publishes", "severity": "error", "subject": "create-order-publishes-order-started", "messageContains": "isn't in the code" }
  ]
}
```

## unreadable

The endpoint publishes an event a factory method built. A publish is there, but the rule can't tell which message it is, so the claim is can't verify, `unreadable`: neither verified nor reported missing.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.publishes"], "cases": ["engine/unreadable"], "requirements": ["R5"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPost("/", CreateOrderAsync);

        return api;
    }

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession)
    {
        var orderId = Guid.NewGuid();
        var integrationEvent = OrderEvents.Started(orderId, request.UserId);

        await messageSession.Publish(integrationEvent);

        return TypedResults.Ok(orderId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.publishes", "element": "create-order-publishes-order-started", "outcome": "cantVerify", "reason": "unreadable",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:19" }
  ],
  "findings": [
    { "rule": "claim/intent.publishes", "severity": "error", "subject": "create-order-publishes-order-started", "messageContains": "can't read" }
  ]
}
```

## from-handler-subscription

An Integration Event Handler subscribes to `OrderPaymentSucceededIntegrationEvent`, and its handling of that message publishes `OrderStatusChangedToPaidIntegrationEvent`. In Intent's model a handler's publish is drawn from its subscription, so the `Publish Integration Event`'s source is the `Subscribe Integration Event` association (its subscribed end), and the claim is checked in `Handle(OrderPaymentSucceededIntegrationEvent, ...)`. Traces ESC-SVC-39 (from a handler subscription).

```json case
{ "phase": 4, "kinds": ["intent.publishes"], "traces": ["ESC-SVC-39"], "requirements": ["R2", "R30"], "packs": ["intent.core", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Ordering.API",
          "elements": [
            { "id": "payment-succeeded-handler", "type": "Integration Event Handler", "name": "OrderPaymentSucceededHandler" }
          ]
        },
        {
          "id": "eventing", "name": "Ordering.Eventing", "type": "Eventing Package",
          "elements": [
            { "id": "payment-succeeded", "type": "Message", "name": "OrderPaymentSucceededIntegrationEvent" },
            { "id": "status-changed-to-paid", "type": "Message", "name": "OrderStatusChangedToPaidIntegrationEvent" }
          ]
        }
      ],
      "associations": [
        { "id": "handler-subscribes-payment-succeeded", "type": "Subscribe Integration Event",
          "source": { "element": "payment-succeeded-handler" }, "target": { "element": "payment-succeeded" } },
        { "id": "subscription-publishes-status-changed", "type": "Publish Integration Event",
          "source": { "element": "handler-subscribes-payment-succeeded" }, "target": { "element": "status-changed-to-paid" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.API/Application/IntegrationEvents/EventHandling/OrderPaymentSucceededHandler.cs
namespace Ordering.API.Application.IntegrationEvents.EventHandling;

public class OrderPaymentSucceededHandler : IHandleMessages<OrderPaymentSucceededIntegrationEvent>
{
    public async Task Handle(OrderPaymentSucceededIntegrationEvent message, IMessageHandlerContext context)
    {
        await context.Publish(new OrderStatusChangedToPaidIntegrationEvent(message.OrderId));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.publishes", "element": "subscription-publishes-status-changed", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Application/IntegrationEvents/EventHandling/OrderPaymentSucceededHandler.cs:7" }
  ]
}
```

## message-named-with-its-kinds-suffix

The Message is `CustomerCreated`, and the code's record says what kind of thing it is: `CustomerCreatedEvent`. With no type of the Message's own name, the Services conventions' suffixes for a Message (`Event`, `IntegrationEvent`) locate it, and the Command's handler publishes it.

```json case
{ "phase": 4, "kinds": ["intent.publishes", "type.exists"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.mediatr"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Ordering.Services",
          "elements": [
            { "id": "create-customer-command", "type": "Command", "name": "CreateCustomerCommand", "typeRef": { "type": "guid" },
              "children": [
                { "id": "create-customer-command-name", "type": "DTO-Field", "name": "Name", "typeRef": { "type": "string" } }
              ] }
          ]
        },
        {
          "id": "eventing", "name": "Ordering.Eventing.Messages", "type": "Eventing Package",
          "elements": [
            { "id": "customer-created", "type": "Message", "name": "CustomerCreated",
              "children": [
                { "id": "customer-created-name", "type": "Property", "name": "Name", "typeRef": { "type": "string" } }
              ] }
          ]
        }
      ],
      "associations": [
        { "id": "create-customer-publishes-customer-created", "type": "Publish Integration Event",
          "source": { "element": "create-customer-command" }, "target": { "element": "customer-created" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.Application/IntegrationEvents/CustomerCreatedEvent.cs
#nullable enable
namespace Ordering.Eventing.Messages;

public record CustomerCreatedEvent
{
    public string Name { get; init; } = null!;
}
```

```csharp file src/Ordering.Application/Customers/CreateCustomerCommand.cs
#nullable enable
namespace Ordering.Application.Customers;

public record CreateCustomerCommand(string Name) : IRequest<Guid>;
```

```csharp file src/Ordering.Application/Customers/CreateCustomerCommandHandler.cs
using Ordering.Eventing.Messages;

namespace Ordering.Application.Customers;

public class CreateCustomerCommandHandler(IMessageBus messageBus) : IRequestHandler<CreateCustomerCommand, Guid>
{
    public async Task<Guid> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        messageBus.Publish(new CustomerCreatedEvent { Name = request.Name });
        return Guid.NewGuid();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "customer-created", "outcome": "verified", "at": "src/Ordering.Application/IntegrationEvents/CustomerCreatedEvent.cs:4" },
    { "kind": "intent.publishes", "element": "create-customer-publishes-customer-created", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.Application/Customers/CreateCustomerCommandHandler.cs:9" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## message-named-with-another-word

The record is `CustomerCreatedNotice`: `Notice` isn't a suffix the conventions give a Message, so the Message isn't in the code.

```json case
{ "phase": 4, "base": "message-named-with-its-kinds-suffix", "without": ["src/Ordering.Application/IntegrationEvents/CustomerCreatedEvent.cs"], "kinds": ["type.exists"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.mediatr"], "language": "csharp" }
```

```csharp file src/Ordering.Application/IntegrationEvents/CustomerCreatedNotice.cs
namespace Ordering.Eventing.Messages;

public record CustomerCreatedNotice
{
    public string Name { get; init; } = null!;
}
```

```csharp file src/Ordering.Application/Customers/CreateCustomerCommandHandler.cs
using Ordering.Eventing.Messages;

namespace Ordering.Application.Customers;

public class CreateCustomerCommandHandler(IMessageBus messageBus) : IRequestHandler<CreateCustomerCommand, Guid>
{
    public async Task<Guid> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        messageBus.Publish(new CustomerCreatedNotice { Name = request.Name });
        return Guid.NewGuid();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "customer-created", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "severity": "error", "subject": "customer-created" }
  ]
}
```
