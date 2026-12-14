# engine/ambiguous

Where a claim's code must be one place, several matches are can't verify, `ambiguous` (outcome step 7), and the finding names every candidate with its file and line. The engine never picks one: comparing whichever it found first could verify against the wrong code. An element's type is found by name among the in-scope types of the kinds its vocabulary allows (R43), so two in-scope types of one name, both of an allowed kind, make it ambiguous. The parts of a partial type are one type (R37), never two candidates.

eShopCustom's Domain module compared one of a type's declarations and warned about the rest. Here the claim isn't compared at all, and it is an error, since the model's claim went unchecked (principle 2).

## type-declared-twice

`Order` was moved into an `Orders` folder and the old file was never deleted, so two classes named `Order` are in scope. The type claim is `ambiguous`, naming both. `Id`'s claims depend on finding `Order`, so they are `blocked` behind it, with no finding of their own, rather than reported one by one.

```json case
{ "phase": 1, "cases": ["engine/ambiguous", "engine/blocked"], "traces": ["ESC-DOM-15"], "requirements": ["R5", "R43"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" } }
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

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public class Order
{
    public Guid Id { get; set; }
}
```

```csharp file src/Domain/Orders/Order.cs
namespace Shop.Domain.Orders;

public class Order
{
    public Guid Id { get; private set; }
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "order", "outcome": "cantVerify", "reason": "ambiguous" },
    { "kind": "member.exists", "element": "order-id", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "type.exists" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "severity": "error", "subject": "order", "messageContains": "src/Domain/Order.cs:3" },
    { "rule": "claim/type.exists", "severity": "error", "subject": "order", "messageContains": "src/Domain/Orders/Order.cs:3" },
    { "rule": "claim/member.exists", "subject": "order-id", "count": 0, "note": "A blocked claim has no finding of its own" }
  ]
}
```

## told-apart-by-its-csharp-namespace

The two `Order`s again, but the model says which one it means: its `C#` stereotype gives the namespace `Shop.Domain.Orders`, as a model drawn from existing code does. What the model states of where the type is decides before any guess from names, so `Order` is the one in that namespace, and `Id` is read there. An adopted solution had `MetadataNamingConvention`, `AssetRepositoryService`, `IconType` and `ToolCallUpdate` each resolve to a same-named type in another namespace.

```json case
{ "phase": 1, "base": "type-declared-twice", "cases": ["engine/ambiguous"], "requirements": ["R5", "R43"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "stereotypes": { "C#": { "Namespace": "Shop.Domain.Orders" } },
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" } }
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

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "order", "outcome": "verified", "at": "src/Domain/Orders/Order.cs:3" },
    { "kind": "member.exists", "element": "order-id", "outcome": "verified", "at": "src/Domain/Orders/Order.cs:5" }
  ]
}
```

## told-apart-by-its-project

The mirrored solution's `Shop.Domain` project sits in `src/Core`, and a `Legacy` project beside it still has an `Order` whose namespace reads `Shop.Domain`. The Domain package is named for the `Shop.Domain` project, so its `Order` is the one in that project's folder, whatever the other's namespace says: guessing from names alone would take the legacy copy, whose namespace shares more of the package's name.

```json case
{ "phase": 1, "cases": ["engine/ambiguous"], "requirements": ["R5", "R43"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order" }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } },
        "elements": [
          { "id": "solution", "type": "Visual Studio Solution", "name": "Shop",
            "children": [
              { "id": "domain-project", "type": "C# Project (.NET)", "name": "Shop.Domain" },
              { "id": "legacy-project", "type": "C# Project (.NET)", "name": "Legacy" }
            ] }
        ] }]
    }
  },
  "folderPaths": { "solution": ".", "domain-project": "src/Core", "legacy-project": "src/Legacy" }
}
```

```csharp file src/Core/Order.cs
namespace Shop.Core;

public class Order
{
}
```

