# intent.sends

A `Send Integration Command` from an Operation, Command or handler subscription to an Integration Command, against the code: the source's handler sends a new instance of that command, `Send(new X(...))`, here through NServiceBus's `IMessageSession`. The claim is the association's. `intent.sends` is an existence kind: a modelled send the code lacks is contradicted (R8). It comes from Common.Drift's recipes alone, with no eShopCustom or Java check of its own ("conversion only").

The fixtures adapt eShopCustom's `Ordering.API/Apis/OrdersApi.cs`, moved onto NServiceBus.

## verified

`CreateOrderAsync` sends `ChargePaymentCommand` through the injected `IMessageSession`.

```json case
{ "phase": 4, "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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
            { "id": "charge-payment", "type": "Integration Command", "name": "ChargePaymentCommand" }
          ]
        }
      ],
      "associations": [
        { "id": "create-order-sends-charge-payment", "type": "Send Integration Command",
          "source": { "element": "create-order" }, "target": { "element": "charge-payment" } }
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

        await messageSession.Send(new ChargePaymentCommand(orderId, request.Total));

        return TypedResults.Ok(orderId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:18" }
  ]
}
```

## verified-built-by-own-factory

The endpoint sends what the code's own `PaymentCommands.ChargeAsync` returns once awaited, and that method returns a new `ChargePaymentCommand`. The reading follows the awaited call into the method, so the send is verified, located at the send.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

        await messageSession.Send(await PaymentCommands.ChargeAsync(orderId, request.Total));

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/PaymentCommands.cs
namespace Ordering.API.Apis;

public static class PaymentCommands
{
    public static async Task<ChargePaymentCommand> ChargeAsync(Guid orderId, decimal total)
    {
        await Task.Yield();
        return new ChargePaymentCommand(orderId, total);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:18" }
  ]
}
```

## verified-through-an-interface-to-an-inherited-method

The endpoint charges through the `IPaymentGateway` it is given. The code's only implementation, `PaymentGateway`, doesn't declare `Charge` itself: it inherits it from `GatewayBase`, which sends the command. The call is followed to the implementation's method, inherited ones included, so the send is verified at the call.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IPaymentGateway payments)
    {
        var orderId = Guid.NewGuid();

        await payments.Charge(orderId, request.Total);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/Payments.cs
namespace Ordering.API.Apis;

public interface IPaymentGateway
{
    Task Charge(Guid orderId, decimal total);
}

public abstract class GatewayBase(IMessageSession session)
{
    public Task Charge(Guid orderId, decimal total) => session.Send(new ChargePaymentCommand(orderId, total));
}

public class PaymentGateway(IMessageSession session) : GatewayBase(session), IPaymentGateway;
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:18" }
  ]
}
```

## verified-through-lazy-and-service-location

The endpoint reaches the gateway through what C# wraps a service in: a `Lazy<IPaymentGateway>`'s `Value`, after a `?.`, and the container's `GetRequiredService<IPaymentGateway>()`. The library's wrapper gives what it holds and the container what it is asked for, so both calls reach the gateway's `Charge`, which sends the command.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, Lazy<IPaymentGateway>? payments, IServiceProvider services)
    {
        var orderId = Guid.NewGuid();

        payments?.Value.Charge(orderId, request.Total);
        await services.GetRequiredService<IPaymentGateway>().Charge(orderId, request.Total);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/Payments.cs
namespace Ordering.API.Apis;

public interface IPaymentGateway
{
    Task Charge(Guid orderId, decimal total);
}

public class PaymentGateway(IMessageSession session) : IPaymentGateway
{
    public Task Charge(Guid orderId, decimal total) => session.Send(new ChargePaymentCommand(orderId, total));
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:18" }
  ]
}
```

## verified-through-service-location-alone

The same, with only the container's `GetRequiredService<IPaymentGateway>()`: what it is asked for is what it gives, so the call reaches the gateway's `Charge`.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IServiceProvider services)
    {
        var orderId = Guid.NewGuid();

        await services.GetRequiredService<IPaymentGateway>().Charge(orderId, request.Total);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/Payments.cs
namespace Ordering.API.Apis;

public interface IPaymentGateway
{
    Task Charge(Guid orderId, decimal total);
}

public class PaymentGateway(IMessageSession session) : IPaymentGateway
{
    public Task Charge(Guid orderId, decimal total) => session.Send(new ChargePaymentCommand(orderId, total));
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:18" }
  ]
}
```

