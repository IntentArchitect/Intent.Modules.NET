# intent.creates

A `Create Entity Action` from an Operation to a Domain class, against the code: the Operation's handler reaches the class's repository (or its owner) and constructs it, `new X(`. The claim is the association's, so its element is the association. `intent.creates` is an existence kind: a modelled interaction the code lacks is contradicted (R8). Interactions the code has and the model lacks are the `unmodelled.interaction` opt-in rule's, never drift by default (principle 1).

The fixtures adapt the Java spike's `OrdersController` and `OrderRepository`; the controller calls the repository itself so each case shows one interaction.

## verified

`PlaceOrder` creates an `Order`: the controller constructs one and saves it through `OrderRepository`, a Spring Data repository of `Order`. Traces JAV-SVC-15 (Create ↔ `new X(`).

```json case
{ "phase": 4, "kinds": ["intent.creates"], "traces": ["JAV-SVC-15"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "eShop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } }
            ] }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "children": [
              { "id": "place-order", "type": "Operation", "name": "PlaceOrder",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "/api/orders" } } }
            ] }
        ]
      }],
      "associations": [
        { "id": "place-order-creates-order", "type": "Create Entity Action",
          "source": { "element": "place-order" }, "target": { "element": "order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/eshop/backend/domain/Order.java
package com.eshop.backend.domain;

import jakarta.persistence.Entity;
import jakarta.persistence.Id;

import java.util.UUID;

@Entity
public class Order {
    @Id
    private UUID id;

    protected Order() {
    }

    public Order(UUID buyerId) {
        this.id = UUID.randomUUID();
    }

    public UUID getId() {
        return id;
    }
}
```

```java file src/main/java/com/eshop/backend/domain/OrderRepository.java
package com.eshop.backend.domain;

import org.springframework.data.jpa.repository.JpaRepository;

import java.util.UUID;

public interface OrderRepository extends JpaRepository<Order, UUID> {
}
```

```java file src/main/java/com/eshop/backend/api/OrdersController.java
package com.eshop.backend.api;

import com.eshop.backend.domain.Order;
import com.eshop.backend.domain.OrderRepository;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
public class OrdersController {
    private final OrderRepository orders;

    public OrdersController(OrderRepository orders) {
        this.orders = orders;
    }

    @PostMapping("/api/orders")
    public ResponseEntity<UUID> placeOrder(@RequestBody PlaceOrderInput body) {
        Order order = new Order(body.buyerId());
        orders.save(order);
        return ResponseEntity.ok(order.getId());
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "place-order-creates-order", "outcome": "verified", "expected": "present", "actual": "present",
      "at": "src/main/java/com/eshop/backend/api/OrdersController.java:22" }
  ]
}
```

## contradicted

`placeOrder` only accepts the request; nothing constructs an `Order`. The modelled interaction isn't in the code. Traces JAV-SVC-15.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.creates"], "traces": ["JAV-SVC-15"], "requirements": ["R8", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
```

```java file src/main/java/com/eshop/backend/api/OrdersController.java
package com.eshop.backend.api;

import com.eshop.backend.domain.OrderRepository;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
public class OrdersController {
    private final OrderRepository orders;

    public OrdersController(OrderRepository orders) {
        this.orders = orders;
    }

