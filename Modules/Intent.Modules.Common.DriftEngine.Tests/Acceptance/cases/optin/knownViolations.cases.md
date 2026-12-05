# optin/knownViolations

A rule element's known violations list (rules.md, "Known violations"; guardrails plan, decision 6): the violations the code had when the rule was turned on, committed beside the application's `.application.config` in `known-violations/`, one file per rule named for it (`Domain__domainru.json` for the rule `Domain` whose id starts `domain-ru`). The rule doesn't report what its list holds. A violation is recognised by its rule, file, enclosing member and the key its rule gives, never by its line; one the code moved is recognised by its rule and key in the same file, then in any file. A violation fixed leaves the list, and the run gives the list's new text for the host to stage; a list grows only by hand, from the entry each finding gives (R61).

Each case's Must Be Modelled rule `Domain` chooses Types and Interactions on the Root Folder. `Buyer` isn't modelled, and `Order.Start` raises `OrderStartedDomainEvent` with no Domain Event Origin: two violations, both on the list.

## held

Both violations are on the list, so the rule reports neither, and the list stays as it is. The log says what the lists held.

```json case
{ "phase": 2, "cases": ["optin/unmodelled.type", "optin/unmodelled.interaction"], "requirements": ["R49", "R61"], "packs": ["intent.core", "intent.domain", "house.ordering"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order" },
          { "id": "order-started", "type": "Domain Event", "name": "OrderStartedDomainEvent",
            "children": [
              { "id": "order-started-user-id", "type": "Property", "name": "UserId", "typeRef": { "type": "string" } }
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
          { "id": "domain-rule", "type": "Must Be Modelled", "name": "Domain", "stereotypes": { "Must Be Modelled": { "What": ["Types", "Interactions"] } } }
        ] }]
    }
  }
}
```

```json pack
{
  "id": "house.ordering",
  "version": "1.0.0",
  "requires": [{ "id": "intent.domain", "version": "^1.0.0" }],
  "languages": ["csharp"],
  "designers": ["Domain"],
  "conventions": {
    "Domain": {
      "interactions": [
        { "kind": "raise", "find": "type > call with \\bAddDomainEvent\\(new (\\w+)\\(", "name": "{Class} raises $1", "files": "src/Domain/**/*.cs", "note": "SeedWork's AddDomainEvent with a new event" }
      ]
    }
  }
}
```

```csharp file src/Domain/OrderAggregate/Order.cs
namespace Ordering.Domain.OrderAggregate;

public class Order : Entity, IAggregateRoot
{
    public void Start(string userId)
    {
        AddDomainEvent(new OrderStartedDomainEvent(userId));
    }
}
```

```csharp file src/Domain/Events/OrderStartedDomainEvent.cs
namespace Ordering.Domain.Events;

public record OrderStartedDomainEvent(string UserId) : INotification;
```

```csharp file src/Domain/BuyerAggregate/Buyer.cs
namespace Ordering.Domain.BuyerAggregate;

public class Buyer : Entity, IAggregateRoot
{
    public string Name { get; private set; }
}
```

```json known Domain__domainru.json
{
  "violations": [
    { "rule": "optin/unmodelled.type", "file": "src/Domain/BuyerAggregate/Buyer.cs", "member": "Buyer", "key": "Buyer" },
    { "rule": "optin/unmodelled.interaction", "file": "src/Domain/OrderAggregate/Order.cs", "member": "Order.Start", "key": "AddDomainEvent OrderStartedDomainEvent" }
  ]
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.type", "count": 0, "note": "Buyer is a known violation" },
    { "rule": "optin/unmodelled.interaction", "count": 0, "note": "The raise is a known violation" },
    { "rule": "optin/knownViolations", "severity": "info", "messageContains": "Known violations: 2 held in 1 list, 0 fixed and 0 moved." },
    { "rule": "config/knownViolations", "count": 0 }
  ],
  "knownViolations": { "Domain__domainru.json": null }
}
```

## new-violation

`PaymentMethod` is added and isn't modelled. The list doesn't hold it, so it is reported, an error, and its finding gives the line that would hold it, for when the team asks to accept it. The list itself is left alone: it grows only by hand.