## verified-through-own-generic-helper

The endpoint stamps the command with the code's own generic `Stamped<T>(T command, ...)`, which returns what it is given, and hands the result to its own `Dispatch`, which sends it. C# infers `Stamped`'s `T` from the command it is given, so the stamped value is a `ChargePaymentCommand`, and the send is verified.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

        await Dispatch(Stamped(new ChargePaymentCommand(orderId, request.Total), "web"), messageSession);

        return TypedResults.Ok(orderId);
    }

    private static T Stamped<T>(T command, string source) where T : class => command;

    private static Task Dispatch(object command, IMessageSession messageSession) => messageSession.Send(command);
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present" }
  ]
}
```

## verified-local-from-awaited-call

The endpoint sends a local it is given by awaiting an injected router, `var command = await router.NextAsync(...).ConfigureAwait(false)`, and no in-scope code implements the router, so nothing shows the command being created. The code types the local as the router's `Task<ChargePaymentCommand>` gives it, and a value typed as the message is the message, so the send is verified.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession, IPaymentRouter router)
    {
        var orderId = Guid.NewGuid();
        var command = await router.NextAsync(orderId, request.Total).ConfigureAwait(false);

        await messageSession.Send(command);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/IPaymentRouter.cs
namespace Ordering.API.Apis;

public interface IPaymentRouter
{
    Task<ChargePaymentCommand> NextAsync(Guid orderId, decimal total);

    Task<RefundPaymentCommand> RefundAsync(Guid orderId, decimal total);

    Task<PaymentOutputs> PrepareAsync(Guid orderId, decimal total);
}

public class PaymentOutputs
{
    public ChargePaymentCommand Charge { get; set; } = null!;

    public RefundPaymentCommand Refund { get; set; } = null!;
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:19" }
  ]
}
```

## contradicted-local-from-awaited-call

The router now gives a `RefundPaymentCommand`, so the local the endpoint sends is typed as another command and the modelled send isn't in the code.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession, IPaymentRouter router)
    {
        var orderId = Guid.NewGuid();
        var command = await router.RefundAsync(orderId, request.Total).ConfigureAwait(false);

        await messageSession.Send(command);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/IPaymentRouter.cs
namespace Ordering.API.Apis;

public interface IPaymentRouter
{
    Task<ChargePaymentCommand> NextAsync(Guid orderId, decimal total);

    Task<RefundPaymentCommand> RefundAsync(Guid orderId, decimal total);

    Task<PaymentOutputs> PrepareAsync(Guid orderId, decimal total);
}

public class PaymentOutputs
{
    public ChargePaymentCommand Charge { get; set; } = null!;

    public RefundPaymentCommand Refund { get; set; } = null!;
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.sends", "severity": "error", "subject": "create-order-sends-charge-payment", "messageContains": "isn't in the code" }
  ]
}
```

## verified-local-from-out-argument

The endpoint sends a local that an `out` argument declares, `router.Prepare(..., out ChargePaymentCommand command)`, and no in-scope code implements the router. The argument types the local as the command, so the send is verified.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession, IPaymentRouter router)
    {
        var orderId = Guid.NewGuid();
        router.Prepare(orderId, request.Total, out ChargePaymentCommand command);

        await messageSession.Send(command);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/IPaymentRouter.cs
namespace Ordering.API.Apis;

public interface IPaymentRouter
{
    void Prepare(Guid orderId, decimal total, out ChargePaymentCommand command);

    bool TryRefund(Guid orderId, decimal total, out RefundPaymentCommand command);
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:19" }
  ]
}
```

## contradicted-local-from-out-argument

