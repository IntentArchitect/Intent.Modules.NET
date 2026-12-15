# type.kind

The kind of code type the model means (R41). `type.exists` finds the element's type by name among every kind the language has, narrowed only by the conventions' locations (R43); `type.kind` then checks the kind it found is one the element type's conventions allow. The expected value is that set of kinds (`enum, typeAlias` for an Enum, as TypeScript and Python write one as a union of literals; `class, record` for a Class) and the comparer is `within`. So a class written in eShop's older `Enumeration` style is found, and reported as the wrong kind rather than as missing.

## verified

The Enum `OrderStatus` is a C# `enum`.

```json case
{ "phase": 1, "kinds": ["type.kind"], "traces": ["ESC-DOM-13"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order-status", "type": "Enum", "name": "OrderStatus",
            "children": [
              { "id": "order-status-submitted", "type": "Enum-Literal", "name": "Submitted" },
              { "id": "order-status-paid", "type": "Enum-Literal", "name": "Paid" }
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

```csharp file src/Domain/Orders/OrderStatus.cs
namespace Shop.Domain.Orders;

public enum OrderStatus
{
    Submitted,
    Paid
}
```

```json expect
{
  "claims": [
    { "kind": "type.kind", "element": "order-status", "outcome": "verified", "expected": "enum, typeAlias", "actual": "enum",
      "at": "src/Domain/Orders/OrderStatus.cs:3" }
  ]
}
```

## contradicted

The code keeps eShop's older `Enumeration` pattern: `OrderStatus` is a class with static instances. The type is there, so `type.exists` is verified; its kind isn't the one the model states, so `type.kind` is contradicted, naming both kinds and the line (R11, R14).

```json case
{ "phase": 1, "base": "verified", "kinds": ["type.exists", "type.kind"], "traces": ["ESC-DOM-13"], "requirements": ["R1", "R11", "R14"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Domain/Orders/OrderStatus.cs
namespace Shop.Domain.Orders;

public class OrderStatus : Enumeration
{
    public static OrderStatus Submitted = new(1, nameof(Submitted));
    public static OrderStatus Paid = new(2, nameof(Paid));

    public OrderStatus(int id, string name) : base(id, name) { }
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "order-status", "outcome": "verified", "at": "src/Domain/Orders/OrderStatus.cs:3" },
    { "kind": "type.kind", "element": "order-status", "outcome": "contradicted", "expected": "enum, typeAlias", "actual": "class",
      "at": "src/Domain/Orders/OrderStatus.cs:3" }
  ],
  "findings": [
    { "rule": "claim/type.kind", "severity": "error", "subject": "order-status", "messageContains": "OrderStatus" }
  ]
}
```

## blocked

`OrderStatus` isn't in the code at all. Its kind has nothing to be read from: `type.kind` is can't verify, `blocked` behind the contradicted `type.exists`, and only the missing type is reported (R5).

```json case
{ "phase": 1, "base": "verified", "without": ["src/Domain/Orders/OrderStatus.cs"], "kinds": ["type.exists", "type.kind"], "cases": ["engine/blocked"], "requirements": ["R5", "R8"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Domain/Orders/Order.cs
namespace Shop.Domain.Orders;

public class Order
{
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "order-status", "outcome": "contradicted" },
    { "kind": "type.kind", "element": "order-status", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "type.exists" }
  ],
  "findings": [
    { "rule": "claim/type.exists", "severity": "error", "subject": "order-status", "messageContains": "isn't in the code" },
    { "rule": "claim/type.kind", "count": 0, "note": "A blocked claim has no finding of its own" }
  ]
}
```

## class-as-record

A Class may be a class or a record, so its expected value is both kinds, and a record is within them.

```json case
{ "phase": 1, "kinds": ["type.kind"], "traces": ["ESC-DOM-13"], "requirements": ["R2", "R10", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "address", "type": "Class", "name": "Address",
            "children": [
              { "id": "address-street", "type": "Attribute", "name": "Street", "typeRef": { "type": "string" } }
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

```csharp file src/Domain/Orders/Address.cs
namespace Shop.Domain.Orders;

public record Address(string Street);
```

```json expect
{
  "claims": [
    { "kind": "type.kind", "element": "address", "outcome": "verified", "expected": "class, record", "actual": "record",
      "at": "src/Domain/Orders/Address.cs:3" }
  ]
}
```

## class-as-interface

The code declares `Address` as an interface. It is still the type named `Address`, so `type.exists` is verified, and its kind isn't one a Class allows.

```json case
{ "phase": 1, "base": "class-as-record", "kinds": ["type.exists", "type.kind"], "traces": ["ESC-DOM-13"], "requirements": ["R1", "R11", "R43"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Domain/Orders/Address.cs
namespace Shop.Domain.Orders;

public interface Address
{
    string Street { get; }
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "address", "outcome": "verified", "at": "src/Domain/Orders/Address.cs:3" },
    { "kind": "type.kind", "element": "address", "outcome": "contradicted", "expected": "class, record", "actual": "interface",
      "at": "src/Domain/Orders/Address.cs:3" }
  ],
  "findings": [
    { "rule": "claim/type.kind", "severity": "error", "subject": "address", "messageContains": "interface" }
  ]
}
```

## java-verified

The same claim over Java: the Enum is a Java `enum`, read through the Java reader and language profile (R33, R42).

```json case
{ "phase": 4, "kinds": ["type.kind"], "traces": ["JAV-DOM-04"], "requirements": ["R2", "R33", "R42"], "packs": ["intent.core", "intent.domain", "intent.java"], "language": "java" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order-status", "type": "Enum", "name": "OrderStatus",
            "children": [
              { "id": "order-status-placed", "type": "Enum-Literal", "name": "Placed" },
              { "id": "order-status-shipped", "type": "Enum-Literal", "name": "Shipped" }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/shop/domain/OrderStatus.java
package com.shop.domain;

public enum OrderStatus { Placed, Shipped }
```

```json expect
{
  "claims": [
    { "kind": "type.kind", "element": "order-status", "outcome": "verified", "expected": "enum, typeAlias", "actual": "enum",
      "at": "src/main/java/com/shop/domain/OrderStatus.java:3" }
  ]
}
```

## java-contradicted

The Java code holds the statuses as string constants on a helper class. The spike reported it as "not a Java `enum`"; here `type.kind` is contradicted, `enum` against `class`.

```json case
{ "phase": 4, "base": "java-verified", "kinds": ["type.kind"], "traces": ["JAV-DOM-04"], "requirements": ["R1", "R11", "R33"], "packs": ["intent.core", "intent.domain", "intent.java"], "language": "java" }
```

```java file src/main/java/com/shop/domain/OrderStatus.java
package com.shop.domain;

public final class OrderStatus {
    public static final String PLACED = "Placed";
    public static final String SHIPPED = "Shipped";

    private OrderStatus() {
    }
}
```

```json expect
{
  "claims": [
    { "kind": "type.kind", "element": "order-status", "outcome": "contradicted", "expected": "enum, typeAlias", "actual": "class",
      "at": "src/main/java/com/shop/domain/OrderStatus.java:3" }
  ],
  "findings": [
    { "rule": "claim/type.kind", "severity": "error", "subject": "order-status" }
  ]
}
```

## data-contract-as-struct

A Data Contract is a class, a record or a struct (user decision, 2026-12-11), as a DTO and an Eventing DTO are. `Money` is a `struct`, so its kind is verified.

```json case
{ "phase": 1, "kinds": ["type.exists", "type.kind"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "money", "type": "Data Contract", "name": "Money",
            "children": [
              { "id": "money-amount", "type": "Attribute", "name": "Amount", "typeRef": { "type": "decimal" } }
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

```csharp file src/Domain/Contracts/Money.cs
namespace Shop.Domain.Contracts;

public struct Money
{
    public decimal Amount { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "type.exists", "element": "money", "outcome": "verified", "at": "src/Domain/Contracts/Money.cs:3" },
    { "kind": "type.kind", "element": "money", "outcome": "verified", "expected": "class, record, struct", "actual": "struct",
      "at": "src/Domain/Contracts/Money.cs:3" }
  ]
}
```

## dto-as-struct

A DTO may be a `struct`: `PriceDto` is a `readonly record struct`, verified. `OrderDto` is an interface, which no DTO is, so it is reported as the wrong kind.

```json case
{ "phase": 1, "kinds": ["type.exists", "type.kind"], "requirements": ["R2", "R11", "R41"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "price-dto", "type": "DTO", "name": "PriceDto",
            "children": [
              { "id": "price-dto-amount", "type": "DTO-Field", "name": "Amount", "typeRef": { "type": "decimal" } }
            ] },
          { "id": "order-dto", "type": "DTO", "name": "OrderDto",
            "children": [
              { "id": "order-dto-id", "type": "DTO-Field", "name": "Id", "typeRef": { "type": "guid" } }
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

```csharp file src/Application/PriceDto.cs
namespace Shop.Application;

public readonly record struct PriceDto(decimal Amount);
```

```csharp file src/Application/OrderDto.cs
namespace Shop.Application;

public interface OrderDto
{
    Guid Id { get; }
}
```

```json expect
{
  "claims": [
    { "kind": "type.kind", "element": "price-dto", "outcome": "verified", "expected": "class, record, struct, typeAlias", "actual": "struct",
      "at": "src/Application/PriceDto.cs:3" },
    { "kind": "type.kind", "element": "order-dto", "outcome": "contradicted", "expected": "class, record, struct, typeAlias", "actual": "interface",
      "at": "src/Application/OrderDto.cs:3" }
  ],
  "findings": [
    { "rule": "claim/type.kind", "severity": "error", "subject": "order-dto" },
    { "rule": "claim/type.kind", "count": 1 }
  ]
}
```

## react-context-provider-store

A React Context provider holds what its consumers share, which is what a Store is: the `AuthProvider` class component renders `<AuthContext.Provider value={...}>`, so it is the Store's code, though it is a component. `Header` provides nothing, so as a Store it is the wrong kind of code.

```json case
{ "phase": "later", "kinds": ["type.kind"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "spa", "name": "Spa", "type": "User Interface Package",
        "elements": [
          { "id": "auth-provider", "type": "Store", "name": "AuthProvider" },
          { "id": "header", "type": "Store", "name": "Header" }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "spa", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```jsx file src/providers/authProvider.jsx
import React, { Component } from 'react';

const AuthContext = React.createContext({});

export const AuthConsumer = AuthContext.Consumer;

export class AuthProvider extends Component {
  render() {
    return <AuthContext.Provider value={{ user: null }}>{this.props.children}</AuthContext.Provider>;
  }
}
```

```jsx file src/components/Header.jsx
import React from 'react';

export default function Header() {
  return <header>Header</header>;
}
```

```json expect
{
  "claims": [
    { "kind": "type.kind", "element": "auth-provider", "outcome": "verified", "at": "src/providers/authProvider.jsx:9" },
    { "kind": "type.kind", "element": "header", "outcome": "contradicted", "expected": "class, module, object", "actual": "component" }
  ],
  "findings": [
    { "rule": "claim/type.kind", "severity": "error", "subject": "header" }
  ]
}
```
