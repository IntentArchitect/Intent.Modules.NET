# type.namespace

Intent.Common.CSharp's `C#` stereotype marks a type the code already has, and its Namespace says where: a code fact, so it is a `type.namespace` claim on the element's located type, compared exactly. Its Type, Is Primitive and Is Collection say how the Software Factory's templates write a reference to the type, so they are non-claims in every designer, as is Intent.Common.TypeScript's `TypeScript` stereotype (its Type and Import From). An adopted solution's model held both on its Services enums, each reported as a stereotype no pack reads.

## csharp-namespace-verified

`OrderStatus`'s `C#` stereotype says it is in `Shop.Contracts`, and it is. Its other `C#` properties and its `TypeScript` stereotype say how generators write it, so nothing reports them as unread.

```json case
{ "phase": 1, "kinds": ["type.namespace"], "cases": ["engine/noVocabulary"], "requirements": ["R2", "R6", "R32"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "order-status", "type": "Enum", "name": "OrderStatus",
            "stereotypes": {
              "C#": { "Type": "OrderStatus", "Namespace": "Shop.Contracts", "Is Primitive": "false", "Is Collection": "false" },
              "TypeScript": { "Type": "App.Contracts.OrderStatus", "Import From": "./contracts" }
            },
            "children": [
              { "id": "order-status-open", "type": "Enum-Literal", "name": "Open" }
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

```csharp file src/Contracts/OrderStatus.cs
namespace Shop.Contracts;

public enum OrderStatus
{
    Open
}
```

```json expect
{
  "claims": [
    { "kind": "type.namespace", "element": "order-status", "outcome": "verified", "expected": "Shop.Contracts", "actual": "Shop.Contracts", "at": "src/Contracts/OrderStatus.cs:3" }
  ],
  "findings": [
    { "rule": "engine/noVocabulary", "count": 0, "note": "Namespace is read; Type, Is Primitive, Is Collection and the TypeScript stereotype are non-claims in every designer." }
  ]
}
```

## csharp-namespace-blocked

The enum isn't in the code: its namespace waits on it, which is its `type.exists` finding.

```json case
{ "phase": 1, "base": "csharp-namespace-verified", "kinds": ["type.namespace"], "cases": ["engine/blocked"], "requirements": ["R5"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```csharp file src/Contracts/OrderStatus.cs
namespace Shop.Contracts;

public static class Statuses
{
}
```

```json expect
{
  "claims": [
    { "kind": "type.namespace", "element": "order-status", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "type.exists" }
  ],
  "findings": [
    { "rule": "claim/type.namespace", "count": 0, "note": "A blocked claim has no finding of its own" }
  ]
}
```

## csharp-namespace-contradicted

The enum has moved to `Shop.Domain`, and the `C#` stereotype still says `Shop.Contracts`.

```json case
{ "phase": 1, "base": "csharp-namespace-verified", "kinds": ["type.namespace"], "requirements": ["R1", "R8"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```csharp file src/Contracts/OrderStatus.cs
namespace Shop.Domain;

public enum OrderStatus
{
    Open
}
```

```json expect
{
  "claims": [
    { "kind": "type.namespace", "element": "order-status", "outcome": "contradicted", "expected": "Shop.Contracts", "actual": "Shop.Domain" }
  ],
  "findings": [
    { "rule": "claim/type.namespace", "severity": "error", "subject": "order-status" }
  ]
}
```
