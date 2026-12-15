# engine/noRule

A claim exists because the model states it; whether anything can check it depends on the active packs. Vocabulary and rules ship separately: the Domain pack says what the Table stereotype states, and the EF Core pack says where EF Core code states it. With no active rule for a claim's kind on its element, the claim is can't verify, `noRule` (outcome step 1), an error like every can't verify, so a model never looks checked when nothing read it (R5).

## vocabulary-without-rule

`Order`'s Table stereotype names its table and schema, and the code configures both. Only the core and Domain packs are active, so the table claims exist but no rule reads them: each is can't verify, `noRule`, and its finding says no rule in the active packs reads it. Installing the stack that brings `intent.efcore` is the fix: every installed pack runs. The structure claims, which the core pack reads, are verified as usual.

```json case
{ "phase": 1, "cases": ["engine/noRule"], "requirements": ["R1", "R5"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "stereotypes": { "Table": { "Name": "Orders", "Schema": "sales" } },
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" },
                "stereotypes": { "Primary Key": {} } }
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

```csharp file src/Infrastructure/Persistence/OrderConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain;

namespace Shop.Infrastructure.Persistence;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", "sales");

        builder.HasKey(x => x.Id);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "table.name", "element": "order", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "table.schema", "element": "order", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "type.exists", "element": "order", "outcome": "verified", "at": "src/Domain/Order.cs:3" }
  ],
  "findings": [
    { "rule": "claim/table.schema", "severity": "error", "subject": "order", "messageContains": "no rule" }
  ]
}
```

## one-finding-per-cause

`Order` and `Customer` both name their tables, and no rule reads a table's name. The two claims share a cause: the same kind, can't verify for the same reason. They are one finding that gives the count and names the elements, not one for each, and each claim keeps its own outcome. `Order` alone states a schema, so that claim's finding stays its own, on `Order`.

```json case
{ "phase": 1, "base": "vocabulary-without-rule", "cases": ["engine/noRule"], "requirements": ["R1", "R5"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "stereotypes": { "Table": { "Name": "Orders", "Schema": "sales" } },
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" },
                "stereotypes": { "Primary Key": {} } }
            ] },
          { "id": "customer", "type": "Class", "name": "Customer",
            "stereotypes": { "Table": { "Name": "Customers" } },
            "children": [
              { "id": "customer-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" },
                "stereotypes": { "Primary Key": {} } }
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

```csharp file src/Domain/Customer.cs
namespace Shop.Domain;

public class Customer
{
    public Guid Id { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "table.name", "element": "order", "outcome": "cantVerify", "reason": "noRule" },
    { "kind": "table.name", "element": "customer", "outcome": "cantVerify", "reason": "noRule" }
  ],
  "findings": [
    { "rule": "claim/table.name", "severity": "error", "messageContains": "can't be verified for 2 Classes (noRule)" },
    { "rule": "claim/table.name", "severity": "error", "messageContains": "They are: `Order`, `Customer`." },
    { "rule": "claim/table.name", "subject": "order", "count": 0, "note": "One finding for the cause, not one per element" },
    { "rule": "claim/table.name", "subject": "customer", "count": 0 },
    { "rule": "claim/table.schema", "severity": "error", "subject": "order", "messageContains": "no rule" }
  ]
}
```

## no-shadow-file-from-another-languages-reader

A TypeScript Domain Service states its container lifetime, which only .NET's container registrations are read for (`intent.dependencyinjection` reads C#). The tests folder, which no scope row includes, has `OrderPricing.spec.ts`, named for the service. A reader of another language reading the kind says nothing of where TypeScript code would state it, so the file isn't guessed to hold it: no rule reads the claim, with no `may hold it`. An adoption had about 170 claims of a TypeScript client said to be held by its test files.

```json case
{ "phase": "later", "kinds": ["service.lifetime"], "cases": ["engine/noRule"], "requirements": ["R5", "R25"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "typescript" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order-pricing", "type": "Domain Service", "name": "OrderPricing",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Scoped" } } }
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

```typescript file src/domain/order-pricing.ts
export class OrderPricing {
    total(prices: number[]): number {
        return prices.reduce((a, b) => a + b, 0);
    }
}
```

```typescript file tests/OrderPricing.spec.ts
import { OrderPricing } from "../src/domain/order-pricing";

it("totals", () => expect(new OrderPricing().total([1, 2])).toBe(3));
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "order-pricing", "outcome": "cantVerify", "reason": "noRule" }
  ],
  "findings": [
    { "rule": "claim/service.lifetime", "severity": "error", "subject": "order-pricing", "messageContains": "no rule" },
    { "rule": "claim/service.lifetime", "messageContains": "may hold it", "count": 0 }
  ]
}
```

## no-shadow-file-named-only-by-a-members-name

A dialog's Property `model` is read from no router; its file is in scope. The tests folder, which no scope row includes, has `modelling-lifecycle.spec.ts`, whose name starts with the Property's own name and with nothing of the dialog's. A file that would state a member's claim is named for its type, as a configuration is named for its entity, so no file is guessed to hold it. An adoption's `DesignerSettingsDialog.model` was said to be held by its end-to-end test.

```json case
{ "phase": "later", "kinds": ["property.query"], "cases": ["engine/noRule"], "requirements": ["R5", "R25"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "Client", "type": "User Interface Package",
        "elements": [
          { "id": "settings-dialog", "type": "Dialog", "name": "DesignerSettingsDialog", "children": [
            { "id": "settings-dialog-model", "type": "Property", "name": "model", "typeRef": { "type": "string" }, "stereotypes": { "Query Parameter": {} } }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/dialogs/designer-settings-dialog.ts
export class DesignerSettingsDialog {
    model: string = "";
}
```

```typescript file tests/e2e/modelling-lifecycle.spec.ts
it("models", () => expect(1).toBe(1));
```

```json expect
{
  "claims": [
    { "kind": "property.query", "element": "settings-dialog-model", "outcome": "cantVerify", "reason": "noRule" }
  ],
  "findings": [
    { "rule": "claim/property.query", "messageContains": "may hold it", "count": 0 }
  ]
}
```
