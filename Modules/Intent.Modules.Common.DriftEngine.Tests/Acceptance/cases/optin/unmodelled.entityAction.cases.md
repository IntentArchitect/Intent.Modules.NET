# optin/unmodelled.entityAction

The opt-in rule that reports what a Services Command, Query or Operation's code does to a Domain class that no Entity Action of it states, read as the Entity Action links are (`intent.creates`, `intent.updates`, `intent.deletes`, `intent.queries`), in any language. A Must Be Modelled rule's Interactions turns it on, with `unmodelled.interaction`. A create, update or delete is always asked for. A query is asked for only when reading is the code's whole job: it changes nothing, and the model states no other interaction of the element (user decision, 2026-12-06: lookups made on the way to a change would make the diagrams noisy). What the Domain's own classes do in their methods is the domain's behaviour, not the element's.

## writes-and-reads

Four requests and a controller, with Interactions on:

- `PlaceOrderCommand` creates an `Order`, which its Create Entity Action states. It also looks up a `Product`, a lookup on the way to a change, and the line it adds is created inside `Order.AddLine`, the domain's own method: neither is asked for.
- `CancelOrderCommand` loads an `Order` and cancels it, and no Update Entity Action states that: reported where it changes it.
- `GetProductsQuery` only reads `Product`, and the model states no interaction of it: one finding, naming what it reads.
- `GetOrderQuery` reads `Order`, which its Query Entity Action states.
- `OrdersController.Cancel` only sends `CancelOrderCommand`, its Perform Invocation: what the command's handler does is the command's.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.mediatr", "intent.aspnetcore"], "language": "csharp" }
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
              { "id": "order-cancel", "type": "Operation", "name": "Cancel" }
            ] },
          { "id": "order-line", "type": "Class", "name": "OrderLine" },
          { "id": "product", "type": "Class", "name": "Product" },
          { "id": "order-repository", "type": "Repository", "name": "IOrderRepository", "typeRef": { "element": "order" } },
          { "id": "product-repository", "type": "Repository", "name": "IProductRepository", "typeRef": { "element": "product" } }
        ]
      }],
      "associations": [
        { "id": "order-lines", "type": "Association",
          "source": { "element": "order", "name": "Order", "multiplicity": "1", "navigable": false },
          "target": { "element": "order-line", "name": "Lines", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "place-order", "type": "Command", "name": "PlaceOrderCommand", "typeRef": { "type": "guid" },
            "children": [
              { "id": "place-order-customer-id", "type": "DTO-Field", "name": "CustomerId", "typeRef": { "type": "guid" } },
              { "id": "place-order-product-id", "type": "DTO-Field", "name": "ProductId", "typeRef": { "type": "guid" } },
              { "id": "place-order-quantity", "type": "DTO-Field", "name": "Quantity", "typeRef": { "type": "int" } }
            ] },
          { "id": "cancel-order", "type": "Command", "name": "CancelOrderCommand",
            "children": [
              { "id": "cancel-order-order-id", "type": "DTO-Field", "name": "OrderId", "typeRef": { "type": "guid" } }
            ] },
          { "id": "get-products", "type": "Query", "name": "GetProductsQuery", "typeRef": { "type": "guid", "collection": true } },
          { "id": "get-order", "type": "Query", "name": "GetOrderQuery", "typeRef": { "type": "guid" },
            "children": [
              { "id": "get-order-order-id", "type": "DTO-Field", "name": "OrderId", "typeRef": { "type": "guid" } }
            ] },
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "orders-controller-cancel", "type": "Operation", "name": "Cancel",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "{id}/cancel" } },
                "children": [
                  { "id": "orders-controller-cancel-id", "type": "Parameter", "name": "id", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "place-order-creates-order", "type": "Create Entity Action",
          "source": { "element": "place-order" }, "target": { "element": "order" } },
        { "id": "get-order-queries-order", "type": "Query Entity Action",
          "source": { "element": "get-order" }, "target": { "element": "order" } },
        { "id": "cancel-invokes-cancel-order", "type": "Perform Invocation",
          "source": { "element": "orders-controller-cancel" }, "target": { "element": "cancel-order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
    }
  }
}
```

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public class Order
{
    private readonly List<OrderLine> _lines = [];

    public Order(Guid customerId)
    {
        Id = Guid.NewGuid();
        CustomerId = customerId;
    }

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public bool Cancelled { get; private set; }

    public IReadOnlyCollection<OrderLine> Lines => _lines;

    public void AddLine(Guid productId, int quantity) => _lines.Add(new OrderLine(productId, quantity));

    public void Cancel() => Cancelled = true;
}
```

