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