```json case
{ "phase": 2, "base": "held", "cases": ["optin/unmodelled.type"], "requirements": ["R61"], "packs": ["intent.core", "intent.domain", "house.ordering"], "language": "csharp" }
```

```csharp file src/Domain/BuyerAggregate/PaymentMethod.cs
namespace Ordering.Domain.BuyerAggregate;

public class PaymentMethod : Entity
{
    public string CardNumber { get; private set; }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.type", "severity": "error", "subject": "src/Domain/BuyerAggregate/PaymentMethod.cs:3",
      "messageContains": "Only when asked to accept it as a known violation, add `{ \"rule\": \"optin/unmodelled.type\", \"file\": \"src/Domain/BuyerAggregate/PaymentMethod.cs\", \"member\": \"PaymentMethod\", \"key\": \"PaymentMethod\" }` to `known-violations/Domain__domainru.json`." },
    { "rule": "optin/unmodelled.type", "subject": "src/Domain/BuyerAggregate/Buyer.cs:3", "count": 0 },
    { "rule": "optin/unmodelled.interaction", "count": 0 }
  ],
  "knownViolations": { "Domain__domainru.json": null }
}
```

## fixed

`Buyer` is gone, so its violation is fixed: the list loses it, and the run gives the list as it now is, for the host to stage beside the change that fixed it.

```json case
{ "phase": 2, "base": "held", "without": ["src/Domain/BuyerAggregate/Buyer.cs"], "cases": ["optin/unmodelled.type"], "requirements": ["R61"], "packs": ["intent.core", "intent.domain", "house.ordering"], "language": "csharp" }
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.type", "count": 0 },
    { "rule": "optin/unmodelled.interaction", "count": 0 },
    { "rule": "optin/knownViolations", "severity": "info", "messageContains": "Known violations: 1 held in 1 list, 1 fixed and 0 moved, so `known-violations/Domain__domainru.json` changes." }
  ],
  "knownViolations": {
    "Domain__domainru.json": [
      { "rule": "optin/unmodelled.interaction", "file": "src/Domain/OrderAggregate/Order.cs", "member": "Order.Start", "key": "AddDomainEvent OrderStartedDomainEvent" }
    ]
  }
}
```

## extracted-method

The raise moves into a method of its own, `RaiseStarted`. Its member changed and its key didn't, so it is the same violation, moved, not a new one: nothing is reported, and the list says where it is now.

```json case
{ "phase": 2, "base": "held", "cases": ["optin/unmodelled.interaction"], "requirements": ["R61"], "packs": ["intent.core", "intent.domain", "house.ordering"], "language": "csharp" }
```

```csharp file src/Domain/OrderAggregate/Order.cs
namespace Ordering.Domain.OrderAggregate;

public class Order : Entity, IAggregateRoot
{
    public void Start(string userId)
    {
        RaiseStarted(userId);
    }

    private void RaiseStarted(string userId)
    {
        AddDomainEvent(new OrderStartedDomainEvent(userId));
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.type", "count": 0 },
    { "rule": "optin/unmodelled.interaction", "count": 0, "note": "The raise moved, so it is still known" },
    { "rule": "optin/knownViolations", "severity": "info", "messageContains": "Known violations: 2 held in 1 list, 0 fixed and 1 moved" }
  ],
  "knownViolations": {
    "Domain__domainru.json": [
      { "rule": "optin/unmodelled.type", "file": "src/Domain/BuyerAggregate/Buyer.cs", "member": "Buyer", "key": "Buyer" },
      { "rule": "optin/unmodelled.interaction", "file": "src/Domain/OrderAggregate/Order.cs", "member": "Order.RaiseStarted", "key": "AddDomainEvent OrderStartedDomainEvent" }
    ]
  }
}
```

## moved-file

`Buyer` moves to another folder. Its file changed and its key didn't, so it is still known, and the list says where it is now.

```json case
{ "phase": 2, "base": "held", "without": ["src/Domain/BuyerAggregate/Buyer.cs"], "cases": ["optin/unmodelled.type"], "requirements": ["R61"], "packs": ["intent.core", "intent.domain", "house.ordering"], "language": "csharp" }
```

```csharp file src/Domain/Buyers/Buyer.cs
namespace Ordering.Domain.Buyers;