```csharp file src/Domain/OrderLine.cs
namespace Shop.Domain;

public class OrderLine(Guid productId, int quantity)
{
    public Guid ProductId { get; private set; } = productId;

    public int Quantity { get; private set; } = quantity;
}
```

```csharp file src/Domain/Product.cs
namespace Shop.Domain;

public class Product
{
    public Guid Id { get; private set; }
}
```

```csharp file src/Domain/Repositories.cs
namespace Shop.Domain;

public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid id);

    Task AddAsync(Order order);
}

public interface IProductRepository
{
    Task<Product?> GetAsync(Guid id);

    Task<List<Product>> ListAsync();
}
```

```csharp file src/Application/Orders/PlaceOrderCommand.cs
using MediatR;
using Shop.Domain;

namespace Shop.Application.Orders;

public record PlaceOrderCommand(Guid CustomerId, Guid ProductId, int Quantity) : IRequest<Guid>;

public sealed class PlaceOrderCommandHandler(IOrderRepository orders, IProductRepository products) : IRequestHandler<PlaceOrderCommand, Guid>
{
    public async Task<Guid> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        var product = await products.GetAsync(request.ProductId);
        var order = new Order(request.CustomerId);
        order.AddLine(product!.Id, request.Quantity);
        await orders.AddAsync(order);
        return order.Id;
    }
}
```

```csharp file src/Application/Orders/CancelOrderCommand.cs
using MediatR;
using Shop.Domain;

namespace Shop.Application.Orders;

public record CancelOrderCommand(Guid OrderId) : IRequest;

public sealed class CancelOrderCommandHandler(IOrderRepository orders) : IRequestHandler<CancelOrderCommand>
{
    public async Task Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.GetAsync(request.OrderId);
        order!.Cancel();
    }
}
```

```csharp file src/Application/Catalog/GetProductsQuery.cs
using MediatR;
using Shop.Domain;

namespace Shop.Application.Catalog;

public record GetProductsQuery : IRequest<List<Guid>>;

public sealed class GetProductsQueryHandler(IProductRepository products) : IRequestHandler<GetProductsQuery, List<Guid>>
{
    public async Task<List<Guid>> Handle(GetProductsQuery request, CancellationToken cancellationToken) =>
        (await products.ListAsync()).Select(x => x.Id).ToList();
}
```

```csharp file src/Application/Orders/GetOrderQuery.cs
using MediatR;
using Shop.Domain;

namespace Shop.Application.Orders;

public record GetOrderQuery(Guid OrderId) : IRequest<Guid>;

public sealed class GetOrderQueryHandler(IOrderRepository orders) : IRequestHandler<GetOrderQuery, Guid>
{
    public async Task<Guid> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await orders.GetAsync(request.OrderId);
        return order!.CustomerId;
    }
}
```

```csharp file src/Api/OrdersController.cs
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Orders;

namespace Shop.Api;

[ApiController]
[Route("api/orders")]
public class OrdersController(ISender sender) : ControllerBase
{
    [HttpPost("{id}/cancel")]
    public async Task Cancel(Guid id) => await sender.Send(new CancelOrderCommand(id));
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/Orders/CancelOrderCommand.cs:13", "messageContains": "`CancelOrderCommand` updates `Order`" },
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/Catalog/GetProductsQuery.cs:11", "messageContains": "`GetProductsQuery` only reads, querying `Product`" },
    { "rule": "optin/unmodelled.entityAction", "count": 2 }
  ]
}
```

