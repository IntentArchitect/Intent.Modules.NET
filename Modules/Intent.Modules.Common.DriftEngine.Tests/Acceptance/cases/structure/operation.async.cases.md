# operation.async

Intent.Application.Contracts's `Asynchronous` stereotype on a Services Operation says its method is asynchronous: a code fact, so it is an `operation.async` claim on the located method. A method is asynchronous when it is declared `async` or returns one of its language profile's async wrappers (C#'s `Task` and `ValueTask`), as a method returning a task without awaiting it is. Its No Cancellation Token says whether a generated method takes a `CancellationToken`, an injected parameter no signature the engine compares includes, so it is a non-claim. An adopted solution's operations carried the stereotype, each reported as one no pack reads.

## verified

`GetOrders` returns a `Task`, and the model says it is asynchronous.

```json case
{ "phase": 1, "kinds": ["operation.async"], "requirements": ["R2", "R6"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "orders-service", "type": "Service", "name": "OrdersService",
            "children": [
              { "id": "orders-service-get-orders", "type": "Operation", "name": "GetOrders", "typeRef": { "type": "string", "collection": true },
                "stereotypes": { "Asynchronous": {} } },
              { "id": "orders-service-cancel", "type": "Operation", "name": "Cancel",
                "stereotypes": { "Asynchronous": {} } }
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

```csharp file src/Application/OrdersService.cs
namespace Shop.Application;

public class OrdersService
{
    public Task<List<string>> GetOrders()
    {
        return Task.FromResult(new List<string>());
    }

    public async Task Cancel()
    {
        await Task.CompletedTask;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.async", "element": "orders-service-get-orders", "outcome": "verified", "expected": "true", "actual": "true", "at": "src/Application/OrdersService.cs:5" },
    { "kind": "operation.async", "element": "orders-service-cancel", "outcome": "verified", "expected": "true", "actual": "true", "at": "src/Application/OrdersService.cs:10" }
  ],
  "findings": [
    { "rule": "engine/noVocabulary", "count": 0, "note": "The Asynchronous stereotype is read." }
  ]
}
```

## blocked

`Cancel` has been removed: whether it is asynchronous waits on the method being there, which is its `member.exists` finding.

```json case
{ "phase": 1, "base": "verified", "kinds": ["operation.async"], "cases": ["engine/blocked"], "requirements": ["R5"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```csharp file src/Application/OrdersService.cs
namespace Shop.Application;

public class OrdersService
{
    public Task<List<string>> GetOrders()
    {
        return Task.FromResult(new List<string>());
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.async", "element": "orders-service-cancel", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "member.exists" }
  ],
  "findings": [
    { "rule": "claim/operation.async", "count": 0, "note": "A blocked claim has no finding of its own" }
  ]
}
```

## contradicted

`Cancel` is now synchronous, and the model still says it is asynchronous.

```json case
{ "phase": 1, "base": "verified", "kinds": ["operation.async"], "requirements": ["R1", "R8"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```csharp file src/Application/OrdersService.cs
namespace Shop.Application;

public class OrdersService
{
    public Task<List<string>> GetOrders()
    {
        return Task.FromResult(new List<string>());
    }

    public void Cancel()
    {
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.async", "element": "orders-service-get-orders", "outcome": "verified" },
    { "kind": "operation.async", "element": "orders-service-cancel", "outcome": "contradicted", "expected": "true", "actual": "false" }
  ],
  "findings": [
    { "rule": "claim/operation.async", "severity": "error", "subject": "orders-service-cancel" }
  ]
}
```
