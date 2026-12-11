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

## handed-to-a-store

What is handed to data access is created however the code builds it. `SaveGroups` hands a projection to a store's save (`groups.Select(g => new WorkItemGroup(...)).ToList()`); `SaveProject` builds the statuses into a local first, each with the next actions it holds, so the store's save stores both; `Package` makes a `ModuleConfig` that saves itself, as an active record does. `Preview` only builds a group to return it, and `Install` builds `InstallSettings` into the request an installer's `UpdateModules` is given, as its instructions rather than something it stores, so neither Create Entity Action is in the code.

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
          { "id": "install-settings", "type": "Class", "name": "InstallSettings" }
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
              { "id": "install", "type": "Operation", "name": "Install" }
            ] }
        ]
      }],
      "associations": [
        { "id": "save-groups-creates-group", "type": "Create Entity Action", "source": { "element": "save-groups" }, "target": { "element": "group" } },
        { "id": "save-project-creates-status", "type": "Create Entity Action", "source": { "element": "save-project" }, "target": { "element": "status" } },
        { "id": "save-project-creates-next-action", "type": "Create Entity Action", "source": { "element": "save-project" }, "target": { "element": "next-action" } },
        { "id": "package-creates-config", "type": "Create Entity Action", "source": { "element": "package" }, "target": { "element": "config" } },
        { "id": "preview-creates-group", "type": "Create Entity Action", "source": { "element": "preview" }, "target": { "element": "group" } },
        { "id": "install-creates-settings", "type": "Create Entity Action", "source": { "element": "install" }, "target": { "element": "install-settings" } }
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
    { "kind": "intent.creates", "element": "install-creates-settings", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/intent.creates", "severity": "error", "subject": "preview-creates-group" },
    { "rule": "claim/intent.creates", "severity": "error", "subject": "install-creates-settings" },
    { "rule": "claim/intent.creates", "count": 2 }
  ]
}
```