## all-stated

The same code, with an Update Entity Action from `CancelOrderCommand` to `Order.Cancel`, the operation it updates the order by, and a Query Entity Action from `GetProductsQuery` to `Product`. Every interaction is stated, so nothing is reported.

```json case
{ "phase": 4, "base": "writes-and-reads", "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.mediatr", "intent.aspnetcore"], "language": "csharp" }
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
              { "id": "order-cancel", "type": "Operation", "name": "Cancel" }
            ] },
          { "id": "order-line", "type": "Class", "name": "OrderLine" },
          { "id": "product", "type": "Class", "name": "Product" },
          { "id": "order-repository", "type": "Repository", "name": "IOrderRepository", "typeRef": { "element": "order" } },
          { "id": "product-repository", "type": "Repository", "name": "IProductRepository", "typeRef": { "element": "product" } }
        ]
      }],
      "associations": [
        { "id": "order-lines", "type": "Association",
          "source": { "element": "order", "name": "Order", "multiplicity": "1", "navigable": false },
          "target": { "element": "order-line", "name": "Lines", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "place-order", "type": "Command", "name": "PlaceOrderCommand", "typeRef": { "type": "guid" },
            "children": [
              { "id": "place-order-customer-id", "type": "DTO-Field", "name": "CustomerId", "typeRef": { "type": "guid" } },
              { "id": "place-order-product-id", "type": "DTO-Field", "name": "ProductId", "typeRef": { "type": "guid" } },
              { "id": "place-order-quantity", "type": "DTO-Field", "name": "Quantity", "typeRef": { "type": "int" } }
            ] },
          { "id": "cancel-order", "type": "Command", "name": "CancelOrderCommand",
            "children": [
              { "id": "cancel-order-order-id", "type": "DTO-Field", "name": "OrderId", "typeRef": { "type": "guid" } }
            ] },
          { "id": "get-products", "type": "Query", "name": "GetProductsQuery", "typeRef": { "type": "guid", "collection": true } },
          { "id": "get-order", "type": "Query", "name": "GetOrderQuery", "typeRef": { "type": "guid" },
            "children": [
              { "id": "get-order-order-id", "type": "DTO-Field", "name": "OrderId", "typeRef": { "type": "guid" } }
            ] },
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "orders-controller-cancel", "type": "Operation", "name": "Cancel",
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "{id}/cancel" } },
                "children": [
                  { "id": "orders-controller-cancel-id", "type": "Parameter", "name": "id", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "place-order-creates-order", "type": "Create Entity Action",
          "source": { "element": "place-order" }, "target": { "element": "order" } },
        { "id": "cancel-order-updates-order", "type": "Update Entity Action",
          "source": { "element": "cancel-order" }, "target": { "element": "order-cancel" } },
        { "id": "get-products-queries-product", "type": "Query Entity Action",
          "source": { "element": "get-products" }, "target": { "element": "product" } },
        { "id": "get-order-queries-order", "type": "Query Entity Action",
          "source": { "element": "get-order" }, "target": { "element": "order" } },
        { "id": "cancel-invokes-cancel-order", "type": "Perform Invocation",
          "source": { "element": "orders-controller-cancel" }, "target": { "element": "cancel-order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
    }
  }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "count": 0 }
  ]
}
```

## java-controller-creates

