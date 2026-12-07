# optin/unmodelled.index

The relational opt-in rule that reports an index the code declares in checked code that no index claim read: one no Index element or Index stereotype describes (rules.md, "Opt-in must be modelled rules"), whatever maps it, EF Core's `HasIndex`, JPA's `@Index`, `@UniqueConstraint` and `@Column(unique = true)`, or SQLAlchemy's `Index(...)`, `UniqueConstraint(...)` and `index=True` (those are `PythonWebTests`'). Common.Drift's `own` entry for indexes caught these. An index is a part of its class, so it is off until a Must Be Modelled rule chooses Members; an index is named by its database name, else by its entity and columns.

## on

`Buyer`'s `IX_Buyers_IdentityGuid` is modelled, as the Index stereotype's UniqueKey, and located by its claims. `IX_Buyers_Name` isn't modelled, and neither is the unnamed index on `Email`: each is reported where it is declared.

```json case
{ "phase": 4, "kinds": ["index.columns"], "cases": ["optin/unmodelled.index"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.efcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "buyer", "type": "Class", "name": "Buyer",
            "stereotypes": { "Table": {} },
            "children": [
              { "id": "buyer-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" }, "stereotypes": { "Primary Key": {} } },
              { "id": "buyer-identity-guid", "type": "Attribute", "name": "IdentityGuid", "typeRef": { "type": "string" },
                "stereotypes": { "Index": { "UniqueKey": "IX_Buyers_IdentityGuid", "Order": 1, "IsUnique": true } } },
              { "id": "buyer-name", "type": "Attribute", "name": "Name", "typeRef": { "type": "string" } },
              { "id": "buyer-email", "type": "Attribute", "name": "Email", "typeRef": { "type": "string" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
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

```csharp file src/Domain/Buyer.cs
namespace Ordering.Domain;

public class Buyer
{
    public int Id { get; private set; }

    public string IdentityGuid { get; private set; }

    public string Name { get; private set; }

    public string Email { get; private set; }
}
```

```csharp file src/Infrastructure/Persistence/BuyerConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ordering.Domain;

namespace Ordering.Infrastructure.Persistence;

public class BuyerConfiguration : IEntityTypeConfiguration<Buyer>
{
    public void Configure(EntityTypeBuilder<Buyer> builder)
    {
        builder.HasIndex(b => b.IdentityGuid).HasDatabaseName("IX_Buyers_IdentityGuid").IsUnique();
        builder.HasIndex(b => b.Name, "IX_Buyers_Name");
        builder.HasIndex(b => b.Email);
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.index", "severity": "error", "subject": "src/Infrastructure/Persistence/BuyerConfiguration.cs:12",
      "messageContains": "The index `IX_Buyers_Name` on `Buyer` isn't in the model." },
    { "rule": "optin/unmodelled.index", "severity": "error", "subject": "src/Infrastructure/Persistence/BuyerConfiguration.cs:13", "messageContains": "`Buyer(Email)`" },
    { "rule": "optin/unmodelled.index", "subject": "src/Infrastructure/Persistence/BuyerConfiguration.cs:11", "count": 0, "note": "Modelled, so located" }
  ]
}
```

## off-by-default

The same model and code with no Must Be Modelled rule choosing Members: nothing is reported.

```json case
{ "phase": 4, "base": "on", "kinds": ["index.columns"], "cases": ["optin/unmodelled.index"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.efcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "buyer", "type": "Class", "name": "Buyer",
            "stereotypes": { "Table": {} },
            "children": [
              { "id": "buyer-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" }, "stereotypes": { "Primary Key": {} } },
              { "id": "buyer-identity-guid", "type": "Attribute", "name": "IdentityGuid", "typeRef": { "type": "string" },
                "stereotypes": { "Index": { "UniqueKey": "IX_Buyers_IdentityGuid", "Order": 1, "IsUnique": true } } },
              { "id": "buyer-name", "type": "Attribute", "name": "Name", "typeRef": { "type": "string" } },
              { "id": "buyer-email", "type": "Attribute", "name": "Email", "typeRef": { "type": "string" } }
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
  "findings": [
    { "rule": "optin/unmodelled.index", "count": 0 }
  ]
}
```

## java-on

A JPA entity's indexes: `ix_orders_customer` in `@Table(indexes)` is modelled, as the Index stereotype's UniqueKey on `CustomerId`, and read by its claims. `ix_orders_placed` beside it, the `@UniqueConstraint` `uq_orders_reference` and `email`'s `@Column(unique = true)` aren't modelled: each is reported where it is declared, a column's unique constraint by its entity and column.

```json case
{ "phase": 4, "kinds": ["index.columns"], "cases": ["optin/unmodelled.index"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.java", "intent.jpa"], "language": "java" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "stereotypes": { "Table": { "Name": "orders" } },
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } },
              { "id": "order-customer-id", "type": "Attribute", "name": "CustomerId", "typeRef": { "type": "guid" },
                "stereotypes": { "Index": { "UniqueKey": "ix_orders_customer", "Order": 1, "IsUnique": false } } },
              { "id": "order-placed-at", "type": "Attribute", "name": "PlacedAt", "typeRef": { "type": "datetime" } },
              { "id": "order-reference", "type": "Attribute", "name": "Reference", "typeRef": { "type": "string" } },
              { "id": "order-email", "type": "Attribute", "name": "Email", "typeRef": { "type": "string" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Members"] } } }
        ] }]
    }
  }
}
```

```java file src/main/java/com/shop/domain/Order.java
package com.shop.domain;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Index;
import jakarta.persistence.Table;
import jakarta.persistence.UniqueConstraint;
import java.time.Instant;
import java.util.UUID;

@Entity
@Table(name = "orders",
    indexes = {
        @Index(name = "ix_orders_customer", columnList = "customer_id"),
        @Index(name = "ix_orders_placed", columnList = "placed_at")
    },
    uniqueConstraints = @UniqueConstraint(name = "uq_orders_reference", columnNames = "reference"))
public class Order {
    @Id
    private UUID id;

    @Column(name = "customer_id", nullable = false)
    private UUID customerId;

    @Column(name = "placed_at")
    private Instant placedAt;

    private String reference;

    @Column(unique = true)
    private String email;
}
```

```json expect
{
  "claims": [
    { "kind": "index.columns", "element": "order", "key": "ix_orders_customer", "outcome": "verified",
      "expected": "CustomerId", "actual": "CustomerId", "at": "src/main/java/com/shop/domain/Order.java:15" }
  ],
  "findings": [
    { "rule": "optin/unmodelled.index", "severity": "error", "subject": "src/main/java/com/shop/domain/Order.java:16",
      "messageContains": "The index `ix_orders_placed` on `Order` isn't in the model." },
    { "rule": "optin/unmodelled.index", "severity": "error", "subject": "src/main/java/com/shop/domain/Order.java:18", "messageContains": "`uq_orders_reference`" },
    { "rule": "optin/unmodelled.index", "severity": "error", "subject": "src/main/java/com/shop/domain/Order.java:31", "messageContains": "`Order(email)`" },
    { "rule": "optin/unmodelled.index", "subject": "src/main/java/com/shop/domain/Order.java:15", "count": 0, "note": "Modelled, so read by its claims" }
  ]
}
```