The endpoint sends a local that `out var` declares, `router.TryRefund(..., out var command)`. The router's parameter types it as `RefundPaymentCommand`, another command, so the modelled send isn't in the code.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession, IPaymentRouter router)
    {
        var orderId = Guid.NewGuid();
        router.TryRefund(orderId, request.Total, out var command);

        await messageSession.Send(command);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/IPaymentRouter.cs
namespace Ordering.API.Apis;

public interface IPaymentRouter
{
    void Prepare(Guid orderId, decimal total, out ChargePaymentCommand command);

    bool TryRefund(Guid orderId, decimal total, out RefundPaymentCommand command);
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.sends", "severity": "error", "subject": "create-order-sends-charge-payment", "messageContains": "isn't in the code" }
  ]
}
```

## verified-property-of-returned-object

The endpoint sends a property of what the router returns, `outputs.Charge`, which `PaymentOutputs` declares as a `ChargePaymentCommand`: the send is verified.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession, IPaymentRouter router)
    {
        var orderId = Guid.NewGuid();
        var outputs = await router.PrepareAsync(orderId, request.Total);

        await messageSession.Send(outputs.Charge);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/IPaymentRouter.cs
namespace Ordering.API.Apis;

public interface IPaymentRouter
{
    Task<ChargePaymentCommand> NextAsync(Guid orderId, decimal total);

    Task<RefundPaymentCommand> RefundAsync(Guid orderId, decimal total);

    Task<PaymentOutputs> PrepareAsync(Guid orderId, decimal total);
}

public class PaymentOutputs
{
    public ChargePaymentCommand Charge { get; set; } = null!;

    public RefundPaymentCommand Refund { get; set; } = null!;
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:19" }
  ]
}
```

## contradicted-property-of-returned-object

The endpoint now sends `outputs.Refund`, a `RefundPaymentCommand`: the modelled send isn't in the code.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(CreateOrderRequest request, IMessageSession messageSession, IPaymentRouter router)
    {
        var orderId = Guid.NewGuid();
        var outputs = await router.PrepareAsync(orderId, request.Total);

        await messageSession.Send(outputs.Refund);

        return TypedResults.Ok(orderId);
    }
}
```

```csharp file src/Ordering.API/Apis/IPaymentRouter.cs
namespace Ordering.API.Apis;

public interface IPaymentRouter
{
    Task<ChargePaymentCommand> NextAsync(Guid orderId, decimal total);

    Task<RefundPaymentCommand> RefundAsync(Guid orderId, decimal total);

    Task<PaymentOutputs> PrepareAsync(Guid orderId, decimal total);
}

public class PaymentOutputs
{
    public ChargePaymentCommand Charge { get; set; } = null!;

    public RefundPaymentCommand Refund { get; set; } = null!;
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.sends", "severity": "error", "subject": "create-order-sends-charge-payment", "messageContains": "isn't in the code" }
  ]
}
```

## verified-own-parameter-handed-to-logic

The endpoint takes the command as its request and hands it to the logic behind an interface, whose class sends it with `SendLocal(command)`, as one of ClientB's controllers does through its logic interface. The command comes from outside the code, so the endpoint's own parameter is the message it hands on, and the call that leads to the send is where it does: verified.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

    public static async Task<Ok<Guid>> CreateOrderAsync(ChargePaymentCommand command, IOrderLogic logic)
    {
        await logic.SubmitAsync(command);

        return TypedResults.Ok(Guid.NewGuid());
    }
}
```

```csharp file src/Ordering.API/Apis/OrderLogic.cs
namespace Ordering.API.Apis;

public interface IOrderLogic
{
    Task SubmitAsync(ChargePaymentCommand command);
}

public class OrderLogic(IMessageSession messageSession) : IOrderLogic
{
    public async Task SubmitAsync(ChargePaymentCommand command)
    {
        await messageSession.SendLocal(command);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:16" }
  ]
}
```

## contradicted-own-parameter-not-handed-on

The logic now only reads the command it is given and sends nothing, so the endpoint's parameter is never handed on: its type alone isn't a send, and the modelled send isn't in the code.