The rule reads every language the Entity Action links are read in. A Spring controller's `placeOrder` constructs an `Order` and saves it through a Spring Data repository, and the model's `PlaceOrder` Operation has no Create Entity Action: reported at the construction.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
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
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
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
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/main/java/com/eshop/backend/api/OrdersController.java:22", "messageContains": "`PlaceOrder` creates `Order`" },
    { "rule": "optin/unmodelled.entityAction", "count": 1 }
  ]
}
```

## facade-calls-handlers

An IPC-style facade whose operations call handler services' operations directly, each handler modelled with its own operation. What a handler does is its own operation's: `ShipOrderHandler.Handle`'s Update Entity Action states it, and `CancelOrderHandler.Handle`, which has none, is reported. The facade's operations aren't asked for either handler's update, `ShipOrder` with its Perform Invocation drawn and `CancelOrder` without. Nor is anything asked for what the repository's implementation does to save an order, which builds an `OrderRecord`, also a Domain class, and makes a new `Order` to load one: the repository's call is the handlers' data access, and how it is done is the repository's.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order" },
          { "id": "order-record", "type": "Class", "name": "OrderRecord" },
          { "id": "order-repository", "type": "Repository", "name": "IOrderRepository", "typeRef": { "element": "order" } }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "facade", "type": "Service", "name": "OrdersFacade",
            "children": [
              { "id": "facade-ship", "type": "Operation", "name": "ShipOrder",
                "children": [ { "id": "facade-ship-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } } ] },
              { "id": "facade-cancel", "type": "Operation", "name": "CancelOrder",
                "children": [ { "id": "facade-cancel-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } } ] }
            ] },
          { "id": "ship-handler", "type": "Service", "name": "ShipOrderHandler",
            "children": [
              { "id": "ship-handle", "type": "Operation", "name": "Handle",
                "children": [ { "id": "ship-handle-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } } ] }
            ] },
          { "id": "cancel-handler", "type": "Service", "name": "CancelOrderHandler",
            "children": [
              { "id": "cancel-handle", "type": "Operation", "name": "Handle",
                "children": [ { "id": "cancel-handle-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } } ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "ship-invokes-handle", "type": "Perform Invocation",
          "source": { "element": "facade-ship" }, "target": { "element": "ship-handle" } },
        { "id": "ship-handle-updates-order", "type": "Update Entity Action",
          "source": { "element": "ship-handle" }, "target": { "element": "order" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
    }
  }
}
```

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public class Order
{
    public Guid Id { get; set; }

    public bool Shipped { get; private set; }

    public bool Cancelled { get; private set; }

    public void Ship() => Shipped = true;

    public void Cancel() => Cancelled = true;
}
```

```csharp file src/Domain/OrderRecord.cs
namespace Shop.Domain;

public class OrderRecord(Guid id, bool shipped)
{
    public Guid Id { get; } = id;

    public bool Shipped { get; } = shipped;
}
```

```csharp file src/Domain/IOrderRepository.cs
namespace Shop.Domain;

public interface IOrderRepository
{
    Order Get(Guid id);

    void Save(Order order);
}
```

```csharp file src/Infrastructure/FileOrderRepository.cs
using Shop.Domain;

namespace Shop.Infrastructure;

public class FileOrderRepository : IOrderRepository
{
    private readonly Dictionary<Guid, OrderRecord> _records = [];

    public Order Get(Guid id) => new Order { Id = id };

    public void Save(Order order) => _records[order.Id] = new OrderRecord(order.Id, order.Shipped);
}
```

```csharp file src/Application/ShipOrderHandler.cs
using Shop.Domain;

namespace Shop.Application;

public class ShipOrderHandler(IOrderRepository orders)
{
    public void Handle(Guid orderId)
    {
        var order = orders.Get(orderId);
        order.Ship();
        orders.Save(order);
    }
}
```

```csharp file src/Application/CancelOrderHandler.cs
using Shop.Domain;

namespace Shop.Application;

public class CancelOrderHandler(IOrderRepository orders)
{
    public void Handle(Guid orderId)
    {
        var order = orders.Get(orderId);
        order.Cancel();
        orders.Save(order);
    }
}
```

```csharp file src/Application/OrdersFacade.cs
namespace Shop.Application;

public class OrdersFacade(ShipOrderHandler ship, CancelOrderHandler cancel)
{
    public void ShipOrder(Guid orderId) => ship.Handle(orderId);

