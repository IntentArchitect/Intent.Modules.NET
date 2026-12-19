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

## same-named-classes-of-different-owners

Two Domain classes share a name: each `FileItem` is nested in its own owner (`OutputConfig.FileItem`, `LegacyCorrelations.FileItem`), modelled by a folder per owner. `Ignore` creates an `OutputConfig.FileItem`, adds it to the config and saves it, and its Create Entity Action targets that `FileItem`. The other `FileItem` is another type of the code, so nothing is reported for it: a type the code names is the entity only when no other Domain class locates it.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Files.Domain",
        "elements": [
          { "id": "output-config-folder", "type": "Folder", "name": "OutputConfig", "children": [
            { "id": "config-file-item", "type": "Class", "name": "FileItem" }
          ] },
          { "id": "legacy-folder", "type": "Folder", "name": "LegacyCorrelations", "children": [
            { "id": "legacy-file-item", "type": "Class", "name": "FileItem" }
          ] }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Files.Application",
        "elements": [
          { "id": "editor", "type": "Service", "name": "IgnoreEditor",
            "children": [
              { "id": "ignore", "type": "Operation", "name": "Ignore",
                "children": [ { "id": "ignore-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "ignore-creates-file-item", "type": "Create Entity Action",
          "source": { "element": "ignore" }, "target": { "element": "config-file-item" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Files", "type": "Root Folder",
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

```csharp file src/Domain/OutputConfig.cs
namespace Files.Domain;

public class OutputConfig
{
    public FileItem[] Files { get; set; } = [];

    public static OutputConfig Load(string path) => new();

    public void Save() { }

    public class FileItem
    {
        public string RelativePath { get; set; }
    }
}

public class LegacyCorrelations
{
    public FileItem[] Files { get; set; } = [];

    public class FileItem
    {
        public string RelativePath { get; set; }
        public string Correlation { get; set; }
    }
}
```

```csharp file src/Application/IgnoreEditor.cs
using Files.Domain;

namespace Files.Application;

public class IgnoreEditor
{
    public void Ignore(string path)
    {
        var config = OutputConfig.Load("output.config");
        var files = config.Files.ToList();
        var item = new OutputConfig.FileItem { RelativePath = path };
        files.Add(item);
        config.Files = files.ToArray();
        config.Save();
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

## same-named-classes-of-different-owners-changed

`Unignore` finds an existing `OutputConfig.FileItem` in the files the config holds, changes it and saves the config, and its Update Entity Actions target that `FileItem` and the config. The item is typed through `config.Files`, a property `OutputConfig` declares, so its `FileItem` is `OutputConfig`'s, though the editor's own file can't name it unqualified: the other `FileItem` isn't asked for. An adoption was asked for an update of the other.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Files.Domain",
        "elements": [
          { "id": "output-config-folder", "type": "Folder", "name": "OutputConfig", "children": [
            { "id": "output-config", "type": "Class", "name": "OutputConfig" },
            { "id": "config-file-item", "type": "Class", "name": "FileItem" }
          ] },
          { "id": "legacy-folder", "type": "Folder", "name": "LegacyCorrelations", "children": [
            { "id": "legacy-file-item", "type": "Class", "name": "FileItem" }
          ] }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Files.Application",
        "elements": [
          { "id": "editor", "type": "Service", "name": "IgnoreEditor",
            "children": [
              { "id": "unignore", "type": "Operation", "name": "Unignore",
                "children": [ { "id": "unignore-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "unignore-updates-file-item", "type": "Update Entity Action",
          "source": { "element": "unignore" }, "target": { "element": "config-file-item" } },
        { "id": "unignore-updates-config", "type": "Update Entity Action",
          "source": { "element": "unignore" }, "target": { "element": "output-config" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Files", "type": "Root Folder",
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

```csharp file src/Domain/OutputConfig.cs
namespace Files.Domain;

public class OutputConfig
{
    public FileItem[] Files { get; set; } = [];

    public static OutputConfig? TryLoad(string path) => new();

    public void Save() { }

    public class FileItem
    {
        public string RelativePath { get; set; } = "";
        public string State { get; set; } = "";
    }
}

public class LegacyCorrelations
{
    public List<FileItem> Files { get; set; } = [];

    public class FileItem
    {
        public string RelativePath { get; set; } = "";
        public string State { get; set; } = "";
    }
}
```

```csharp file src/Application/IgnoreEditor.cs
using Files.Domain;

namespace Files.Application;

public static class IgnoreEditor
{
    public static IReadOnlyList<string> Unignore(string path)
    {
        var config = OutputConfig.TryLoad("output.config");
        if (config == null)
            return Array.Empty<string>();

        var files = config.Files.ToList();
        var affected = new List<string>();
        var item = files.FirstOrDefault(f => f.RelativePath == path);
        if (item == null)
            return affected;

        item.State = "";
        affected.Add(path);
        config.Files = files.ToArray();
        config.Save();
        return affected;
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

## modelled-actions-the-scan-reads-verify

What the rule reads the code doing, it verifies once modelled: a read of the files a loaded log holds (`log.Files`, of a log `OutputLog.TryLoad` declares it returns), a loop over the modules an application holds (`application.Modules`), and a change to a solution a helper declares it returns, then saved (`FolderStoreOf(...)`, `target.Save()`). An adoption modelled each as the rule asked, and each Entity Action was then reported as not in the code.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "kinds": ["intent.queries", "intent.updates"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Workspace.Domain",
        "elements": [
          { "id": "output-log", "type": "Class", "name": "OutputLog" },
          { "id": "output-log-file", "type": "Class", "name": "OutputLogFile",
            "children": [ { "id": "output-log-file-path", "type": "Attribute", "name": "RelativePath", "typeRef": { "type": "string" } } ] },
          { "id": "application", "type": "Class", "name": "Application" },
          { "id": "installed-module", "type": "Class", "name": "InstalledModule",
            "children": [ { "id": "installed-module-id", "type": "Attribute", "name": "ModuleId", "typeRef": { "type": "string" } } ] },
          { "id": "solution", "type": "Class", "name": "Solution" }
        ]
      }],
      "associations": [
        { "id": "output-log-files", "type": "Association",
          "source": { "element": "output-log", "name": "OutputLog", "multiplicity": "1", "navigable": false },
          "target": { "element": "output-log-file", "name": "Files", "multiplicity": "*", "navigable": true } },
        { "id": "application-modules", "type": "Association",
          "source": { "element": "application", "name": "Application", "multiplicity": "1", "navigable": false },
          "target": { "element": "installed-module", "name": "Modules", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Workspace.Application",
        "elements": [
          { "id": "correlations", "type": "Service", "name": "Correlations",
            "children": [
              { "id": "build-map", "type": "Operation", "name": "BuildMap",
                "children": [ { "id": "build-map-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "installed-modules", "type": "Operation", "name": "GetInstalledModules",
                "children": [ { "id": "installed-modules-id", "type": "Parameter", "name": "applicationId", "typeRef": { "type": "string" } } ] },
              { "id": "add-folder", "type": "Operation", "name": "AddWorkspaceFolder",
                "children": [ { "id": "add-folder-path", "type": "Parameter", "name": "folderPath", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "build-map-queries-files", "type": "Query Entity Action",
          "source": { "element": "build-map" }, "target": { "element": "output-log-file", "multiplicity": "*" } },
        { "id": "installed-modules-queries-modules", "type": "Query Entity Action",
          "source": { "element": "installed-modules" }, "target": { "element": "installed-module", "multiplicity": "*" } },
        { "id": "add-folder-updates-solution", "type": "Update Entity Action",
          "source": { "element": "add-folder" }, "target": { "element": "solution" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Workspace", "type": "Root Folder",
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

```csharp file src/Domain/Workspace.cs
namespace Workspace.Domain;

public class OutputLog
{
    public List<OutputLogFile> Files { get; set; } = [];

    public static OutputLog? TryLoad(string path) => null;
}

public class OutputLogFile
{
    public string RelativePath { get; set; } = "";
}

public class Application
{
    public List<InstalledModule> Modules { get; set; } = [];
}

public class InstalledModule
{
    public string ModuleId { get; set; } = "";
}

public class Solution
{
    public List<string> WorkspaceFolders { get; set; } = [];

    public void AddWorkspaceFolder(string path) => WorkspaceFolders.Add(path);

    public void Save() { }
}
```

```csharp file src/Application/Correlations.cs
using Workspace.Domain;

namespace Workspace.Application;

public class SolutionContext
{
    public Solution Solution { get; } = new();

    public Application GetApplication(string id) => new();
}

public static class FolderStores
{
    public static Solution FolderStoreOf(Solution solution) => solution;
}

public class Correlations
{
    private readonly SolutionContext _context;

    public Correlations(SolutionContext context)
    {
        _context = context;
    }

    public Dictionary<string, OutputLogFile> BuildMap(string path)
    {
        var map = new Dictionary<string, OutputLogFile>();
        var log = OutputLog.TryLoad(path);
        if (log?.Files != null)
        {
            foreach (var file in log.Files)
            {
                map[file.RelativePath] = file;
            }
        }

        return map;
    }

    public List<string> GetInstalledModules(string applicationId)
    {
        var application = _context.GetApplication(applicationId);
        var result = new List<string>();
        foreach (var module in application.Modules)
        {
            result.Add(module.ModuleId);
        }

        return result;
    }

    public void AddWorkspaceFolder(string folderPath)
    {
        var target = FolderStores.FolderStoreOf(_context.Solution);
        target.AddWorkspaceFolder(folderPath);
        target.Save();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "intent.queries", "element": "build-map-queries-files", "outcome": "verified" },
    { "kind": "intent.queries", "element": "installed-modules-queries-modules", "outcome": "verified" },
    { "kind": "intent.updates", "element": "add-folder-updates-solution", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "count": 0 }
  ]
}
```

## parts-reached-through-another-class-member-of-the-same-name

A module configuration and a package's interoperability, a part of the configuration, each hold `Dependencies`. `PackageAsModule` makes a configuration, adds a dependency to the configuration's `Dependencies` and saves it: the code types `moduleConfiguration` as the configuration, so nothing is done to the interoperability, whose `Dependencies` only shares the name. An adoption was asked for an update of the interoperability.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Modules.Domain",
        "elements": [
          { "id": "module-configuration", "type": "Class", "name": "ModuleConfiguration" },
          { "id": "interoperability", "type": "Class", "name": "PackageInteroperability" },
          { "id": "module-dependency", "type": "Class", "name": "ModuleDependency" }
        ]
      }],
      "associations": [
        { "id": "configuration-dependencies", "type": "Association",
          "source": { "element": "module-configuration", "name": "ModuleConfiguration", "multiplicity": "1", "navigable": false },
          "target": { "element": "module-dependency", "name": "Dependencies", "multiplicity": "*", "navigable": true } },
        { "id": "configuration-interoperability", "type": "Association",
          "source": { "element": "module-configuration", "name": "ModuleConfiguration", "multiplicity": "1", "navigable": false },
          "target": { "element": "interoperability", "name": "Interoperability", "multiplicity": "*", "navigable": true } },
        { "id": "interoperability-dependencies", "type": "Association",
          "source": { "element": "interoperability", "name": "PackageInteroperability", "multiplicity": "1", "navigable": false },
          "target": { "element": "module-dependency", "name": "Dependencies", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Modules.Application",
        "elements": [
          { "id": "packager", "type": "Service", "name": "Packager",
            "children": [
              { "id": "package-as-module", "type": "Operation", "name": "PackageAsModule",
                "children": [ { "id": "package-as-module-id", "type": "Parameter", "name": "moduleId", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "package-creates-configuration", "type": "Create Entity Action",
          "source": { "element": "package-as-module" }, "target": { "element": "module-configuration" } },
        { "id": "package-creates-dependency", "type": "Create Entity Action",
          "source": { "element": "package-as-module" }, "target": { "element": "module-dependency" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Modules", "type": "Root Folder",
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

```csharp file src/Domain/Modules.cs
namespace Modules.Domain;

public class ModuleConfiguration
{
    public string Id { get; set; } = "";
    public List<PackageInteroperability> Interoperability { get; set; } = [];
    public List<ModuleDependency> Dependencies { get; set; } = [];

    public void Save(string path) { }
}

public class PackageInteroperability
{
    public List<ModuleDependency> Dependencies { get; set; } = [];
}

public class ModuleDependency
{
    public ModuleDependency(string id)
    {
        Id = id;
    }

    public string Id { get; }
}
```

```csharp file src/Application/Packager.cs
using Modules.Domain;

namespace Modules.Application;

public class Packager
{
    public void PackageAsModule(string moduleId)
    {
        var moduleConfiguration = new ModuleConfiguration { Id = moduleId };
        if (!moduleConfiguration.Dependencies.Exists(p => p.Id == "core"))
        {
            moduleConfiguration.Dependencies.Add(new ModuleDependency("core"));
        }

        moduleConfiguration.Save("module.config");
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

## only-data-access-the-code-states

What the model is asked to state is data access the code states, and the code's own methods are read by what they do, not by their names. Every operation loads a `Package` through the code's own generic loader (`Files.Load<Package>`), a query each states:

- `GetPackage` maps it with an extension method, `package.MapToDto()`: not a method of the package's own, so not a change.
- `ListIgnored` filters `package.Elements`, an array of `Element`s: a collection of them, not an element.
- `Index` hands it to `PackageIndex.UpdatePackageIndex` and `Cache` to `PackageCache.Set`, the code's own methods, which change no package: by their names, an update.
- `Group` adds each element to a list it gets as an `out var` from a dictionary, which the code doesn't type: no create.
- `ToNames` reads the packages it is handed, `Count` the elements it is handed, and `None` returns `Array.Empty<Package>()`: none is data access, so they read nothing and aren't asked for a query.
- `Summarize` reads the packages listed on the event it is handed, `Walk` those of each catalog it is handed, through a loop, and `ToSummary`, a mapping a generator implements, has only attributes naming `Package.Elements`: none reads stored data.

- `Normalize` trims the name of the package it loaded and never saves it: nothing tracks a `Package` (no persistence framework maps it, and the Domain designer gives it no Repository), so the change stays on the copy it loaded and updates nothing.
- `Label` adds a package to a `ConditionalWeakTable`, a keyed collection: no create.

`Rename` loads one, calls its own `Rename` and saves it: an update, which it states. `Restore` does the same and states nothing, and `Retitle` changes a package of a shelf it loads, puts the list back and saves the shelf whole, which saves the package too: those two are the findings, as what the code does is still read.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Files.Domain",
        "elements": [
          { "id": "package", "type": "Class", "name": "Package",
            "children": [ { "id": "package-rename", "type": "Operation", "name": "Rename" } ] },
          { "id": "element", "type": "Class", "name": "Element" }
        ]
      }],
      "associations": [
        { "id": "package-elements", "type": "Association",
          "source": { "element": "package", "name": "Package", "multiplicity": "1", "navigable": false },
          "target": { "element": "element", "name": "Elements", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Files.Application",
        "elements": [
          { "id": "packages", "type": "Service", "name": "PackageService",
            "children": [
              { "id": "get-package", "type": "Operation", "name": "GetPackage", "typeRef": { "type": "string" },
                "children": [ { "id": "get-package-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "list-ignored", "type": "Operation", "name": "ListIgnored", "typeRef": { "type": "string", "collection": true },
                "children": [ { "id": "list-ignored-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "index", "type": "Operation", "name": "Index",
                "children": [ { "id": "index-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "cache", "type": "Operation", "name": "Cache",
                "children": [ { "id": "cache-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "group", "type": "Operation", "name": "Group", "typeRef": { "type": "int" },
                "children": [ { "id": "group-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "rename", "type": "Operation", "name": "Rename",
                "children": [
                  { "id": "rename-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } },
                  { "id": "rename-name", "type": "Parameter", "name": "name", "typeRef": { "type": "string" } }
                ] },
              { "id": "restore", "type": "Operation", "name": "Restore",
                "children": [ { "id": "restore-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "normalize", "type": "Operation", "name": "Normalize", "typeRef": { "type": "string" },
                "children": [ { "id": "normalize-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "label", "type": "Operation", "name": "Label",
                "children": [ { "id": "label-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "retitle", "type": "Operation", "name": "Retitle",
                "children": [ { "id": "retitle-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] }
            ] },
          { "id": "mapper", "type": "Service", "name": "PackageMapper",
            "children": [
              { "id": "to-names", "type": "Operation", "name": "ToNames", "typeRef": { "type": "string", "collection": true } },
              { "id": "count", "type": "Operation", "name": "Count", "typeRef": { "type": "int" } },
              { "id": "none", "type": "Operation", "name": "None", "typeRef": { "type": "string", "collection": true } },
              { "id": "summarize", "type": "Operation", "name": "Summarize", "typeRef": { "type": "int" } },
              { "id": "walk", "type": "Operation", "name": "Walk", "typeRef": { "type": "int" } },
              { "id": "to-summary", "type": "Operation", "name": "ToSummary", "typeRef": { "type": "string" } }
            ] }
        ]
      }],
      "associations": [
        { "id": "get-package-queries", "type": "Query Entity Action", "source": { "element": "get-package" }, "target": { "element": "package" } },
        { "id": "list-ignored-queries", "type": "Query Entity Action", "source": { "element": "list-ignored" }, "target": { "element": "package" } },
        { "id": "index-queries", "type": "Query Entity Action", "source": { "element": "index" }, "target": { "element": "package" } },
        { "id": "cache-queries", "type": "Query Entity Action", "source": { "element": "cache" }, "target": { "element": "package" } },
        { "id": "group-queries", "type": "Query Entity Action", "source": { "element": "group" }, "target": { "element": "package" } },
        { "id": "rename-updates", "type": "Update Entity Action", "source": { "element": "rename" }, "target": { "element": "package-rename" } },
        { "id": "normalize-queries", "type": "Query Entity Action", "source": { "element": "normalize" }, "target": { "element": "package" } },
        { "id": "label-queries", "type": "Query Entity Action", "source": { "element": "label" }, "target": { "element": "package" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Files", "type": "Root Folder",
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

```csharp file src/Domain/Package.cs
namespace Files.Domain;

public class Package
{
    public string Id { get; set; }
    public string Name { get; set; }
    public Element[] Elements { get; set; } = [];

    public void Rename(string name) => Name = name;
}

public class Element
{
    public string Kind { get; set; }
    public string Name { get; set; }
    public bool Ignored { get; set; }
}
```

```csharp file src/Application/Files.cs
namespace Files.Application;

public static class Files
{
    public static T Load<T>(string path) where T : new() => new T();

    public static void Save<T>(T value) { }
}

public static class PackageMapping
{
    public static string MapToDto(this Files.Domain.Package package) => package.Name;
}

public class PackageIndex
{
    private readonly Dictionary<string, string> _names = new();

    public void UpdatePackageIndex(Files.Domain.Package package) => _names[package.Id] = package.Name;
}

public class PackageCache
{
    private readonly Dictionary<string, object> _entries = new();

    public void Set(string path, object value) => _entries[path] = value;
}

public class Shelf
{
    public Files.Domain.Package[] Packages { get; set; } = [];

    public static Shelf Open(string path) => new();

    public void Save() { }
}

public class Catalog
{
    public List<Files.Domain.Package> Packages { get; } = [];
}

public class PackagesChanged
{
    public List<Files.Domain.Package> Packages { get; } = [];
}
```

```csharp file src/Application/PackageService.cs
using Files.Domain;

namespace Files.Application;

public class PackageService(PackageIndex index, PackageCache cache)
{
    public string GetPackage(string path)
    {
        var package = Files.Load<Package>(path);
        return package.MapToDto();
    }

    public List<string> ListIgnored(string path)
    {
        var package = Files.Load<Package>(path);
        return package.Elements.Where(x => x.Ignored).Select(x => x.Name).ToList();
    }

    public void Index(string path)
    {
        var package = Files.Load<Package>(path);
        index.UpdatePackageIndex(package);
    }

    public void Cache(string path)
    {
        var package = Files.Load<Package>(path);
        cache.Set(path, package);
    }

    public int Group(string path)
    {
        var package = Files.Load<Package>(path);
        var map = new Dictionary<string, List<Element>>();
        foreach (var element in package.Elements)
        {
            if (!map.TryGetValue(element.Kind, out var children))
            {
                map[element.Kind] = children = [];
            }

            children.Add(element);
        }

        return map.Count;
    }

    public void Rename(string path, string name)
    {
        var package = Files.Load<Package>(path);
        package.Rename(name);
        Files.Save(package);
    }

    public void Restore(string path)
    {
        var package = Files.Load<Package>(path);
        package.Rename(package.Id);
        Files.Save(package);
    }

    public string Normalize(string path)
    {
        var package = Files.Load<Package>(path);
        package.Name = package.Name.Trim();
        return package.Name;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Package, string> Labels = new();

    public void Label(string path)
    {
        var package = Files.Load<Package>(path);
        Labels.AddOrUpdate(package, path);
    }

    public void Retitle(string path)
    {
        var shelf = Shelf.Open(path);
        var packages = shelf.Packages.ToList();
        var item = packages.FirstOrDefault(x => x.Id == path);
        item.Name = path;
        shelf.Packages = packages.ToArray();
        shelf.Save();
    }
}
```

```csharp file src/Application/PackageMapper.cs
using Files.Domain;

namespace Files.Application;

public static partial class PackageMapper
{
    public static List<string> ToNames(this IEnumerable<Package> packages) => packages.Select(x => x.Name).ToList();

    public static int Count(IReadOnlyList<Element> elements) => elements.Count;

    public static Package[] None() => Array.Empty<Package>();

    public static int Summarize(PackagesChanged changed) => changed.Packages.Count;

    public static int Walk(IEnumerable<Catalog> catalogs)
    {
        var total = 0;
        foreach (var catalog in catalogs)
        {
            if (catalog?.Packages == null) continue;
            foreach (var package in catalog.Packages)
            {
                total += package.Elements.Length;
            }
        }

        return total;
    }

    [MapProperty(nameof(Files.Domain.Package.Elements), "Items")]
    public static partial string ToSummary(Package source);
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "subject": "src/Application/PackageService.cs:58", "messageContains": "`Restore` updates `Package`" },
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "messageContains": "`Retitle` updates `Package`" },
    { "rule": "optin/unmodelled.entityAction", "count": 2 }
  ]
}
```

## only-data-access-the-code-states-in-every-language

The same shapes in TypeScript, Java and Python, each a service of its own that loads a `Package` through a store the Domain designer models as its Repository, a query each states: `index` hands the package to the code's own `PackageIndex.updatePackageIndex`, which changes no package, and `toNames` reads the packages it is handed. TypeScript's `listIgnored` also filters `pkg.elements`, an array of `Element`s. None is an update, and the mapper reads nothing, so nothing is reported.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions", "intent.java", "intent.python"], "language": "typescript" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Files.Domain",
        "elements": [
          { "id": "package", "type": "Class", "name": "Package" },
          { "id": "element", "type": "Class", "name": "Element" },
          { "id": "ts-store", "type": "Repository", "name": "TsPackageStore", "typeRef": { "element": "package" } },
          { "id": "java-store", "type": "Repository", "name": "JavaPackageStore", "typeRef": { "element": "package" } },
          { "id": "python-store", "type": "Repository", "name": "PythonPackageStore", "typeRef": { "element": "package" } }
        ]
      }],
      "associations": [
        { "id": "package-elements", "type": "Association",
          "source": { "element": "package", "name": "Package", "multiplicity": "1", "navigable": false },
          "target": { "element": "element", "name": "Elements", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Files.Application",
        "elements": [
          { "id": "ts-packages", "type": "Service", "name": "TsPackages",
            "children": [
              { "id": "ts-list-ignored", "type": "Operation", "name": "listIgnored", "typeRef": { "type": "string", "collection": true },
                "children": [ { "id": "ts-list-ignored-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "ts-index", "type": "Operation", "name": "index",
                "children": [ { "id": "ts-index-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "ts-to-names", "type": "Operation", "name": "toNames", "typeRef": { "type": "string", "collection": true } }
            ] },
          { "id": "java-packages", "type": "Service", "name": "JavaPackages",
            "children": [
              { "id": "java-index", "type": "Operation", "name": "index",
                "children": [ { "id": "java-index-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "java-to-names", "type": "Operation", "name": "toNames", "typeRef": { "type": "string", "collection": true } }
            ] },
          { "id": "python-packages", "type": "Service", "name": "PythonPackages",
            "children": [
              { "id": "python-index", "type": "Operation", "name": "index",
                "children": [ { "id": "python-index-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] },
              { "id": "python-to-names", "type": "Operation", "name": "to_names", "typeRef": { "type": "string", "collection": true } }
            ] }
        ]
      }],
      "associations": [
        { "id": "ts-list-ignored-queries", "type": "Query Entity Action", "source": { "element": "ts-list-ignored" }, "target": { "element": "package" } },
        { "id": "ts-index-queries", "type": "Query Entity Action", "source": { "element": "ts-index" }, "target": { "element": "package" } },
        { "id": "java-index-queries", "type": "Query Entity Action", "source": { "element": "java-index" }, "target": { "element": "package" } },
        { "id": "python-index-queries", "type": "Query Entity Action", "source": { "element": "python-index" }, "target": { "element": "package" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Files", "type": "Root Folder",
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
export class Element {
    name = "";
    ignored = false;
}

export class Package {
    id = "";
    name = "";
    elements: Element[] = [];
}

export class TsPackageStore {
    load(path: string): Package {
        return new Package();
    }
}

export class PackageIndex {
    private names = new Map<string, string>();

    updatePackageIndex(pkg: Package): void {
        this.names.set(pkg.id, pkg.name);
    }
}
```

```typescript file src/ts/ts-packages.ts
import { Package, PackageIndex, TsPackageStore } from "./domain";

export class TsPackages {
    constructor(private store: TsPackageStore, private packageIndex: PackageIndex) {}

    listIgnored(path: string): string[] {
        const pkg: Package = this.store.load(path);
        return pkg.elements.filter(x => x.ignored).map(x => x.name);
    }

    index(path: string): void {
        const pkg: Package = this.store.load(path);
        this.packageIndex.updatePackageIndex(pkg);
    }

    toNames(packages: Package[]): string[] {
        return packages.map(x => x.name);
    }
}
```

```java file src/java/files/Package.java
package files;

public class Package {
    public String id;
    public String name;
}
```

```java file src/java/files/JavaPackageStore.java
package files;

public class JavaPackageStore {
    public Package load(String path) {
        return new Package();
    }
}
```

```java file src/java/files/PackageIndex.java
package files;

import java.util.HashMap;
import java.util.Map;

public class PackageIndex {
    private final Map<String, String> names = new HashMap<>();

    public void updatePackageIndex(Package pkg) {
        names.put(pkg.id, pkg.name);
    }
}
```

```java file src/java/files/JavaPackages.java
package files;

import java.util.List;

public class JavaPackages {
    private final JavaPackageStore store;
    private final PackageIndex packageIndex;

    public JavaPackages(JavaPackageStore store, PackageIndex packageIndex) {
        this.store = store;
        this.packageIndex = packageIndex;
    }

    public void index(String path) {
        Package pkg = store.load(path);
        packageIndex.updatePackageIndex(pkg);
    }

    public List<String> toNames(List<Package> packages) {
        return packages.stream().map(x -> x.name).toList();
    }
}
```

```python file src/python/files/domain.py
class Package:
    def __init__(self) -> None:
        self.id = ""
        self.name = ""


class PythonPackageStore:
    def load(self, path: str) -> Package:
        return Package()


class PackageIndex:
    def __init__(self) -> None:
        self.names: dict[str, str] = {}

    def update_package_index(self, pkg: Package) -> None:
        self.names[pkg.id] = pkg.name
```

```python file src/python/files/python_packages.py
from files.domain import Package, PackageIndex, PythonPackageStore


class PythonPackages:
    def __init__(self, store: PythonPackageStore, package_index: PackageIndex) -> None:
        self.store = store
        self.package_index = package_index

    def index(self, path: str) -> None:
        pkg: Package = self.store.load(path)
        self.package_index.update_package_index(pkg)

    def to_names(self, packages: list[Package]) -> list[str]:
        return [x.name for x in packages]
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "count": 0 }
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

## method-passed-as-a-delegate-isnt-a-call

A method passed by name as a delegate runs when what it is handed to calls it, not as part of the operation that hands it on. `ForPass` gives a new resolver `new PackagePass(packages).ScanAt` and calls nothing: `ScanAt` reads a `Package`, but that read isn't asked of `ForPass`. `Resolve` calls `ScanAt`, so it only reads, querying `Package`: reported. An adoption's `ForPass` was asked for a Query Entity Action of what the delegate it passed on reads.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Metadata.Domain",
        "elements": [
          { "id": "package", "type": "Class", "name": "Package" },
          { "id": "package-repository", "type": "Repository", "name": "IPackageRepository", "typeRef": { "element": "package" } }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Metadata.Application",
        "elements": [
          { "id": "resolver", "type": "Service", "name": "ModelElementResolver",
            "children": [
              { "id": "for-pass", "type": "Operation", "name": "ForPass", "typeRef": { "type": "IResolver" } },
              { "id": "resolve", "type": "Operation", "name": "Resolve", "typeRef": { "type": "string" },
                "children": [ { "id": "resolve-path", "type": "Parameter", "name": "path", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Metadata", "type": "Root Folder",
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

```csharp file src/Domain/Package.cs
namespace Metadata.Domain;

public class Package
{
    public string Name { get; set; } = "";
}

public interface IPackageRepository
{
    Package? Get(string path);
}
```

```csharp file src/Application/ModelElementResolver.cs
using Metadata.Domain;

namespace Metadata.Application;

public class ModelElementResolver(IPackageRepository packages)
{
    public IResolver ForPass() => new Resolver(new PackagePass(packages).ScanAt);

    public string? Resolve(string path) => new PackagePass(packages).ScanAt(path)?.Name;
}

public interface IResolver
{
}

public sealed class Resolver(Func<string, Package?> scanAt) : IResolver
{
    public Func<string, Package?> ScanAt { get; } = scanAt;
}

public sealed class PackagePass(IPackageRepository packages)
{
    public Package? ScanAt(string path) => packages.Get(path);
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "messageContains": "`Resolve` only reads, querying `Package`" },
    { "rule": "optin/unmodelled.entityAction", "messageContains": "`ForPass`", "count": 0 },
    { "rule": "optin/unmodelled.entityAction", "count": 1 }
  ]
}
```

## writes-reached-through-a-delegate-arent-only-reading

What a method passed by name does may run as part of the operation that passes it on, so a write it makes still counts: the operation isn't one that only reads. Only a read reached that way doesn't make it one that does, as `ForPass`'s doesn't.

- `UndoClear` reads a `Conversation`, then holds a slot with a lambda calling `UndoClearAsync`, which hands `Restore` by name to `Locked`, which calls it: `Restore` updates the conversation. It is reported for that update, not as only reading.
- `RemoveWorktree` hands `DropWorktree` by name to `RunLocked`, which calls it and deletes a `Worktree`, then reads one through a `WorktreeRemover` it gives a `WorktreeUsers` of itself. It is reported for the delete, not as only reading.

An adoption's two operations shaped like these were reported as only reading once references stopped being read.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Chat.Domain",
        "elements": [
          { "id": "conversation", "type": "Class", "name": "Conversation" },
          { "id": "worktree", "type": "Class", "name": "Worktree" },
          { "id": "conversation-repository", "type": "Repository", "name": "IConversationRepository", "typeRef": { "element": "conversation" } },
          { "id": "worktree-repository", "type": "Repository", "name": "IWorktreeRepository", "typeRef": { "element": "worktree" } }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Chat.Application",
        "elements": [
          { "id": "orchestrator", "type": "Service", "name": "ChatOrchestrator",
            "children": [
              { "id": "undo-clear", "type": "Operation", "name": "UndoClear", "typeRef": { "type": "bool" },
                "children": [ { "id": "undo-clear-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } } ] },
              { "id": "remove-worktree", "type": "Operation", "name": "RemoveWorktree", "typeRef": { "type": "string" },
                "children": [ { "id": "remove-worktree-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Chat", "type": "Root Folder",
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

```csharp file src/Domain/Conversation.cs
namespace Chat.Domain;

public class Conversation
{
    public string Id { get; set; } = "";
}

public class Worktree
{
    public string Id { get; set; } = "";
}

public interface IConversationRepository
{
    Conversation? Get(string id);

    void Update(Conversation conversation);
}

public interface IWorktreeRepository
{
    Worktree? Find(string path);

    void Delete(string id);
}
```

```csharp file src/Application/ChatOrchestrator.cs
using Chat.Domain;

namespace Chat.Application;

public class ChatOrchestrator(IConversationRepository conversations, IWorktreeRepository worktrees)
{
    public async Task<bool> UndoClear(string id)
    {
        var conversation = conversations.Get(id);
        return await HoldTurnSlotAsync(() => UndoClearAsync(conversation!));
    }

    public async Task<string?> RemoveWorktree(string id)
    {
        await RunLocked(id, DropWorktree);
        return await new WorktreeRemover(new WorktreeUsers(this)).RemoveAsync(id);
    }

    internal string? FindOtherUser(string path) => worktrees.Find(path)?.Id;

    private async Task<T> HoldTurnSlotAsync<T>(Func<Task<T>> work) => await work();

    private Task<bool> UndoClearAsync(Conversation conversation) => Locked(conversation, Restore);

    private Task<bool> Locked(Conversation conversation, Func<Conversation, bool> step) => Task.FromResult(step(conversation));

    private bool Restore(Conversation conversation)
    {
        conversations.Update(conversation);
        return true;
    }

    private Task RunLocked(string id, Func<string, Task> step) => step(id);

    private Task DropWorktree(string id)
    {
        worktrees.Delete(id);
        return Task.CompletedTask;
    }

    private sealed class WorktreeUsers(ChatOrchestrator owner) : IWorktreeUsers
    {
        public string? FindOtherUser(string path) => owner.FindOtherUser(path);
    }
}

public interface IWorktreeUsers
{
    string? FindOtherUser(string path);
}

public sealed class WorktreeRemover(IWorktreeUsers users)
{
    public Task<string?> RemoveAsync(string path) => Task.FromResult(users.FindOtherUser(path));
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "messageContains": "`UndoClear` updates `Conversation`" },
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "messageContains": "`RemoveWorktree` deletes `Worktree`" },
    { "rule": "optin/unmodelled.entityAction", "messageContains": "only reads", "count": 0 },
    { "rule": "optin/unmodelled.entityAction", "count": 2 }
  ]
}
```

## reads-feeding-a-modelled-operations-write-arent-only-reading

An operation whose reads feed a change another modelled operation makes doesn't only read: reading isn't its whole job. The change is asked of the operation that makes it, as a facade isn't asked for its handler's writes, and the reads that feed it aren't a query.

- `UndoClear` reads a `Conversation`, then, in a lambda it hands its own turn-slot helper, has `ConversationManager.SaveConversationAsync` update it, an operation whose Update Entity Action states it.
- `RemoveWorktree` reads the `ConversationIndex`es through a `WorktreeUsers` of itself it gives a `WorktreeRemover`, then has `WorktreeStore.RemoveAsync`, which states its Delete Entity Action, delete the `Worktree`.
- `Title` reads a `Conversation` and calls `ConversationManager.Describe`, which only reads too: it is still one that only reads.

An adoption's two operations shaped like the first two were reported as only reading, once a read reached through a method passed by name no longer stood for them at a site their exception covered.

```json case
{ "phase": 4, "cases": ["optin/unmodelled.entityAction"], "requirements": ["R49"], "packs": ["intent.core", "intent.domain", "intent.services", "intent.interactions"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Chat.Domain",
        "elements": [
          { "id": "conversation", "type": "Class", "name": "Conversation" },
          { "id": "conversation-index", "type": "Class", "name": "ConversationIndex" },
          { "id": "worktree", "type": "Class", "name": "Worktree" },
          { "id": "conversation-repository", "type": "Repository", "name": "IConversationRepository", "typeRef": { "element": "conversation" } },
          { "id": "index-repository", "type": "Repository", "name": "IConversationIndexRepository", "typeRef": { "element": "conversation-index" } },
          { "id": "worktree-repository", "type": "Repository", "name": "IWorktreeRepository", "typeRef": { "element": "worktree" } }
        ]
      }]
    },
    "Services": {
      "packages": [{
        "id": "services", "name": "Chat.Application",
        "elements": [
          { "id": "orchestrator", "type": "Service", "name": "ChatOrchestrator",
            "children": [
              { "id": "undo-clear", "type": "Operation", "name": "UndoClear", "typeRef": { "type": "bool" },
                "children": [ { "id": "undo-clear-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } } ] },
              { "id": "remove-worktree", "type": "Operation", "name": "RemoveWorktree", "typeRef": { "type": "string" },
                "children": [ { "id": "remove-worktree-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } } ] },
              { "id": "title", "type": "Operation", "name": "Title", "typeRef": { "type": "string" },
                "children": [ { "id": "title-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } } ] }
            ] },
          { "id": "manager", "type": "Service", "name": "ConversationManager",
            "children": [
              { "id": "save", "type": "Operation", "name": "SaveConversationAsync",
                "children": [ { "id": "save-conversation", "type": "Parameter", "name": "conversation", "typeRef": { "element": "conversation" } } ] },
              { "id": "describe", "type": "Operation", "name": "Describe", "typeRef": { "type": "string" },
                "children": [ { "id": "describe-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } } ] }
            ] },
          { "id": "worktree-store", "type": "Service", "name": "WorktreeStore",
            "children": [
              { "id": "remove", "type": "Operation", "name": "RemoveAsync",
                "children": [ { "id": "remove-id", "type": "Parameter", "name": "id", "typeRef": { "type": "string" } } ] }
            ] }
        ]
      }],
      "associations": [
        { "id": "save-updates-conversation", "type": "Update Entity Action", "source": { "element": "save" }, "target": { "element": "conversation" } },
        { "id": "describe-queries-conversation", "type": "Query Entity Action", "source": { "element": "describe" }, "target": { "element": "conversation" } },
        { "id": "remove-deletes-worktree", "type": "Delete Entity Action", "source": { "element": "remove" }, "target": { "element": "worktree" } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Chat", "type": "Root Folder",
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

```csharp file src/Domain/Conversation.cs
namespace Chat.Domain;

public class Conversation
{
    public string Id { get; set; } = "";

    public string Title { get; set; } = "";
}

public class ConversationIndex
{
    public string Id { get; set; } = "";
}

public class Worktree
{
    public string Id { get; set; } = "";
}

public interface IConversationRepository
{
    Conversation? Get(string id);

    void Update(Conversation conversation);
}

public interface IConversationIndexRepository
{
    List<ConversationIndex> LoadAll();
}

public interface IWorktreeRepository
{
    void Delete(string id);
}
```

```csharp file src/Application/ChatOrchestrator.cs
using Chat.Domain;

namespace Chat.Application;

public class ChatOrchestrator(ConversationManager manager, WorktreeStore worktreeStore, IConversationRepository conversations, IConversationIndexRepository indexes)
{
    public async Task<bool> UndoClear(string id)
    {
        var conversation = conversations.Get(id);
        return await HoldTurnSlotAsync(() => UndoClearAsync(conversation!));
    }

    public async Task<string?> RemoveWorktree(string id)
    {
        if (await new WorktreeRemover(new WorktreeUsers(this)).FindOtherUserAsync(id) is { } other)
        {
            return other;
        }

        await worktreeStore.RemoveAsync(id);
        return null;
    }

    public string Title(string id) => conversations.Get(id)?.Title ?? manager.Describe(id);

    internal string? FindOtherUser(string id) => indexes.LoadAll().FirstOrDefault(x => x.Id != id)?.Id;

    private async Task<T> HoldTurnSlotAsync<T>(Func<Task<T>> work) => await work();

    private async Task<bool> UndoClearAsync(Conversation conversation)
    {
        await manager.SaveConversationAsync(conversation);
        return true;
    }

    private sealed class WorktreeUsers(ChatOrchestrator owner) : IWorktreeUsers
    {
        public string? FindOtherUser(string id) => owner.FindOtherUser(id);
    }
}

public interface IWorktreeUsers
{
    string? FindOtherUser(string id);
}

public sealed class WorktreeRemover(IWorktreeUsers users)
{
    public Task<string?> FindOtherUserAsync(string id) => Task.FromResult(users.FindOtherUser(id));
}
```

```csharp file src/Application/ConversationManager.cs
using Chat.Domain;

namespace Chat.Application;

public class ConversationManager(IConversationRepository conversations)
{
    public Task SaveConversationAsync(Conversation conversation)
    {
        conversations.Update(conversation);
        return Task.CompletedTask;
    }

    public string Describe(string id) => conversations.Get(id)?.Id ?? "";
}

public class WorktreeStore(IWorktreeRepository worktrees)
{
    public Task RemoveAsync(string id)
    {
        worktrees.Delete(id);
        return Task.CompletedTask;
    }
}
```

```json expect
{
  "findings": [
    { "rule": "optin/unmodelled.entityAction", "severity": "error", "messageContains": "`Title` only reads, querying `Conversation`" },
    { "rule": "optin/unmodelled.entityAction", "messageContains": "`UndoClear`", "count": 0 },
    { "rule": "optin/unmodelled.entityAction", "messageContains": "`RemoveWorktree`", "count": 0 },
    { "rule": "optin/unmodelled.entityAction", "count": 1 }
  ]
}
```