```json case
{ "phase": 4, "base": "verified-own-parameter-handed-to-logic", "kinds": ["intent.sends"], "requirements": ["R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrderLogic.cs
namespace Ordering.API.Apis;

public interface IOrderLogic
{
    Task SubmitAsync(ChargePaymentCommand command);
}

public class OrderLogic : IOrderLogic
{
    public decimal LastTotal { get; private set; }

    public Task SubmitAsync(ChargePaymentCommand command)
    {
        LastTotal = command.Total;
        return Task.CompletedTask;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.sends", "severity": "error", "subject": "create-order-sends-charge-payment", "messageContains": "isn't in the code" }
  ]
}
```

## verified-in-callback-library-makes

A hosted service's `ExecuteAsync` runs a file sync from a library and hands it the service itself as its progress, `sync.SyncDirectory(..., this)`. The library reports each file through the service's explicit `IProgress<FileSyncProgress>.Report`, and that sends `ImportPrices` for it. A library calls back what it is handed only through a type it knows, so the service's explicit implementation of a library interface runs from that call: the send is verified, where `ExecuteAsync` calls the method that hands the service over.

```json case
{ "phase": 4, "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Prices.Host",
          "elements": [
            { "id": "price-file-downloads", "type": "Service", "name": "PriceFileDownloads",
              "children": [
                { "id": "execute", "type": "Operation", "name": "ExecuteAsync" }
              ] }
          ]
        },
        {
          "id": "eventing", "name": "Prices.Eventing", "type": "Eventing Package",
          "elements": [
            { "id": "import-prices", "type": "Integration Command", "name": "ImportPrices" }
          ]
        }
      ],
      "associations": [
        { "id": "execute-sends-import-prices", "type": "Send Integration Command",
          "source": { "element": "execute" }, "target": { "element": "import-prices" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Prices", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Prices.Host/PriceFileDownloads.cs
namespace Prices.Host;

public class PriceFileDownloads(IMessageSession session) : IProgress<FileSyncProgress>
{
    public Task ExecuteAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => Sync(cancellationToken));
    }

    private void Sync(CancellationToken cancellationToken)
    {
        var sync = new FileSync();
        sync.SyncDirectory(new Uri("ftp://prices/daily"), "C:/prices", cancellationToken, this);
    }

    void IProgress<FileSyncProgress>.Report(FileSyncProgress value)
    {
        Task.Run(async () => await OnFileDownloaded(value.LocalFileName));
    }

    private async Task OnFileDownloaded(string fileName)
    {
        await session.SendLocal(new ImportPrices { FileName = fileName });
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "execute-sends-import-prices", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Prices.Host/PriceFileDownloads.cs:7" }
  ]
}
```

## contradicted-callback-never-handed-over

The service now hands the sync no progress of its own (`null`), so nothing calls its `Report`: the send there isn't `ExecuteAsync`'s, and the modelled send isn't in the code.

```json case
{ "phase": 4, "base": "verified-in-callback-library-makes", "kinds": ["intent.sends"], "requirements": ["R8"], "packs": ["intent.core", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```csharp file src/Prices.Host/PriceFileDownloads.cs
namespace Prices.Host;