    public void CancelOrder(Guid orderId) => cancel.Handle(orderId);
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/CancelOrderHandler.cs:11", "messageContains": "`Handle` updates `Order`" },
    { "rule": "optin/unmodelled.entityAction", "count": 1 }
  ]
}
```

## untyped-receiver-of-a-shared-name

A property set on a loop's item the code doesn't type is a Domain class's only when no other type of the code has a property of the name. `RetagCommand` sets `Path` on each item of a list of its own private `Target` type, read through a LINQ call the reader doesn't type; `Document` and `Folder` have a `Path` too, so neither is updated. `RenameCommand` sets `Title` on an item of a list of `Document`s loaded the same way, and only `Document` has a `Title`, so it updates the document.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Docs.Domain",
        "elements": [
          { "id": "document", "type": "Class", "name": "Document" },
          { "id": "folder", "type": "Class", "name": "Folder" },
          { "id": "document-repository", "type": "Repository", "name": "IDocumentRepository", "typeRef": { "element": "document" } }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Docs.Application",
        "elements": [
          { "id": "documents", "type": "Service", "name": "DocumentService",
            "children": [
              { "id": "retag", "type": "Operation", "name": "Retag",
                "children": [ { "id": "retag-prefix", "type": "Parameter", "name": "prefix", "typeRef": { "type": "string" } } ] },
              { "id": "rename", "type": "Operation", "name": "Rename",
                "children": [ { "id": "rename-title", "type": "Parameter", "name": "title", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "retag-queries-document", "type": "Query Entity Action",
          "source": { "element": "retag" }, "target": { "element": "document" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Docs", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
    }
  }
}
```

```csharp file src/Domain/Document.cs
namespace Docs.Domain;

public class Document
{
    public string Path { get; set; } = "";

    public string Title { get; set; } = "";
}
```

```csharp file src/Domain/Folder.cs
namespace Docs.Domain;

public class Folder
{
    public string Path { get; set; } = "";
}
```

```csharp file src/Domain/IDocumentRepository.cs
namespace Docs.Domain;

public interface IDocumentRepository
{
    List<Document> List();
}
```

```csharp file src/Application/DocumentService.cs
using Docs.Domain;

namespace Docs.Application;

public class DocumentService(IDocumentRepository documents)
{
    private readonly List<Target> _targets = [];

    public void Retag(string prefix)
    {
        _ = documents.List();
        foreach (var target in _targets.Where(x => x.Path.Length > 0))
        {
            target.Path = prefix + target.Path;
        }
    }

    public void Rename(string title)
    {
        foreach (var document in documents.List().Where(x => x.Title.Length == 0))
        {
            document.Title = title;
        }
    }

    private sealed class Target
    {
        public string Path { get; set; } = "";
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/DocumentService.cs:22", "messageContains": "`Rename` updates `Document`" },
    { "rule": "optin/unmodelled.entityAction", "count": 1 }
  ]
}
```

## receivers-typed-only-by-the-code