public class Buyer : Entity, IAggregateRoot
{
    public string Name { get; private set; }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.type", "count": 0 },
    { "rule": "optin/unmodelled.interaction", "count": 0 }
  ],
  "knownViolations": {
    "Domain__domainru.json": [
      { "rule": "optin/unmodelled.type", "file": "src/Domain/Buyers/Buyer.cs", "member": "Buyer", "key": "Buyer" },
      { "rule": "optin/unmodelled.interaction", "file": "src/Domain/OrderAggregate/Order.cs", "member": "Order.Start", "key": "AddDomainEvent OrderStartedDomainEvent" }
    ]
  }
}
```

## member-left-out

A line written by hand without its member is still recognised, by its rule and key in its file, and the run writes the member in.

```json case
{ "phase": 2, "base": "held", "cases": ["optin/unmodelled.type"], "requirements": ["R61"], "packs": ["intent.core", "intent.domain", "house.ordering"], "language": "csharp" }
```

```json known Domain__domainru.json
{
  "violations": [
    { "rule": "optin/unmodelled.type", "file": "src/Domain/BuyerAggregate/Buyer.cs", "key": "Buyer" },
    { "rule": "optin/unmodelled.interaction", "file": "src/Domain/OrderAggregate/Order.cs", "member": "Order.Start", "key": "AddDomainEvent OrderStartedDomainEvent" }
  ]
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.type", "count": 0 }
  ],
  "knownViolations": {
    "Domain__domainru.json": [
      { "rule": "optin/unmodelled.type", "file": "src/Domain/BuyerAggregate/Buyer.cs", "member": "Buyer", "key": "Buyer" },
      { "rule": "optin/unmodelled.interaction", "file": "src/Domain/OrderAggregate/Order.cs", "member": "Order.Start", "key": "AddDomainEvent OrderStartedDomainEvent" }
    ]
  }
}
```

## no-rule

A second list ends with a short id no rule element's id starts with: its rule was removed. It is a configuration error naming the list, which is deleted by hand, as a run can't delete a file. The rule's own list still holds its violations.

```json case
{ "phase": 2, "base": "held", "cases": ["optin/unmodelled.type"], "requirements": ["R61"], "packs": ["intent.core", "intent.domain", "house.ordering"], "language": "csharp" }
```

```json known Removed__0a1b2c3d.json
{
  "violations": [
    { "rule": "optin/unmodelled.type", "file": "src/Domain/BuyerAggregate/Buyer.cs", "member": "Buyer", "key": "Buyer" }
  ]
}
```

```json expect
{
  "findings": [
    { "rule": "config/knownViolations", "severity": "error", "messageContains": "The known violations list `known-violations/Removed__0a1b2c3d.json` is no rule element's" },
    { "rule": "optin/unmodelled.type", "count": 0 }
  ],
  "knownViolations": { "Domain__domainru.json": null, "Removed__0a1b2c3d.json": null }
}
```

## unreadable

The rule's list has no `violations` array: its key is misspelt. It is a configuration error on the rule, and until it is corrected the rule reports every violation it finds; the list is left as it is.

```json case
{ "phase": 2, "base": "held", "cases": ["optin/unmodelled.type", "optin/unmodelled.interaction"], "requirements": ["R61"], "packs": ["intent.core", "intent.domain", "house.ordering"], "language": "csharp" }
```

```json known Domain__domainru.json
{
  "violation": [
    { "rule": "optin/unmodelled.type", "file": "src/Domain/BuyerAggregate/Buyer.cs", "member": "Buyer", "key": "Buyer" }
  ]
}
```

```json expect
{
  "findings": [
    { "rule": "config/knownViolations", "severity": "error", "subject": "domain-rule", "messageContains": "can't be read: it has no `violations` array" },
    { "rule": "optin/unmodelled.type", "severity": "error", "subject": "src/Domain/BuyerAggregate/Buyer.cs:3" },
    { "rule": "optin/unmodelled.interaction", "severity": "error", "subject": "src/Domain/OrderAggregate/Order.cs:7" }
  ],
  "knownViolations": { "Domain__domainru.json": null }
}
```