public class PriceFileDownloads(IMessageSession session) : IProgress<FileSyncProgress>
{
    public Task ExecuteAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() => Sync(cancellationToken));
    }

    private void Sync(CancellationToken cancellationToken)
    {
        var sync = new FileSync();
        sync.SyncDirectory(new Uri("ftp://prices/daily"), "C:/prices", cancellationToken, null);
    }

    void IProgress<FileSyncProgress>.Report(FileSyncProgress value)
    {
        Task.Run(async () => await OnFileDownloaded(value.LocalFileName));
    }

    private async Task OnFileDownloaded(string fileName)
    {
        await session.SendLocal(new ImportPrices { FileName = fileName });
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "execute-sends-import-prices", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.sends", "severity": "error", "subject": "execute-sends-import-prices", "messageContains": "isn't in the code" }
  ]
}
```

## verified-library-message-of-an-own-commands-name

The application owns and models `PlaceOrder`, which `OrderHandler` handles, sending `ChargePayment`. It also keeps an old, unwired handler of a contracts package's `PlaceOrder`, which sends `ChargePayment` too. That handler's file imports the package's namespace and not the application's commands namespace, and its project adds no imports of its own, so its `PlaceOrder` is the package's: it is no handler of the modelled command, and its send is nothing the diagram can show. A migrated NServiceBus application, clean under Common.Drift v1, had two sends reported, each asking for the old handler to be modelled as a handler of the application's own command.

```json case
{ "phase": 4, "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Shop.Pricing",
          "elements": [
            { "id": "order-handler", "type": "Integration Event Handler", "name": "OrderHandler" }
          ]
        },
        {
          "id": "eventing", "name": "Shop.Pricing.Eventing", "type": "Eventing Package",
          "elements": [
            { "id": "place-order", "type": "Integration Command", "name": "PlaceOrder" },
            { "id": "charge-payment", "type": "Integration Command", "name": "ChargePayment" }
          ]
        }
      ],
      "associations": [
        { "id": "handler-subscribes-place-order", "type": "Subscribe Integration Command",
          "source": { "element": "order-handler" }, "target": { "element": "place-order" } },
        { "id": "subscription-sends-charge-payment", "type": "Send Integration Command",
          "source": { "element": "handler-subscribes-place-order" }, "target": { "element": "charge-payment" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```xml file src/Shop.Pricing/Shop.Pricing.csproj
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
</Project>
```

```csharp file src/Shop.Pricing/Commands/PlaceOrder.cs
using NServiceBus;

namespace Shop.Pricing.Commands;

public class PlaceOrder : ICommand
{
    public string OrderCode { get; set; }
}
```

```csharp file src/Shop.Pricing/Commands/ChargePayment.cs
using NServiceBus;

namespace Shop.Pricing.Commands;

public class ChargePayment : ICommand
{
    public string OrderCode { get; set; }
}
```

```csharp file src/Shop.Pricing/Orders/OrderHandler.cs
using NServiceBus;
using Shop.Pricing.Commands;

namespace Shop.Pricing.Orders;

public class OrderHandler : IHandleMessages<PlaceOrder>
{
    public Task Handle(PlaceOrder message, IMessageHandlerContext context) =>
        context.Send(new ChargePayment { OrderCode = message.OrderCode });
}
```

```csharp file src/Shop.Pricing/Orders/LegacyOrderHandler.cs
using NServiceBus;
using Shop.Contracts.Orders;

namespace Shop.Pricing.Orders;

public class LegacyOrderHandler
{
    public Task HandleImplementationAsync(PlaceOrder message, IMessageHandlerContext context) =>
        context.Send(new Shop.Pricing.Commands.ChargePayment { OrderCode = message.OrderCode });
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "subscription-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/Shop.Pricing/Orders/OrderHandler.cs:9" }
  ],
  "findings": [
    { "rule": "messaging/unmodelled.send", "count": 0 }
  ]
}
```

## unmodelled-handler-of-an-own-command

The old handler's file now imports the application's commands namespace, so its `PlaceOrder` is the modelled command: it is a handler of it the diagram doesn't show, and its send is drift.

```json case
{ "phase": 4, "base": "verified-library-message-of-an-own-commands-name", "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```csharp file src/Shop.Pricing/Orders/LegacyOrderHandler.cs
using NServiceBus;
using Shop.Pricing.Commands;

namespace Shop.Pricing.Orders;

public class LegacyOrderHandler
{
    public Task HandleImplementationAsync(PlaceOrder message, IMessageHandlerContext context) =>
        context.Send(new ChargePayment { OrderCode = message.OrderCode });
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "subscription-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present" }
  ],
  "findings": [
    { "rule": "messaging/unmodelled.send", "severity": "error", "messageContains": "Model `LegacyOrderHandler` as a handler of `PlaceOrder`, then add a Send Integration Command link to `ChargePayment` from its subscription." }
  ]
}
```

## sender-copy-of-another-applications-command-without-its-package

`Basket.API` sends `PlaceOrder`, a command `Ordering` owns, through a Send Integration Command link into Ordering's Eventing Package, and declares its own copy of it. The Software Factory run doesn't hand the referenced package to the engine, so the command is known only as the link's target: that is enough for the copy to be the command, not a message nobody modelled.

```json case
{ "phase": 4, "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```json model
{
  "referencesInjected": false,
  "designers": {
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Basket.API",
          "elements": [
            { "id": "basket-service", "type": "Service", "name": "BasketService",
              "children": [ { "id": "checkout", "type": "Operation", "name": "Checkout" } ] }
          ]
        },
        {
          "id": "eventing", "name": "Basket.Eventing", "type": "Eventing Package",
          "elements": [
            { "id": "clear-basket", "type": "Integration Command", "name": "ClearBasket" }
          ]
        }
      ],
      "associations": [
        { "id": "checkout-sends-place-order", "type": "Send Integration Command",
          "source": { "element": "checkout" }, "target": { "element": "place-order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Basket", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  },
  "references": {
    "Services": {
      "packages": [{
        "id": "ordering-eventing", "name": "Ordering.Eventing", "type": "Eventing Package",
        "elements": [ { "id": "place-order", "type": "Integration Command", "name": "PlaceOrder" } ]
      }]
    }
  }
}
```

```csharp file src/Basket.API/BasketService.cs
using NServiceBus;

namespace Basket.API;

public class ClearBasket : ICommand
{
}

public class PlaceOrder : ICommand
{
    public string BuyerId { get; set; }
}

public class BasketService(IMessageSession session)
{
    public Task Checkout() => session.Send(new PlaceOrder { BuyerId = "buyer" });
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "checkout-sends-place-order", "outcome": "verified", "actual": "present" }
  ],
  "findings": [
    { "rule": "messaging/unmodelled.message", "count": 0 }
  ]
}
```

## copies-of-the-messages-of-a-package-its-links-reach

A Software Factory run gives the engine only the application's own packages: Intent loads a package referenced from another application only as what the model points into. `Basket.API` sends `PlaceOrder` into `Ordering.Eventing` and keeps its own copies of two more of Ordering's commands, `CancelOrder` and `ShipOrder`, which nothing in Basket's model links to. The link's target is in Ordering's package, so the whole package is read as a reference, and both copies are Ordering's modelled commands. `ApplyCoupon` is modelled nowhere, so it is still reported. An adoption's Electron client had 122 copies of its backend's messages reported this way, its subscriptions pointing into the backend's package.

```json case
{ "phase": 4, "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```json model
{
  "referencesInjected": false,
  "designers": {
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Basket.API",
          "elements": [
            { "id": "basket-service", "type": "Service", "name": "BasketService",
              "children": [ { "id": "checkout", "type": "Operation", "name": "Checkout" } ] }
          ]
        }
      ],
      "associations": [
        { "id": "checkout-sends-place-order", "type": "Send Integration Command",
          "source": { "element": "checkout" }, "target": { "element": "place-order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Basket", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  },
  "references": {
    "Services": {
      "packages": [{
        "id": "ordering-eventing", "name": "Ordering.Eventing", "type": "Eventing Package",
        "elements": [
          { "id": "place-order", "type": "Integration Command", "name": "PlaceOrder" },
          { "id": "cancel-order", "type": "Integration Command", "name": "CancelOrder" },
          { "id": "ship-order", "type": "Integration Command", "name": "ShipOrder" }
        ]
      }]
    }
  }
}
```

```csharp file src/Basket.API/BasketService.cs
using NServiceBus;

namespace Basket.API;

public class PlaceOrder : ICommand
{
    public string BuyerId { get; set; }
}

public class CancelOrder : ICommand
{
}

public class ShipOrder : ICommand
{
}

public class ApplyCoupon : ICommand
{
}

public class BasketService(IMessageSession session)
{
    public Task Checkout() => session.Send(new PlaceOrder { BuyerId = "buyer" });
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "checkout-sends-place-order", "outcome": "verified", "actual": "present" }
  ],
  "findings": [
    { "rule": "messaging/unmodelled.message", "count": 1 },
    { "rule": "messaging/unmodelled.message", "messageContains": "`ApplyCoupon`" }
  ]
}
```

## another-designers-class-isnt-asked-to-be-a-handler

`PaymentPolicy`, a class the Domain designer models, has a method that takes the application's `PlaceOrder` and sends `ChargePayment`. It is the Domain designer's to state, so the Services designer is never asked to model it as a handler of `PlaceOrder`.

```json case
{ "phase": 4, "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Pricing.Domain",
        "elements": [ { "id": "payment-policy", "type": "Class", "name": "PaymentPolicy" } ]
      }]
    },
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Shop.Pricing",
          "elements": [
            { "id": "order-handler", "type": "Integration Event Handler", "name": "OrderHandler" }
          ]
        },
        {
          "id": "eventing", "name": "Shop.Pricing.Eventing", "type": "Eventing Package",
          "elements": [
            { "id": "place-order", "type": "Integration Command", "name": "PlaceOrder" },
            { "id": "charge-payment", "type": "Integration Command", "name": "ChargePayment" }
          ]
        }
      ],
      "associations": [
        { "id": "handler-subscribes-place-order", "type": "Subscribe Integration Command",
          "source": { "element": "order-handler" }, "target": { "element": "place-order" } },
        { "id": "subscription-sends-charge-payment", "type": "Send Integration Command",
          "source": { "element": "handler-subscribes-place-order" }, "target": { "element": "charge-payment" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Shop.Pricing/Commands/Commands.cs
using NServiceBus;

namespace Shop.Pricing.Commands;

public class PlaceOrder : ICommand
{
    public string OrderCode { get; set; }
}

public class ChargePayment : ICommand
{
    public string OrderCode { get; set; }
}
```

```csharp file src/Shop.Pricing/Orders/OrderHandler.cs
using NServiceBus;
using Shop.Pricing.Commands;

namespace Shop.Pricing.Orders;

public class OrderHandler : IHandleMessages<PlaceOrder>
{
    public Task Handle(PlaceOrder message, IMessageHandlerContext context) =>
        context.Send(new ChargePayment { OrderCode = message.OrderCode });
}
```

```csharp file src/Shop.Pricing/Domain/PaymentPolicy.cs
using NServiceBus;
using Shop.Pricing.Commands;

namespace Shop.Pricing.Domain;

public class PaymentPolicy
{
    public Task Apply(PlaceOrder order, IMessageSession session) =>
        session.Send(new ChargePayment { OrderCode = order.OrderCode });
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "subscription-sends-charge-payment", "outcome": "verified", "actual": "present" }
  ],
  "findings": [
    { "rule": "messaging/unmodelled.send", "messageContains": "Model `PaymentPolicy` as a handler", "count": 0 }
  ]
}
```

## callback-registered-by-name-isnt-the-handlers-send

The handler registers its own `Retry` with a library by name (`declines.OnDeclined(Retry)`), and `Retry` sends `RetryPayment` when the library calls it back, not while the handler handles `PlaceOrder`. A method passed as a value runs later, so its send is never asked of the subscription that registers it: no link from the subscription to `RetryPayment`. The subscription's own send of `ChargePayment` is verified as before.

```json case
{ "phase": 4, "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.nservicebus"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [
        {
          "id": "services", "name": "Shop.Pricing",
          "elements": [
            { "id": "order-handler", "type": "Integration Event Handler", "name": "OrderHandler" }
          ]
        },
        {
          "id": "eventing", "name": "Shop.Pricing.Eventing", "type": "Eventing Package",
          "elements": [
            { "id": "place-order", "type": "Integration Command", "name": "PlaceOrder" },
            { "id": "charge-payment", "type": "Integration Command", "name": "ChargePayment" },
            { "id": "retry-payment", "type": "Integration Command", "name": "RetryPayment" }
          ]
        }
      ],
      "associations": [
        { "id": "handler-subscribes-place-order", "type": "Subscribe Integration Command",
          "source": { "element": "order-handler" }, "target": { "element": "place-order" } },
        { "id": "subscription-sends-charge-payment", "type": "Send Integration Command",
          "source": { "element": "handler-subscribes-place-order" }, "target": { "element": "charge-payment" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Shop.Pricing/Commands/Commands.cs
using NServiceBus;

namespace Shop.Pricing.Commands;

public class PlaceOrder : ICommand
{
    public string OrderCode { get; set; }
}

public class ChargePayment : ICommand
{
    public string OrderCode { get; set; }
}

public class RetryPayment : ICommand
{
}
```

```csharp file src/Shop.Pricing/Orders/OrderHandler.cs
using NServiceBus;
using Shop.Pricing.Commands;

namespace Shop.Pricing.Orders;

public class OrderHandler(IPaymentDeclines declines, IMessageSession session) : IHandleMessages<PlaceOrder>
{
    public Task Handle(PlaceOrder message, IMessageHandlerContext context)
    {
        declines.OnDeclined(Retry);
        return context.Send(new ChargePayment { OrderCode = message.OrderCode });
    }

    private Task Retry() => session.Send(new RetryPayment());
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "subscription-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present" }
  ],
  "findings": [
    { "rule": "messaging/unmodelled.send", "messageContains": "from `OrderHandler`'s handling of `PlaceOrder`", "count": 0 }
  ]
}
```

## command-carrying-the-events-base

`ChargePaymentCommand` is an Integration Command in the diagram, and its type also implements `IIpcEvent`, which every modelled integration event has, as a request on an IPC bus is also an event. It is modelled, as a command, so it isn't an unmodelled integration event.

```json case
{ "phase": 4, "kinds": ["intent.sends"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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
            { "id": "order-started", "type": "Message", "name": "OrderStartedEvent" },
            { "id": "charge-payment", "type": "Integration Command", "name": "ChargePaymentCommand" }
          ]
        }
      ],
      "associations": [
        { "id": "create-order-sends-charge-payment", "type": "Send Integration Command",
          "source": { "element": "create-order" }, "target": { "element": "charge-payment" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.API/Messages.cs
using NServiceBus;

namespace Ordering.API;

public interface IIpcEvent
{
}

public record OrderStartedEvent(Guid OrderId) : IIpcEvent;

public record ChargePaymentCommand(Guid OrderId, decimal Total) : IIpcEvent, ICommand;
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

        await messageSession.Send(new ChargePaymentCommand(orderId, request.Total));

        return TypedResults.Ok(orderId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "verified", "expected": "present", "actual": "present" }
  ],
  "findings": [
    { "rule": "messaging/unmodelled.message", "count": 0 }
  ]
}
```

## contradicted-published-not-sent

The endpoint publishes `ChargePaymentCommand` instead of sending it. A publish goes to every subscriber, a send to the command's one receiver, so the modelled send isn't in the code.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "requirements": ["R8"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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

        await messageSession.Publish(new ChargePaymentCommand(orderId, request.Total));

        return TypedResults.Ok(orderId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.sends", "severity": "error", "subject": "create-order-sends-charge-payment", "messageContains": "isn't in the code" }
  ]
}
```

## no-rule

No framework's extension is active. The messaging extension, which states the send's claim and reads it, comes with each, so nothing claims the link at all: the run reports it as modelled and unchecked (R7) rather than leaving it out silently.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "cases": ["engine/noVocabulary"], "requirements": ["R7"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json expect
{
  "findings": [
    { "rule": "engine/noVocabulary", "severity": "error", "subject": "create-order-sends-charge-payment", "messageContains": "Send Integration Command" },
    { "rule": "claim/intent.sends", "count": 0 }
  ]
}
```

## unreadable

The endpoint sends a command a factory method built. A send is there, but the reader can't tell which command it is, so the claim is can't verify, `unreadable`: neither verified nor reported missing.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.sends"], "cases": ["engine/unreadable"], "requirements": ["R5"], "packs": ["intent.core", "intent.services", "intent.aspnetcore", "intent.nservicebus"], "language": "csharp" }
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
        var command = PaymentCommands.Charge(orderId, request.Total);

        await messageSession.Send(command);

        return TypedResults.Ok(orderId);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.sends", "element": "create-order-sends-charge-payment", "outcome": "cantVerify", "reason": "unreadable",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:19" }
  ],
  "findings": [
    { "rule": "claim/intent.sends", "severity": "error", "subject": "create-order-sends-charge-payment", "messageContains": "can't read" }
  ]
}
```