    @PostMapping("/api/orders")
    public ResponseEntity<UUID> placeOrder(@RequestBody PlaceOrderInput body) {
        return ResponseEntity.accepted().build();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "place-order-creates-order", "outcome": "contradicted", "expected": "present", "actual": "absent" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "severity": "error", "subject": "place-order-creates-order", "messageContains": "isn't in the code" }
  ]
}
```

## no-rule

Only the core, Domain, Services and Java packs are active. The Java reader reads the controller, but no active pack has a rule for entity actions, so the claim is can't verify, `noRule`.

```json case
{ "phase": 4, "base": "verified", "kinds": ["intent.creates"], "cases": ["engine/noRule"], "requirements": ["R5"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java"], "language": "java" }
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "place-order-creates-order", "outcome": "cantVerify", "reason": "noRule" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "severity": "error", "subject": "place-order-creates-order", "messageContains": "no rule" }
  ]
}
```

## ef-tracked-navigation

EF Core inserts a new object added to, or set on, a navigation of an entity it tracks when the context saves (user decision, 2026-12-11): `AddLineCommand` adds a new `OrderLine` to a loaded order's `Lines`, and `SetAddressCommand` sets a new `Address` as its `ShippingAddress`, so each creates one, verified where it makes it, though neither is handed to data access itself and the model's associations aren't compositions. `RenameCommand` only builds an `OrderLine` in memory, to compare names, so its Create Entity Action isn't in the code.

```json case
{ "phase": 4, "kinds": ["intent.creates"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.mediatr", "intent.efcore"], "language": "csharp" }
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
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } }
            ] },
          { "id": "order-line", "type": "Class", "name": "OrderLine" },
          { "id": "address", "type": "Class", "name": "Address" }
        ]
      }],
      "associations": [
        { "id": "order-lines", "type": "Association",
          "source": { "element": "order", "name": "Order", "multiplicity": "0..1", "navigable": false },
          "target": { "element": "order-line", "name": "Lines", "multiplicity": "*", "navigable": true } },
        { "id": "order-address", "type": "Association",
          "source": { "element": "order", "name": "Order", "multiplicity": "0..1", "navigable": false },
          "target": { "element": "address", "name": "ShippingAddress", "multiplicity": "0..1", "navigable": true } }
      ]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "add-line", "type": "Command", "name": "AddLineCommand" },
          { "id": "set-address", "type": "Command", "name": "SetAddressCommand" },
          { "id": "rename", "type": "Command", "name": "RenameCommand" }
        ]
      }],
      "associations": [
        { "id": "add-line-creates-line", "type": "Create Entity Action", "source": { "element": "add-line" }, "target": { "element": "order-line" } },
        { "id": "set-address-creates-address", "type": "Create Entity Action", "source": { "element": "set-address" }, "target": { "element": "address" } },
        { "id": "rename-creates-line", "type": "Create Entity Action", "source": { "element": "rename" }, "target": { "element": "order-line" } }
      ]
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

    public List<OrderLine> Lines { get; } = [];

    public Address? ShippingAddress { get; set; }
}

public class OrderLine(string product)
{
    public Guid Id { get; set; }

    public string Product { get; } = product;
}

public class Address(string line1)
{
    public Guid Id { get; set; }

    public string Line1 { get; } = line1;
}
```

```csharp file src/Infrastructure/ShopContext.cs
using Microsoft.EntityFrameworkCore;
using Shop.Domain;

namespace Shop.Infrastructure;

public class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}
```

```csharp file src/Application/Commands.cs
using MediatR;
using Shop.Domain;
using Shop.Infrastructure;

namespace Shop.Application;

public record AddLineCommand(Guid OrderId, string Product) : IRequest;

public record SetAddressCommand(Guid OrderId, string Line1) : IRequest;

public record RenameCommand(Guid OrderId, string Product) : IRequest<bool>;