What the code does to a Domain class, read for the model to state, is read only on receivers the code types: a declaration, a parameter, a field, a `new`, an in-scope method's declared return, a library method the engine knows, a lambda's parameter over a collection so typed. An adopted desktop backend's unchanged code had 70 Entity Actions asked for that aren't there, in three shapes. `Normalize` calls `System.IO.Path.GetFullPath(path)`: a namespace's static class, not the `Path` property `Mapping` holds its targets in. `ModeValue` looks a mode up in `agent.Options`, where `agent` is a library's and untyped, although `Catalog` has an `Options` list of `AcpMode`s. `Cached` asks a cache of modes to get or add one, which reads it. None is an Entity Action. `Export` makes an `OutputFile` and hands it to its repository: still a create, reported where it is made.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Agent.Domain",
        "elements": [
          { "id": "mapped-path-target", "type": "Class", "name": "MappedPathTarget" },
          { "id": "acp-mode", "type": "Class", "name": "AcpMode" },
          { "id": "output-file", "type": "Class", "name": "OutputFile" },
          { "id": "output-files", "type": "Repository", "name": "IOutputFileRepository", "typeRef": { "element": "output-file" } }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Agent.Application",
        "elements": [
          { "id": "workspace", "type": "Service", "name": "WorkspaceService",
            "children": [
              { "id": "normalize", "type": "Operation", "name": "Normalize", "typeRef": { "type": "string" },
                "children": [ { "id": "normalize-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "mode-value", "type": "Operation", "name": "ModeValue", "typeRef": { "type": "string", "nullable": true },
                "children": [ { "id": "mode-value-agent", "type": "Parameter", "name": "agent", "typeRef": { "type": "object" } } ] },
              { "id": "cached", "type": "Operation", "name": "Cached", "typeRef": { "type": "string" },
                "children": [ { "id": "cached-key", "type": "Parameter", "name": "key", "typeRef": { "type": "string" } } ] },
              { "id": "export", "type": "Operation", "name": "Export",
                "children": [ { "id": "export-name", "type": "Parameter", "name": "name", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Agent", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
    }
  }
}
```

```csharp file src/Domain/Model.cs
namespace Agent.Domain;

public class MappedPathTarget
{
    public string Path { get; set; } = "";
}

public class Mapping
{
    public List<MappedPathTarget> Path { get; } = [];
}

public class AcpMode
{
    public string Id { get; set; } = "";
}

public class Catalog
{
    public List<AcpMode> Options { get; } = [];
}

public class OutputFile
{
    public OutputFile(string name) => Name = name;

    public string Name { get; }
}

public interface IOutputFileRepository
{
    void Add(OutputFile file);
}
```

```csharp file src/Application/WorkspaceService.cs
using System.Collections.Concurrent;
using Agent.Domain;

namespace Agent.Application;

public class WorkspaceService(IOutputFileRepository files)
{
    private readonly ConcurrentDictionary<string, AcpMode> _modes = new();

    public string Normalize(string path)
    {
        return System.IO.Path.GetFullPath(path).TrimEnd('/');
    }

    public string? ModeValue(Acp.Sdk.IAcpAgent agent)
    {
        var mode = agent.Options.FirstOrDefault(o => o.Id == "mode");
        return mode?.Id;
    }

    public string Cached(string key)
    {
        return _modes.GetOrAdd(key, k => new AcpMode { Id = k }).Id;
    }

    public void Export(string name)
    {
        var file = new OutputFile(name);
        files.Add(file);
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/WorkspaceService.cs:28", "messageContains": "`Export` creates `OutputFile`" },
    { "rule": "optin/unmodelled.entityAction", "count": 1 }
  ]
}
```

## receivers-typed-only-by-the-code-in-every-language

The same shapes in TypeScript, Java and Python, each a service of its own: a library's static path call (`path.resolve`, `Paths.get`, `os.path.abspath`), a lookup in an untyped receiver's `options` that a Domain class's `options` shares a name with, and a call of a method only the Domain class has, made on that lookup's untyped result. None is an Entity Action: only a receiver the code types is the entity.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions", "intent.java", "intent.python"], "language": "typescript" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Agent.Domain",
        "elements": [
          { "id": "acp-mode", "type": "Class", "name": "AcpMode" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Agent.Application",
        "elements": [
          { "id": "ts-modes", "type": "Service", "name": "TsModes",
            "children": [ { "id": "ts-resolve", "type": "Operation", "name": "resolve", "children": [ { "id": "ts-resolve-agent", "type": "Parameter", "name": "agent", "typeRef": { "type": "object" } } ] } ] },
          { "id": "java-modes", "type": "Service", "name": "JavaModes",
            "children": [ { "id": "java-resolve", "type": "Operation", "name": "resolve", "children": [ { "id": "java-resolve-agent", "type": "Parameter", "name": "agent", "typeRef": { "type": "object" } } ] } ] },
          { "id": "python-modes", "type": "Service", "name": "PythonModes",
            "children": [ { "id": "python-resolve", "type": "Operation", "name": "resolve", "children": [ { "id": "python-resolve-agent", "type": "Parameter", "name": "agent", "typeRef": { "type": "object" } } ] } ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Agent", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
    }
  }
}
```

```typescript file src/ts/domain.ts
export class AcpMode {
    id = "";

    activate(): void {}
}

export class Catalog {
    options: AcpMode[] = [];
}
```

```typescript file src/ts/ts-modes.ts
import * as path from "path";

export class TsModes {
    resolve(agent: any): string {
        const mode = agent.options.find((o: any) => o.id === "mode");
        mode.activate();
        return path.resolve(mode.id);
    }
}
```

```java file src/java/agent/AcpMode.java
package agent;

public class AcpMode {
    public String id;

    public void activate() {
    }
}
```

```java file src/java/agent/Catalog.java
package agent;

import java.util.List;

public class Catalog {
    public List<AcpMode> options;
}
```

```java file src/java/agent/JavaModes.java
package agent;

import java.nio.file.Paths;

public class JavaModes {
    public String resolve(Object agent) {
        var mode = ((com.acp.Agent) agent).options.stream().filter(o -> o.id.equals("mode")).findFirst().orElseThrow();
        mode.activate();
        return Paths.get(mode.id).toAbsolutePath().toString();
    }
}
```

```python file src/python/agent/domain.py
class AcpMode:
    def __init__(self) -> None:
        self.id = ""

    def activate(self) -> None:
        pass


class Catalog:
    def __init__(self) -> None:
        self.options: list[AcpMode] = []
```

```python file src/python/agent/python_modes.py
import os


class PythonModes:
    def resolve(self, agent):
        mode = next(o for o in agent.options if o.id == "mode")
        mode.activate()
        return os.path.abspath(mode.id)
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "count": 0 }
  ]
}
```

## java-receivers-typed-through-library-results

`cancelOrder` loads an `Order` and saves it back through a repository it fetches from Spring's container by its class (`context.getBean(OrderRepository.class)`), unwrapping the `Optional` the repository's `findById` returns with `get()`. The container gives what it is asked for, and an `Optional<Order>`'s `get()` an `Order`, so the code types every receiver: it updates `Order`, which no Update Entity Action states.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions", "intent.java", "intent.springmvc", "intent.jpa"], "language": "java" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "eShop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrder",
                "children": [ { "id": "cancel-order-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "guid" } } ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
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

    private String status;

    public void cancel() {
        this.status = "Cancelled";
    }
}
```

```java file src/main/java/com/eshop/backend/domain/OrderRepository.java
package com.eshop.backend.domain;

import org.springframework.data.jpa.repository.JpaRepository;

import java.util.Optional;
import java.util.UUID;

public interface OrderRepository extends JpaRepository<Order, UUID> {
    Optional<Order> findById(UUID id);
}
```

```java file src/main/java/com/eshop/backend/api/OrdersController.java
package com.eshop.backend.api;

import com.eshop.backend.domain.OrderRepository;
import org.springframework.context.ApplicationContext;

import java.util.UUID;

public class OrdersController {
    private final ApplicationContext context;

    public OrdersController(ApplicationContext context) {
        this.context = context;
    }

    public void cancelOrder(UUID orderId) {
        var order = context.getBean(OrderRepository.class).findById(orderId).get();
        order.cancel();
        context.getBean(OrderRepository.class).save(order);
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "messageContains": "`CancelOrder` updates `Order` in the code" },
    { "rule": "optin/unmodelled.entityAction", "count": 1 }
  ]
}
```

## in-memory-objects-arent-created

An object made with `new` only exists in memory until data access is handed it (user decision, 2026-12-11). `Describe` builds an `Order` and an `Agent` and adds the agent to a list of its own, to describe them: it creates neither. `Place` builds an `Order` and adds it to the orders repository: it creates one, reported where it makes it.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order" },
          { "id": "agent", "type": "Class", "name": "Agent" },
          { "id": "order-repository", "type": "Repository", "name": "IOrderRepository", "typeRef": { "element": "order" } }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Application",
        "elements": [
          { "id": "orders", "type": "Service", "name": "OrderService",
            "children": [
              { "id": "describe", "type": "Operation", "name": "Describe", "typeRef": { "type": "string" },
                "children": [ { "id": "describe-id", "type": "Parameter", "name": "id", "typeRef": { "type": "guid" } } ] },
              { "id": "place", "type": "Operation", "name": "Place",
                "children": [ { "id": "place-id", "type": "Parameter", "name": "id", "typeRef": { "type": "guid" } } ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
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

public class Agent(string name)
{
    public string Name { get; } = name;
}

public interface IOrderRepository
{
    void Add(Order order);
}
```

```csharp file src/Application/OrderService.cs
using Shop.Domain;

namespace Shop.Application;

public class OrderService(IOrderRepository orders)
{
    public string Describe(Guid id)
    {
        var agents = new List<Agent>();
        agents.Add(new Agent("bot"));
        var draft = new Order { Id = id };
        return $"{draft.Id} {agents.Count}";
    }

    public void Place(Guid id)
    {
        var order = new Order { Id = id };
        orders.Add(order);
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/OrderService.cs:17", "messageContains": "`Place` creates `Order`" },
    { "rule": "optin/unmodelled.entityAction", "count": 1 }
  ]
}
```

## held-names-read-from-accesses-only

A method reads a property of the code's own holding a Domain class where the code types the path to it, as a cast of a context's `DbSet` does; a name the text accesses on a value the code doesn't type isn't enough, and a call is no access. `Notify` calls a library's `Groups(id)`, which reads no `Board.Groups`, and reads `board.Items` of its `Board` parameter, holding `Item`s: it only reads, and is reported for querying `Item`, though `Basket.Items` holds `Line`s. `Count` reads `board.Cards`, holding `Card`s: reported for querying `Card`. `Total` reads `Items` of a `dynamic` value, which the code doesn't type: no read of `Item` or `Line`.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Boards.Domain",
        "elements": [
          { "id": "group", "type": "Class", "name": "Group" },
          { "id": "card", "type": "Class", "name": "Card" },
          { "id": "item", "type": "Class", "name": "Item" },
          { "id": "line", "type": "Class", "name": "Line" }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Boards.Application",
        "elements": [
          { "id": "notifier", "type": "Service", "name": "BoardNotifier",
            "children": [
              { "id": "notify", "type": "Operation", "name": "Notify",
                "children": [ { "id": "notify-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } } ] },
              { "id": "count", "type": "Operation", "name": "Count", "typeRef": { "type": "int" } },
              { "id": "total", "type": "Operation", "name": "Total", "typeRef": { "type": "int" },
                "children": [ { "id": "total-basket", "type": "Parameter", "name": "basket", "typeRef": { "type": "object" } } ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Boards", "type": "Root Folder",
        "stereotypes": {
          "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] }
        },
        "elements": [
          { "id": "must-be-modelled", "type": "Must Be Modelled", "name": "Must Be Modelled", "stereotypes": { "Must Be Modelled": { "What": ["Interactions"] } } }
        ] }]
    }
  }
}
```

```csharp file src/Domain/Board.cs
namespace Boards.Domain;

public class Group { }

public class Card { }

public class Item { }

public class Line { }

public class Board
{
    public List<Group> Groups { get; } = [];

    public List<Item> Items { get; } = [];

    public List<Card> Cards { get; } = [];
}

public class Basket
{
    public List<Line> Items { get; } = [];
}
```

```csharp file src/Application/BoardNotifier.cs
using Boards.Domain;
using Microsoft.AspNetCore.SignalR;

namespace Boards.Application;

public class BoardNotifier(IHubContext<BoardHub> hub, Board board)
{
    public async Task Notify(string id)
    {
        var size = board.Items.Count;
        await hub.Clients.Groups(id).SendAsync("changed", size);
    }

    public int Count() => board.Cards.Count;

    public int Total(dynamic basket) => basket.Items.Count;
}

public class BoardHub : Hub { }
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/BoardNotifier.cs:8", "messageContains": "`Notify` only reads, querying `Item`" },
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/BoardNotifier.cs:14", "messageContains": "`Count` only reads, querying `Card`" },
    { "rule": "optin/unmodelled.entityAction", "count": 2 }
  ]
}
```