```csharp file src/Legacy/Order.cs
namespace Shop.Domain;

public class Order
{
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "order", "outcome": "verified", "at": "src/Core/Order.cs:3" }
  ]
}
```

## told-apart-by-its-vocabularys-languages

A front end and its server share a folder, and each has an `OrderSummary`: the front end's TypeScript interface and the server's C# class. The storefront's house pack describes TypeScript (`languages`), so its Contract is the TypeScript one; a type in a language its vocabulary doesn't describe isn't a candidate. An adopted application's TypeScript View Model was located at a C# class of its name.

```json case
{ "phase": 4, "cases": ["engine/ambiguous"], "requirements": ["R5", "R43", "R51"], "packs": ["intent.core", "house.storefront"], "language": "typescript" }
```

```json pack
{
  "id": "house.storefront",
  "version": "1.0.0",
  "engine": "^1.0.0",
  "languages": ["typescript"],
  "designers": ["Front End"],
  "vocabulary": {
    "Front End": {
      "entries": [
        { "kind": "type.exists", "for": { "element": "Contract" }, "value": "self", "bindings": { "Name": "name" }, "own": ["Name"], "source": "the Contract" }
      ]
    }
  },
  "conventions": {
    "Front End": {
      "types": {
        "Contract": { "typeKinds": ["interface", "typeAlias", "class"], "find": "type", "note": "The storefront: a Contract is an exported interface, type or class" }
      }
    }
  }
}
```

```json model
{
  "designers": {
    "Front End": {
      "packages": [{
        "id": "storefront", "name": "Storefront",
        "elements": [
          { "id": "order-summary", "type": "Contract", "name": "OrderSummary" }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Storefront", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/api/types.ts
export interface OrderSummary {
    id: string;
}
```

```csharp file src/Server/OrderSummary.cs
namespace Storefront.Server;

public class OrderSummary
{
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "order-summary", "outcome": "verified", "at": "src/api/types.ts:1" }
  ]
}
```

## told-apart-by-its-implementation-path

Two C# classes are named `OrderViewModel`: the client's view model and a server type of the same name. The View Model's Implementation Path names its file, so it is the class there.

```json case
{ "phase": 6, "cases": ["engine/ambiguous"], "requirements": ["R5", "R43"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "client-app", "type": "User Interface Package",
        "elements": [
          { "id": "order-view-model", "type": "View Model", "name": "OrderViewModel",
            "stereotypes": { "Implementation": { "Path": "Client/Orders/OrderViewModel.cs" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client-app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Client/Orders/OrderViewModel.cs
namespace Shop.Client.Orders;

public class OrderViewModel
{
}
```

```csharp file src/Server/OrderViewModel.cs
namespace Shop.Server;

public class OrderViewModel
{
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "order-view-model", "outcome": "verified", "at": "src/Client/Orders/OrderViewModel.cs:3" }
  ]
}
```

## partial-type-is-one-type

`Order` is declared in two files, as the two parts of one partial class. That is one type, not two candidates: the type claim is verified, and the operation in the second part is found in it.

```json case
{ "phase": 1, "cases": ["engine/ambiguous"], "requirements": ["R37", "R43"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" } },
              { "id": "order-submitted-on", "type": "Attribute", "name": "SubmittedOn", "typeRef": { "type": "datetime", "nullable": true } },
              { "id": "order-submit", "type": "Operation", "name": "Submit" }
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

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public partial class Order
{
    public Guid Id { get; set; }

    public DateTime? SubmittedOn { get; private set; }
}
```

```csharp file src/Domain/Order.Behaviour.cs
namespace Shop.Domain;

public partial class Order
{
    public void Submit()
    {
        SubmittedOn ??= DateTime.UtcNow;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "order", "outcome": "verified" },
    { "kind": "member.exists", "element": "order-submit", "outcome": "verified", "at": "src/Domain/Order.Behaviour.cs:5" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "subject": "order", "count": 0 }
  ]
}
```