public class AddLineCommandHandler(ShopContext db) : IRequestHandler<AddLineCommand>
{
    public async Task Handle(AddLineCommand request, CancellationToken cancellationToken)
    {
        Order? order = await db.Orders.FindAsync([request.OrderId], cancellationToken);
        if (order is not null)
        {
            order.Lines.Add(new OrderLine(request.Product));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}

public class SetAddressCommandHandler(ShopContext db) : IRequestHandler<SetAddressCommand>
{
    public async Task Handle(SetAddressCommand request, CancellationToken cancellationToken)
    {
        Order? order = await db.Orders.FindAsync([request.OrderId], cancellationToken);
        if (order is not null)
        {
            order.ShippingAddress = new Address(request.Line1);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}

public class RenameCommandHandler : IRequestHandler<RenameCommand, bool>
{
    public Task<bool> Handle(RenameCommand request, CancellationToken cancellationToken)
    {
        var line = new OrderLine(request.Product);
        return Task.FromResult(line.Product.Length > 0);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "add-line-creates-line", "outcome": "verified", "at": "src/Application/Commands.cs:20" },
    { "kind": "intent.creates", "element": "set-address-creates-address", "outcome": "verified", "at": "src/Application/Commands.cs:34" },
    { "kind": "intent.creates", "element": "rename-creates-line", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "severity": "error", "subject": "rename-creates-line" },
    { "rule": "claim/intent.creates", "count": 1 }
  ]
}
```

## ef-owned-types

EF Core owns a type however the code says so, and its change tracker inserts a new owned object added to, or set on, a loaded owner, and deletes one removed. `Order` owns `OrderLine` (`OwnsMany` with an inline builder), `Address` (`OwnsOne` with none), `Discount` (`OwnsMany` given a builder method) and, through `modelBuilder.Owned<Money>()` and `[Owned]`, `Money` and `Note`. Each command creates or deletes the owned object it names. No association is modelled, so the EF Core code alone decides.

```json case
{ "phase": 4, "kinds": ["intent.creates", "intent.deletes"], "requirements": ["R2", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.mediatr", "intent.efcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order" },
          { "id": "order-line", "type": "Class", "name": "OrderLine" },
          { "id": "address", "type": "Class", "name": "Address" },
          { "id": "discount", "type": "Class", "name": "Discount" },
          { "id": "money", "type": "Class", "name": "Money" },
          { "id": "note", "type": "Class", "name": "Note" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "add-line", "type": "Command", "name": "AddLineCommand" },
          { "id": "remove-line", "type": "Command", "name": "RemoveLineCommand" },
          { "id": "set-address", "type": "Command", "name": "SetAddressCommand" },
          { "id": "add-discount", "type": "Command", "name": "AddDiscountCommand" },
          { "id": "remove-discount", "type": "Command", "name": "RemoveDiscountCommand" },
          { "id": "set-total", "type": "Command", "name": "SetTotalCommand" },
          { "id": "add-note", "type": "Command", "name": "AddNoteCommand" },
          { "id": "remove-note", "type": "Command", "name": "RemoveNoteCommand" }
        ]
      }],
      "associations": [
        { "id": "add-line-creates-line", "type": "Create Entity Action", "source": { "element": "add-line" }, "target": { "element": "order-line" } },
        { "id": "remove-line-deletes-line", "type": "Delete Entity Action", "source": { "element": "remove-line" }, "target": { "element": "order-line" } },
        { "id": "set-address-creates-address", "type": "Create Entity Action", "source": { "element": "set-address" }, "target": { "element": "address" } },
        { "id": "add-discount-creates-discount", "type": "Create Entity Action", "source": { "element": "add-discount" }, "target": { "element": "discount" } },
        { "id": "remove-discount-deletes-discount", "type": "Delete Entity Action", "source": { "element": "remove-discount" }, "target": { "element": "discount" } },
        { "id": "set-total-creates-money", "type": "Create Entity Action", "source": { "element": "set-total" }, "target": { "element": "money" } },
        { "id": "add-note-creates-note", "type": "Create Entity Action", "source": { "element": "add-note" }, "target": { "element": "note" } },
        { "id": "remove-note-deletes-note", "type": "Delete Entity Action", "source": { "element": "remove-note" }, "target": { "element": "note" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Domain/Order.cs
using Microsoft.EntityFrameworkCore;

namespace Shop.Domain;

public class Order
{
    public Guid Id { get; set; }

    public List<OrderLine> Lines { get; } = [];

    public Address? ShippingAddress { get; set; }

    public List<Discount> Discounts { get; } = [];

    public Money? Total { get; set; }

    public List<Note> Notes { get; } = [];
}

public class OrderLine(string product)
{
    public string Product { get; } = product;
}

public class Address(string line1)
{
    public string Line1 { get; } = line1;
}

public class Discount(decimal percent)
{
    public decimal Percent { get; } = percent;
}

public class Money(decimal amount)
{
    public decimal Amount { get; } = amount;
}

[Owned]
public class Note(string text)
{
    public string Text { get; } = text;
}
```

```csharp file src/Infrastructure/ShopContext.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain;

namespace Shop.Infrastructure;

public class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Owned<Money>();
        modelBuilder.ApplyConfiguration(new OrderConfiguration());
    }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.OwnsMany(o => o.Lines, l => l.Property(x => x.Product).HasMaxLength(100));
        builder.OwnsOne(o => o.ShippingAddress);
        builder.OwnsMany(o => o.Discounts, ConfigureDiscounts);
    }

    private static void ConfigureDiscounts(OwnedNavigationBuilder<Order, Discount> builder)
    {
        builder.Property(x => x.Percent).HasPrecision(5, 2);
    }
}
```

```csharp file src/Application/Commands.cs
using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.Domain;
using Shop.Infrastructure;

namespace Shop.Application;

public record AddLineCommand(Guid OrderId, string Product) : IRequest;
public record RemoveLineCommand(Guid OrderId, string Product) : IRequest;
public record SetAddressCommand(Guid OrderId, string Line1) : IRequest;
public record AddDiscountCommand(Guid OrderId, decimal Percent) : IRequest;
public record RemoveDiscountCommand(Guid OrderId, decimal Percent) : IRequest;
public record SetTotalCommand(Guid OrderId, decimal Amount) : IRequest;
public record AddNoteCommand(Guid OrderId, string Text) : IRequest;
public record RemoveNoteCommand(Guid OrderId, string Text) : IRequest;

public class AddLineCommandHandler(ShopContext db) : IRequestHandler<AddLineCommand>
{
    public async Task Handle(AddLineCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        order.Lines.Add(new OrderLine(request.Product));
        await db.SaveChangesAsync(cancellationToken);
    }
}

public class RemoveLineCommandHandler(ShopContext db) : IRequestHandler<RemoveLineCommand>
{
    public async Task Handle(RemoveLineCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        OrderLine line = order.Lines.Single(x => x.Product == request.Product);
        order.Lines.Remove(line);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public class SetAddressCommandHandler(ShopContext db) : IRequestHandler<SetAddressCommand>
{
    public async Task Handle(SetAddressCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        order.ShippingAddress = new Address(request.Line1);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public class AddDiscountCommandHandler(ShopContext db) : IRequestHandler<AddDiscountCommand>
{
    public async Task Handle(AddDiscountCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        order.Discounts.Add(new Discount(request.Percent));
        await db.SaveChangesAsync(cancellationToken);
    }
}

public class RemoveDiscountCommandHandler(ShopContext db) : IRequestHandler<RemoveDiscountCommand>
{
    public async Task Handle(RemoveDiscountCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        Discount discount = order.Discounts.Single(x => x.Percent == request.Percent);
        order.Discounts.Remove(discount);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public class SetTotalCommandHandler(ShopContext db) : IRequestHandler<SetTotalCommand>
{
    public async Task Handle(SetTotalCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        order.Total = new Money(request.Amount);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public class AddNoteCommandHandler(ShopContext db) : IRequestHandler<AddNoteCommand>
{
    public async Task Handle(AddNoteCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        order.Notes.Add(new Note(request.Text));
        await db.SaveChangesAsync(cancellationToken);
    }
}

public class RemoveNoteCommandHandler(ShopContext db) : IRequestHandler<RemoveNoteCommand>
{
    public async Task Handle(RemoveNoteCommand request, CancellationToken cancellationToken)
    {
        Order order = await db.Orders.SingleAsync(x => x.Id == request.OrderId, cancellationToken);
        Note note = order.Notes.Single(x => x.Text == request.Text);
        order.Notes.Remove(note);
        await db.SaveChangesAsync(cancellationToken);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "add-line-creates-line", "outcome": "verified", "at": "src/Application/Commands.cs:22" },
    { "kind": "intent.deletes", "element": "remove-line-deletes-line", "outcome": "verified", "at": "src/Application/Commands.cs:33" },
    { "kind": "intent.creates", "element": "set-address-creates-address", "outcome": "verified", "at": "src/Application/Commands.cs:43" },
    { "kind": "intent.creates", "element": "add-discount-creates-discount", "outcome": "verified", "at": "src/Application/Commands.cs:53" },
    { "kind": "intent.deletes", "element": "remove-discount-deletes-discount", "outcome": "verified", "at": "src/Application/Commands.cs:64" },
    { "kind": "intent.creates", "element": "set-total-creates-money", "outcome": "verified", "at": "src/Application/Commands.cs:74" },
    { "kind": "intent.creates", "element": "add-note-creates-note", "outcome": "verified", "at": "src/Application/Commands.cs:84" },
    { "kind": "intent.deletes", "element": "remove-note-deletes-note", "outcome": "verified", "at": "src/Application/Commands.cs:95" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "count": 0 },
    { "rule": "claim/intent.deletes", "count": 0 }
  ]
}
```

## saved-whole-with-what-it-holds

Code with no persistence framework the engine reads saves an object whole: the log writes itself (`log.Save()`), and a store is handed the conversation. What is written is what the object holds then, so `Approve` creates the approval it adds before the log saves, and `Revoke` deletes the one it removes from a log it loads through `source?.Load()`, which C# types as what `Load` returns; `StartTurn` creates the snapshot a helper adds to the conversation it then hands to the store. `Draft` adds an approval to a log nothing saves, so its Create Entity Action isn't in the code.

```json case
{ "phase": 4, "kinds": ["intent.creates", "intent.deletes"], "requirements": ["R2", "R8", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "log", "type": "Class", "name": "DeviationsLog" },
          { "id": "approval", "type": "Class", "name": "CustomFileApproval" },
          { "id": "snapshot", "type": "Class", "name": "TurnSnapshot" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "approvals", "type": "Service", "name": "ApprovalService",
            "children": [
              { "id": "approve", "type": "Operation", "name": "Approve" },
              { "id": "revoke", "type": "Operation", "name": "Revoke" },
              { "id": "draft", "type": "Operation", "name": "Draft" },
              { "id": "start-turn", "type": "Operation", "name": "StartTurn" }
            ] }
        ]
      }],
      "associations": [
        { "id": "approve-creates-approval", "type": "Create Entity Action", "source": { "element": "approve" }, "target": { "element": "approval" } },
        { "id": "revoke-deletes-approval", "type": "Delete Entity Action", "source": { "element": "revoke" }, "target": { "element": "approval" } },
        { "id": "draft-creates-approval", "type": "Create Entity Action", "source": { "element": "draft" }, "target": { "element": "approval" } },
        { "id": "start-turn-creates-snapshot", "type": "Create Entity Action", "source": { "element": "start-turn" }, "target": { "element": "snapshot" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Domain/DeviationsLog.cs
namespace Shop.Domain;

public class DeviationsLog
{
    public List<CustomFileApproval> CustomFiles { get; } = [];

    public CustomFileApproval Find(string path) => CustomFiles.First(x => x.Path == path);

    public void Save()
    {
    }
}

public class CustomFileApproval(string path)
{
    public string Path { get; } = path;
}

public class Conversation
{
    public List<TurnSnapshot> TurnSnapshots { get; } = [];
}

public class TurnSnapshot(string turnId)
{
    public string TurnId { get; } = turnId;
}
```

```csharp file src/Application/ApprovalService.cs
using Shop.Domain;

namespace Shop.Application;

public class ConversationStore
{
    public Task SaveConversationAsync(Conversation conversation) => Task.CompletedTask;
}

public interface ILogSources
{
    LogSource Get(string id);
}

public class LogSource
{
    public DeviationsLog Load() => new();
}

public class ApprovalService(ConversationStore store)
{
    public void Approve(DeviationsLog log, string path)
    {
        var entry = new CustomFileApproval(path);
        log.CustomFiles.Add(entry);
        log.Save();
    }

    public void Revoke(ILogSources sources, string id, string path)
    {
        var source = sources.Get(id);
        var log = source?.Load();
        if (log == null)
            return;

        var entry = log.Find(path);
        log.CustomFiles.Remove(entry);
        log.Save();
    }

    public void Draft(DeviationsLog log, string path)
    {
        log.CustomFiles.Add(new CustomFileApproval(path));
    }

    public async Task StartTurn(Conversation conversation, string turnId)
    {
        BeginSnapshot(conversation, turnId);
        await store.SaveConversationAsync(conversation);
    }

    private static void BeginSnapshot(Conversation conversation, string turnId)
    {
        conversation.TurnSnapshots.Add(new TurnSnapshot(turnId));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "approve-creates-approval", "outcome": "verified", "at": "src/Application/ApprovalService.cs:24" },
    { "kind": "intent.deletes", "element": "revoke-deletes-approval", "outcome": "verified", "at": "src/Application/ApprovalService.cs:37" },
    { "kind": "intent.creates", "element": "draft-creates-approval", "outcome": "contradicted" },
    { "kind": "intent.creates", "element": "start-turn-creates-snapshot", "outcome": "verified", "at": "src/Application/ApprovalService.cs:54" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "severity": "error", "subject": "draft-creates-approval" },
    { "rule": "claim/intent.creates", "count": 1 },
    { "rule": "claim/intent.deletes", "count": 0 }
  ]
}
```

## jpa-cascading-navigation

JPA inserts a new object through a loaded entity's navigation only where the relationship cascades (user, 2026-12-11: other persistence frameworks covered as EF Core is). `addLine` adds a new `OrderLine` to `lines`, which cascades `ALL`, so it creates one; `setAddress` sets a new `Address` through the setter of an `@Embedded` field, saved with the order. `addNote` adds a new `Note` to `notes`, which cascades nothing: Hibernate would fail to flush it, so its Create Entity Action isn't in the code. No association is modelled, so the code's annotations alone decide.

```json case
{ "phase": 4, "kinds": ["intent.creates"], "requirements": ["R2", "R8", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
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
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" }, "stereotypes": { "Primary Key": {} } }
            ] },
          { "id": "order-line", "type": "Class", "name": "OrderLine" },
          { "id": "note", "type": "Class", "name": "Note" },
          { "id": "address", "type": "Class", "name": "Address" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Backend",
        "elements": [
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "children": [
              { "id": "add-line", "type": "Operation", "name": "AddLine",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "/api/orders/{id}/lines" } } },
              { "id": "add-note", "type": "Operation", "name": "AddNote",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "/api/orders/{id}/notes" } } },
              { "id": "set-address", "type": "Operation", "name": "SetAddress",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "/api/orders/{id}/address" } } }
            ] }
        ]
      }],
      "associations": [
        { "id": "add-line-creates-line", "type": "Create Entity Action", "source": { "element": "add-line" }, "target": { "element": "order-line" } },
        { "id": "add-note-creates-note", "type": "Create Entity Action", "source": { "element": "add-note" }, "target": { "element": "note" } },
        { "id": "set-address-creates-address", "type": "Create Entity Action", "source": { "element": "set-address" }, "target": { "element": "address" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/shop/domain/Order.java
package com.shop.domain;

import jakarta.persistence.CascadeType;
import jakarta.persistence.Embedded;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.OneToMany;

import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

@Entity
public class Order {
    @Id
    private UUID id;

    @OneToMany(cascade = CascadeType.ALL, orphanRemoval = true)
    private List<OrderLine> lines = new ArrayList<>();

    @OneToMany
    private List<Note> notes = new ArrayList<>();

    @Embedded
    private Address address;

    public List<OrderLine> getLines() {
        return lines;
    }

    public List<Note> getNotes() {
        return notes;
    }

    public void setAddress(Address address) {
        this.address = address;
    }
}
```

```java file src/main/java/com/shop/domain/OrderLine.java
package com.shop.domain;

import jakarta.persistence.Entity;
import jakarta.persistence.Id;

import java.util.UUID;

@Entity
public class OrderLine {
    @Id
    private UUID id;

    private String product;

    protected OrderLine() {
    }

    public OrderLine(String product) {
        this.product = product;
    }
}
```

```java file src/main/java/com/shop/domain/Note.java
package com.shop.domain;

import jakarta.persistence.Entity;
import jakarta.persistence.Id;

import java.util.UUID;

@Entity
public class Note {
    @Id
    private UUID id;

    private String text;

    protected Note() {
    }

    public Note(String text) {
        this.text = text;
    }
}
```

```java file src/main/java/com/shop/domain/Address.java
package com.shop.domain;

import jakarta.persistence.Embeddable;

@Embeddable
public class Address {
    private String line1;

    protected Address() {
    }

    public Address(String line1) {
        this.line1 = line1;
    }
}
```

```java file src/main/java/com/shop/domain/OrderRepository.java
package com.shop.domain;

import org.springframework.data.jpa.repository.JpaRepository;

import java.util.UUID;

public interface OrderRepository extends JpaRepository<Order, UUID> {
}
```

```java file src/main/java/com/shop/api/OrdersController.java
package com.shop.api;

import com.shop.domain.Address;
import com.shop.domain.Note;
import com.shop.domain.Order;
import com.shop.domain.OrderLine;
import com.shop.domain.OrderRepository;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.PutMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RestController;

import java.util.UUID;

@RestController
public class OrdersController {
    private final OrderRepository orders;

    public OrdersController(OrderRepository orders) {
        this.orders = orders;
    }

    @Transactional
    @PostMapping("/api/orders/{id}/lines")
    public void addLine(@PathVariable UUID id, @RequestBody String product) {
        Order order = orders.findById(id).orElseThrow();
        order.getLines().add(new OrderLine(product));
    }

    @Transactional
    @PostMapping("/api/orders/{id}/notes")
    public void addNote(@PathVariable UUID id, @RequestBody String text) {
        Order order = orders.findById(id).orElseThrow();
        order.getNotes().add(new Note(text));
    }

    @Transactional
    @PutMapping("/api/orders/{id}/address")
    public void setAddress(@PathVariable UUID id, @RequestBody String line1) {
        Order order = orders.findById(id).orElseThrow();
        order.setAddress(new Address(line1));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "add-line-creates-line", "outcome": "verified", "at": "src/main/java/com/shop/api/OrdersController.java:29" },
    { "kind": "intent.creates", "element": "add-note-creates-note", "outcome": "contradicted" },
    { "kind": "intent.creates", "element": "set-address-creates-address", "outcome": "verified", "at": "src/main/java/com/shop/api/OrdersController.java:43" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "severity": "error", "subject": "add-note-creates-note" },
    { "rule": "claim/intent.creates", "count": 1 }
  ]
}
```

## sqlalchemy-relationship-cascade

A SQLAlchemy session inserts a new object appended to a loaded parent's `relationship()`, whose cascade is `save-update, merge` unless it says otherwise. `add_line` appends a new `OrderLine` to `lines`, so it creates one. `add_note` appends a new `Note` to `notes`, a `viewonly=True` relationship the session never saves through, so its Create Entity Action isn't in the code.

```json case
{ "phase": 4, "kinds": ["intent.creates"], "requirements": ["R2", "R8", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.python", "intent.sqlalchemy", "intent.interactions"], "language": "python" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "app.models",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order" },
          { "id": "order-line", "type": "Class", "name": "OrderLine" },
          { "id": "note", "type": "Class", "name": "Note" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "app.services",
        "elements": [
          { "id": "order-service", "type": "Service", "name": "OrderService",
            "children": [
              { "id": "add-line", "type": "Operation", "name": "AddLine" },
              { "id": "add-note", "type": "Operation", "name": "AddNote" }
            ] }
        ]
      }],
      "associations": [
        { "id": "add-line-creates-line", "type": "Create Entity Action", "source": { "element": "add-line" }, "target": { "element": "order-line" } },
        { "id": "add-note-creates-note", "type": "Create Entity Action", "source": { "element": "add-note" }, "target": { "element": "note" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "app/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```python file app/__init__.py
```

```python file app/models.py
from __future__ import annotations

from sqlalchemy import ForeignKey, String
from sqlalchemy.orm import DeclarativeBase, Mapped, mapped_column, relationship


class Base(DeclarativeBase):
    pass


class Order(Base):
    __tablename__ = "orders"

    id: Mapped[int] = mapped_column(primary_key=True)

    lines: Mapped[list[OrderLine]] = relationship(back_populates="order")
    notes: Mapped[list[Note]] = relationship(viewonly=True)


class OrderLine(Base):
    __tablename__ = "order_lines"

    id: Mapped[int] = mapped_column(primary_key=True)
    order_id: Mapped[int] = mapped_column(ForeignKey("orders.id"))
    product: Mapped[str] = mapped_column(String(100))

    order: Mapped[Order] = relationship(back_populates="lines")


class Note(Base):
    __tablename__ = "notes"

    id: Mapped[int] = mapped_column(primary_key=True)
    order_id: Mapped[int] = mapped_column(ForeignKey("orders.id"))
    text: Mapped[str] = mapped_column(String(500))
```

```python file app/services.py
from sqlalchemy.orm import Session

from app.models import Note, Order, OrderLine


class OrderService:
    def __init__(self, session: Session) -> None:
        self.session = session

    def add_line(self, order_id: int, product: str) -> None:
        order = self.session.get(Order, order_id)
        order.lines.append(OrderLine(product=product))
        self.session.commit()

    def add_note(self, order_id: int, text: str) -> None:
        order = self.session.get(Order, order_id)
        order.notes.append(Note(text=text))
        self.session.commit()
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "add-line-creates-line", "outcome": "verified", "at": "app/services.py:12" },
    { "kind": "intent.creates", "element": "add-note-creates-note", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "severity": "error", "subject": "add-note-creates-note" },
    { "rule": "claim/intent.creates", "count": 1 }
  ]
}
```

## handed-to-a-store

What is handed to data access is created however the code builds it. `SaveGroups` hands a projection to a store's save (`groups.Select(g => new WorkItemGroup(...)).ToList()`); `SaveProject` builds the statuses into a local first, each with the next actions it holds, so the store's save stores both; `Package` makes a `ModuleConfig` that saves itself, as an active record does. `Refresh` hands `ApplyPullRequests`, a method of a Repository the Domain designer models, new pull requests in tuples: a repository is the code's data access whatever its method is called, so it creates them. `Preview` only builds a group to return it, and `Install` builds `InstallSettings` into the request an installer's `UpdateModules` is given, as its instructions rather than something it stores, so neither Create Entity Action is in the code.

```json case
{ "phase": 4, "kinds": ["intent.creates"], "requirements": ["R2", "R8", "R33"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "group", "type": "Class", "name": "WorkItemGroup" },
          { "id": "status", "type": "Class", "name": "TeamStatus" },
          { "id": "next-action", "type": "Class", "name": "TeamNextAction" },
          { "id": "config", "type": "Class", "name": "ModuleConfig" },
          { "id": "install-settings", "type": "Class", "name": "InstallSettings" },
          { "id": "pull-request", "type": "Class", "name": "TeamPullRequest" },
          { "id": "pull-request-store", "type": "Repository", "name": "PullRequestStore" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "work-items", "type": "Service", "name": "WorkItemService",
            "children": [
              { "id": "save-groups", "type": "Operation", "name": "SaveGroups" },
              { "id": "save-project", "type": "Operation", "name": "SaveProject" },
              { "id": "package", "type": "Operation", "name": "Package" },
              { "id": "preview", "type": "Operation", "name": "Preview" },
              { "id": "install", "type": "Operation", "name": "Install" },
              { "id": "refresh", "type": "Operation", "name": "Refresh" }
            ] }
        ]
      }],
      "associations": [
        { "id": "save-groups-creates-group", "type": "Create Entity Action", "source": { "element": "save-groups" }, "target": { "element": "group" } },
        { "id": "save-project-creates-status", "type": "Create Entity Action", "source": { "element": "save-project" }, "target": { "element": "status" } },
        { "id": "save-project-creates-next-action", "type": "Create Entity Action", "source": { "element": "save-project" }, "target": { "element": "next-action" } },
        { "id": "package-creates-config", "type": "Create Entity Action", "source": { "element": "package" }, "target": { "element": "config" } },
        { "id": "preview-creates-group", "type": "Create Entity Action", "source": { "element": "preview" }, "target": { "element": "group" } },
        { "id": "install-creates-settings", "type": "Create Entity Action", "source": { "element": "install" }, "target": { "element": "install-settings" } },
        { "id": "refresh-creates-pull-request", "type": "Create Entity Action", "source": { "element": "refresh" }, "target": { "element": "pull-request" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Domain/WorkItems.cs
namespace Shop.Domain;

public class WorkItemGroup(string id, string name)
{
    public string Id { get; } = id;

    public string Name { get; } = name;
}

public class TeamStatus(string id, List<TeamNextAction> nextActions)
{
    public string Id { get; } = id;

    public List<TeamNextAction> NextActions { get; } = nextActions;
}

public class TeamNextAction(string label)
{
    public string Label { get; } = label;
}

public class ModuleConfig
{
    public string Id { get; set; } = "";

    public void Save(string path) => File.WriteAllText(path, Id);
}

public class InstallSettings(bool designers)
{
    public bool Designers { get; } = designers;
}

public class TeamPullRequest(string url)
{
    public string Url { get; } = url;
}

public class PullRequestStore
{
    public static PullRequestStore Current { get; } = new();

    public Task<int> ApplyPullRequestsAsync(List<(string Branch, TeamPullRequest PullRequest)> pullRequests) => Task.FromResult(pullRequests.Count);
}
```

```csharp file src/Application/WorkItemService.cs
using Shop.Domain;

namespace Shop.Application;

public record GroupDto(string Id, string Name);

public record StatusDto(string Id, List<string>? Actions);

public class WorkItemStore
{
    public Task SaveGroupsAsync(List<WorkItemGroup> groups) => Task.CompletedTask;

    public Task SaveProjectAsync(string key, List<TeamStatus> statuses) => Task.CompletedTask;
}

public class WorkItemService(WorkItemStore store)
{
    public async Task SaveGroups(List<GroupDto> groups)
    {
        await store.SaveGroupsAsync(groups.Select(g => new WorkItemGroup(g.Id, g.Name)).ToList());
    }

    public async Task SaveProject(string key, List<StatusDto> dtos)
    {
        var statuses = dtos.Select(x => new TeamStatus(x.Id, x.Actions?.Select(a => new TeamNextAction(a)).ToList() ?? [])).ToList();
        await store.SaveProjectAsync(key, statuses);
    }

    public void Package(string id, string path)
    {
        var config = new ModuleConfig { Id = id };
        config.Save(path);
    }

    public WorkItemGroup Preview(GroupDto dto)
    {
        return new WorkItemGroup(dto.Id, dto.Name);
    }

    public void Install(Installer installer)
    {
        installer.UpdateModules(new InstallRequest("Shop", new InstallSettings(true)));
    }

    public async Task Refresh(List<GroupDto> branches)
    {
        var pullRequestStore = PullRequestStore.Current;
        var pullRequests = branches.Select(x => (x.Id, new TeamPullRequest(x.Name))).ToList();
        await pullRequestStore.ApplyPullRequestsAsync(pullRequests).ConfigureAwait(false);
    }
}

public record InstallRequest(string Application, InstallSettings Settings);

public class Installer
{
    public void UpdateModules(InstallRequest request)
    {
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.creates", "element": "save-groups-creates-group", "outcome": "verified", "at": "src/Application/WorkItemService.cs:20" },
    { "kind": "intent.creates", "element": "save-project-creates-status", "outcome": "verified", "at": "src/Application/WorkItemService.cs:25" },
    { "kind": "intent.creates", "element": "save-project-creates-next-action", "outcome": "verified", "at": "src/Application/WorkItemService.cs:25" },
    { "kind": "intent.creates", "element": "package-creates-config", "outcome": "verified", "at": "src/Application/WorkItemService.cs:31" },
    { "kind": "intent.creates", "element": "preview-creates-group", "outcome": "contradicted" },
    { "kind": "intent.creates", "element": "install-creates-settings", "outcome": "contradicted" },
    { "kind": "intent.creates", "element": "refresh-creates-pull-request", "outcome": "verified", "at": "src/Application/WorkItemService.cs:48" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "severity": "error", "subject": "preview-creates-group" },
    { "rule": "claim/intent.creates", "severity": "error", "subject": "install-creates-settings" },
    { "rule": "claim/intent.creates", "count": 2 }
  ]
}
```
