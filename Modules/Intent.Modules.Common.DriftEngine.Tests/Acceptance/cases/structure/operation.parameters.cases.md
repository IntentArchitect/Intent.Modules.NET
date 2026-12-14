# operation.parameters

A modelled operation or constructor has the parameters the model lists, by name and type, in order; the code side is the method's or constructor's parameter list, and the `list` comparer needs the same items in the same order (rules.md, What is compared). Each item's type maps through the language profile as `parameter.type` does. With one method of the operation's name, that method is the operation's; parameter types choose only among overloads (rules.md, Locating an element's code). It is a `stated: always` kind that depends on the member: when the method isn't there, the claim is blocked. The cases don't spell out `expected` and `actual`, since the canonical text of a parameter item isn't defined.

## verified

`Order.AddOrderItem`'s four parameters are the method's four, with the same names and types in the same order.

```json case
{ "phase": 1, "kinds": ["operation.parameters"], "traces": ["ESC-DOM-64"], "requirements": ["R2", "R10", "R41", "R42"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-add-order-item", "type": "Operation", "name": "AddOrderItem",
                "children": [
                  { "id": "order-add-order-item-product-id", "type": "Parameter", "name": "productId", "typeRef": { "type": "int" } },
                  { "id": "order-add-order-item-product-name", "type": "Parameter", "name": "productName", "typeRef": { "type": "string" } },
                  { "id": "order-add-order-item-unit-price", "type": "Parameter", "name": "unitPrice", "typeRef": { "type": "decimal" } },
                  { "id": "order-add-order-item-units", "type": "Parameter", "name": "units", "typeRef": { "type": "int" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class Order
{
    private readonly List<OrderItem> _orderItems = [];

    public void AddOrderItem(int productId, string productName, decimal unitPrice, int units)
    {
        _orderItems.Add(new OrderItem(productId, productName, unitPrice, units));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-add-order-item", "outcome": "verified", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs:7" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "count": 0 }
  ]
}
```

## contradicted-order

The method takes `units` before `unitPrice`. The same parameters in another order are a different signature: contradicted.

```json case
{ "phase": 1, "base": "verified", "kinds": ["operation.parameters"], "traces": ["ESC-DOM-64"], "requirements": ["R1", "R10", "R11"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class Order
{
    private readonly List<OrderItem> _orderItems = [];

    public void AddOrderItem(int productId, string productName, int units, decimal unitPrice)
    {
        _orderItems.Add(new OrderItem(productId, productName, unitPrice, units));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-add-order-item", "outcome": "contradicted", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs:7" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "order-add-order-item" }
  ]
}
```

## contradicted-missing

The method has no `units` parameter: contradicted.

```json case
{ "phase": 1, "base": "verified", "kinds": ["operation.parameters"], "traces": ["ESC-DOM-64"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class Order
{
    private readonly List<OrderItem> _orderItems = [];

    public void AddOrderItem(int productId, string productName, decimal unitPrice)
    {
        _orderItems.Add(new OrderItem(productId, productName, unitPrice, 1));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-add-order-item", "outcome": "contradicted", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs:7" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "order-add-order-item" }
  ]
}
```

## blocked

`Order` has no `AddOrderItem`: the operation's `member.exists` claim is contradicted, and its parameters claim is blocked by it.

```json case
{ "phase": 1, "base": "verified", "kinds": ["operation.parameters", "member.exists"], "cases": ["engine/blocked"], "requirements": ["R1", "R5", "R8"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class Order
{
    private readonly List<OrderItem> _orderItems = [];
}
```

```json expect
{
  "claims": [
    { "kind": "member.exists", "element": "order-add-order-item", "outcome": "contradicted" },
    { "kind": "operation.parameters", "element": "order-add-order-item", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "member.exists" }
  ],
  "findings": [
    { "rule": "claim/member.exists", "severity": "error", "subject": "order-add-order-item" },
    { "rule": "claim/operation.parameters", "count": 0 }
  ]
}
```

## constructor

A modelled constructor's parameters against the constructor chosen for it. `OrderItem(int productId, int units)` is chosen over the protected parameterless constructor, and its parameters are the model's.

```json case
{ "phase": 1, "kinds": ["operation.parameters"], "traces": ["ESC-DOM-61"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "order-item", "type": "Class", "name": "OrderItem",
            "children": [
              { "id": "order-item-product-id", "type": "Attribute", "name": "ProductId", "typeRef": { "type": "int" } },
              { "id": "order-item-units", "type": "Attribute", "name": "Units", "typeRef": { "type": "int" } },
              { "id": "order-item-ctor", "type": "Class Constructor", "name": "OrderItem",
                "children": [
                  { "id": "order-item-ctor-product-id", "type": "Parameter", "name": "productId", "typeRef": { "type": "int" } },
                  { "id": "order-item-ctor-units", "type": "Parameter", "name": "units", "typeRef": { "type": "int" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/OrderItem.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class OrderItem
{
    protected OrderItem() { }

    public OrderItem(int productId, int units)
    {
        ProductId = productId;
        Units = units;
    }

    public int ProductId { get; private set; }

    public int Units { get; private set; }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-item-ctor", "outcome": "verified", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/OrderItem.cs:7" }
  ]
}
```

## constructor-names

The constructor takes `(int units, int productId)`. The types match position by position, so it is still the constructor chosen, but the names don't: contradicted.

```json case
{ "phase": 1, "base": "constructor", "kinds": ["operation.parameters"], "traces": ["ESC-DOM-61"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/OrderItem.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class OrderItem
{
    protected OrderItem() { }

    public OrderItem(int units, int productId)
    {
        ProductId = productId;
        Units = units;
    }

    public int ProductId { get; private set; }

    public int Units { get; private set; }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-item-ctor", "outcome": "contradicted", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/OrderItem.cs:7" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "order-item-ctor" }
  ]
}
```

## repository-operation

A Repository Operation's parameters against the interface method's: `GetAsync(int orderId)`.

```json case
{ "phase": 1, "kinds": ["operation.parameters"], "traces": ["ESC-DOM-73"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" } }
            ] },
          { "id": "order-repository", "type": "Repository", "name": "OrderRepository", "typeRef": { "element": "order" },
            "children": [
              { "id": "order-repository-get", "type": "Operation", "name": "GetAsync", "typeRef": { "element": "order" },
                "children": [
                  { "id": "order-repository-get-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class Order
{
    public int Id { get; private set; }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository
{
    Order Add(Order order);

    Task<Order> GetAsync(int orderId);
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-repository-get", "outcome": "verified", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs:7" }
  ]
}
```

## repository-operation-signature

`GetAsync` takes a `Guid`, not the modelled `int`: the Repository Operation's signature is contradicted.

```json case
{ "phase": 1, "base": "repository-operation", "kinds": ["operation.parameters"], "traces": ["ESC-DOM-73"], "requirements": ["R1", "R11", "R42"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository
{
    Order Add(Order order);

    Task<Order> GetAsync(Guid orderId);
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-repository-get", "outcome": "contradicted", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs:7" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "order-repository-get" }
  ]
}
```

## generic-type-definition-arguments

A repository's `FindAsync` takes a query shaper, `Func<IQueryable<Order>, IQueryable<Order>>`, which the model types with the Type-Definitions `Func` and `IQueryable` given their arguments. `IQueryable<T>` is one of C#'s collection forms, but the model names `IQueryable` itself, not a collection of `Order`, so the code's `IQueryable<Order>` is that type as written. The model's type reads with its arguments.

```json case
{ "phase": 1, "kinds": ["operation.parameters"], "traces": ["ESC-DOM-73"], "requirements": ["R2", "R41", "R42"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" } }
            ] },
          { "id": "order-repository", "type": "Repository", "name": "OrderRepository", "typeRef": { "element": "order" },
            "children": [
              { "id": "order-repository-find", "type": "Operation", "name": "FindAsync", "typeRef": { "element": "order", "nullable": true },
                "children": [
                  { "id": "order-repository-find-id", "type": "Parameter", "name": "id", "typeRef": { "type": "int" } },
                  { "id": "order-repository-find-query-options", "type": "Parameter", "name": "queryOptions",
                    "typeRef": { "type": "Func", "arguments": [
                      { "type": "IQueryable", "arguments": [ { "element": "order" } ] },
                      { "type": "IQueryable", "arguments": [ { "element": "order" } ] }
                    ] } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class Order
{
    public int Id { get; private set; }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository
{
    Task<Order?> FindAsync(int id, Func<IQueryable<Order>, IQueryable<Order>> queryOptions, CancellationToken cancellationToken = default);
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-repository-find", "outcome": "verified", "expected": "id: int, queryOptions: Func<IQueryable<Order>, IQueryable<Order>>", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs:5" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "count": 0 }
  ]
}
```

## generic-type-definition-arguments-contradicted

The shaper returns `IEnumerable<Order>`, where the model says `IQueryable<Order>`: contradicted, the finding showing the model's type with its arguments.

```json case
{ "phase": 1, "base": "generic-type-definition-arguments", "kinds": ["operation.parameters"], "traces": ["ESC-DOM-73"], "requirements": ["R1", "R11", "R42"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository
{
    Task<Order?> FindAsync(int id, Func<IQueryable<Order>, IEnumerable<Order>> queryOptions, CancellationToken cancellationToken = default);
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-repository-find", "outcome": "contradicted", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs:5" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "order-repository-find", "messageContains": "Func<IQueryable<Order>, IQueryable<Order>>" }
  ]
}
```

## repository-class-renames-parameters

The class implementing the repository's interface renames its parameter, as C# allows: `IOrderRepository.GetAsync(int orderId)` is implemented by `OrderRepository.GetAsync(int id)`. The diagram can hold one name, and both are true of the code, so the signature is verified at whichever declaration has the model's names, and the reading is that declaration's: here the interface's `orderId`.

```json case
{ "phase": 1, "kinds": ["operation.parameters"], "traces": ["ESC-DOM-73"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" } }
            ] },
          { "id": "order-repository", "type": "Repository", "name": "OrderRepository", "typeRef": { "element": "order" },
            "children": [
              { "id": "order-repository-get", "type": "Operation", "name": "GetAsync", "typeRef": { "element": "order" },
                "children": [
                  { "id": "order-repository-get-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class Order
{
    public int Id { get; private set; }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository
{
    Task<Order> GetAsync(int orderId);
}
```

```csharp file src/Ordering.Infrastructure/Repositories/OrderRepository.cs
using eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace eShop.Ordering.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    public Task<Order> GetAsync(int id) => Task.FromResult(new Order());
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-repository-get", "outcome": "verified", "actual": "orderId: int", "at": "src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs:5" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "count": 0 }
  ]
}
```

## repository-class-renames-parameters-model-has-class-names

The same code, with the model naming the parameter as the class does (`id`): verified at the class's declaration, and read as `id: int`, never as the interface's `orderId`, which the model doesn't have.

```json case
{ "phase": 1, "kinds": ["operation.parameters"], "traces": ["ESC-DOM-73"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "order", "type": "Class", "name": "Order",
            "children": [
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" } }
            ] },
          { "id": "order-repository", "type": "Repository", "name": "OrderRepository", "typeRef": { "element": "order" },
            "children": [
              { "id": "order-repository-get", "type": "Operation", "name": "GetAsync", "typeRef": { "element": "order" },
                "children": [
                  { "id": "order-repository-get-id", "type": "Parameter", "name": "id", "typeRef": { "type": "int" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/Order.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public class Order
{
    public int Id { get; private set; }
}
```

```csharp file src/Ordering.Domain/AggregatesModel/OrderAggregate/IOrderRepository.cs
namespace eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

public interface IOrderRepository
{
    Task<Order> GetAsync(int orderId);
}
```

```csharp file src/Ordering.Infrastructure/Repositories/OrderRepository.cs
using eShop.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace eShop.Ordering.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    public Task<Order> GetAsync(int id) => Task.FromResult(new Order());
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "order-repository-get", "outcome": "verified", "actual": "id: int", "at": "src/Ordering.Infrastructure/Repositories/OrderRepository.cs:7" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "count": 0 }
  ]
}
```

## services-endpoint

ClientA models each controller as a Service named as the class is, with one Operation per action; its house pack says a Service is the class of its name. The action `GetPrice(string expDate, string product)` has the modelled Parameters. A controller takes its dependencies through its constructor, so the action's parameters are all bound from the request. A minimal API handler's injected parameters (`[AsParameters]` holders, services, a `CancellationToken`) would be compared too: nothing in the language profile or conventions leaves them out.

```json case
{ "phase": 2, "kinds": ["operation.parameters"], "traces": ["ESC-SVC-26"], "requirements": ["R2", "R41", "R53"], "packs": ["intent.core", "intent.services", "house.acme"], "language": "csharp" }
```

```json pack
{
  "id": "house.acme",
  "version": "1.0.0",
  "engine": "^1.0.0",
  "requires": [{ "id": "intent.services", "version": "^1.0.0" }],
  "languages": ["csharp"],
  "designers": ["Services"],
  "conventions": {
    "Services": {
      "types": {
        "Service": { "typeKinds": ["class"], "locations": ["Service/**/Controllers/**"], "note": "Acme: each controller is a Service named as the class is" }
      }
    }
  }
}
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Acme.API",
        "elements": [
          { "id": "prices-controller", "type": "Service", "name": "PricesController",
            "children": [
              { "id": "prices-controller-get-price", "type": "Operation", "name": "GetPrice",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "Price/Get/{expDate}/{product}" } },
                "children": [
                  { "id": "prices-controller-get-price-exp-date", "type": "Parameter", "name": "expDate", "typeRef": { "type": "string" } },
                  { "id": "prices-controller-get-price-product", "type": "Parameter", "name": "product", "typeRef": { "type": "string" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Acme", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "Service/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file Service/AcmeService/Acme.API/Controllers/Pricing/PricesController.cs
using Microsoft.AspNetCore.Mvc;

namespace Acme.API.Controllers.Pricing
{
    [ApiController]
    [Route("v1/[controller]")]
    public class PricesController : ControllerBase
    {
        private readonly PricesProcess _pricesProcess;

        public PricesController(PricesProcess pricesProcess)
        {
            _pricesProcess = pricesProcess;
        }

        [HttpGet("Price/Get/{expDate}/{product}")]
        public IActionResult GetPrice(string expDate, string product)
        {
            var data = _pricesProcess.GetPrice(expDate, product);
            return Ok(data);
        }
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "prices-controller-get-price", "outcome": "verified" }
  ]
}
```

## action-from-services-parameter

An action may take a dependency the container supplies rather than its constructor: `[FromServices] IGetAccountUseCase useCase`. The request never sends it, so it is no part of the operation's signature, which the model states as `accountId` alone.

```json case
{ "phase": 2, "kinds": ["operation.parameters"], "requirements": ["R2", "R41", "R53"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Bank.Api",
        "elements": [
          { "id": "accounts-controller", "type": "Service", "name": "AccountsController",
            "stereotypes": { "Http Service Settings": { "Route": "api/accounts" } },
            "children": [
              { "id": "accounts-get", "type": "Operation", "name": "Get",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "{accountId}" } },
                "children": [
                  { "id": "accounts-get-account-id", "type": "Parameter", "name": "accountId", "typeRef": { "type": "guid" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Bank", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Bank.Api/Controllers/AccountsController.cs
using Microsoft.AspNetCore.Mvc;

namespace Bank.Api.Controllers;

public interface IGetAccountUseCase
{
    Task Execute(Guid accountId);
}

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController : ControllerBase
{
    [HttpGet("{accountId}")]
    public async Task<IActionResult> Get([FromServices] IGetAccountUseCase useCase, [FromRoute] Guid accountId)
    {
        await useCase.Execute(accountId);
        return Ok();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "accounts-get", "outcome": "verified" }
  ]
}
```

## services-endpoint-parameter-missing

The model adds a `month` Parameter that the action doesn't take: contradicted, `services.parameter.missing` in eShopCustom's terms.

```json case
{ "phase": 2, "base": "services-endpoint", "kinds": ["operation.parameters"], "traces": ["ESC-SVC-26"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.services", "house.acme"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Acme.API",
        "elements": [
          { "id": "prices-controller", "type": "Service", "name": "PricesController",
            "children": [
              { "id": "prices-controller-get-price", "type": "Operation", "name": "GetPrice",
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "Price/Get/{expDate}/{product}" } },
                "children": [
                  { "id": "prices-controller-get-price-exp-date", "type": "Parameter", "name": "expDate", "typeRef": { "type": "string" } },
                  { "id": "prices-controller-get-price-product", "type": "Parameter", "name": "product", "typeRef": { "type": "string" } },
                  { "id": "prices-controller-get-price-month", "type": "Parameter", "name": "month", "typeRef": { "type": "int" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Acme", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "Service/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "prices-controller-get-price", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "prices-controller-get-price" }
  ]
}
```

## grpc-rpc

A gRPC Service Operation's one Parameter is the rpc's request message (`services.grpc.operation.rpc`). The service's override also takes gRPC's `ServerCallContext`, which the C# language profile counts as injected, as it does a `CancellationToken`, so the override's parameters are the modelled `request`.

```json case
{ "phase": 2, "kinds": ["operation.parameters"], "traces": ["ESC-SVC-79"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Basket.API",
        "elements": [
          { "id": "get-basket-request", "type": "DTO", "name": "GetBasketRequest", "stereotypes": { "Proto Message": {} } },
          { "id": "update-basket-request", "type": "DTO", "name": "UpdateBasketRequest", "stereotypes": { "Proto Message": {} } },
          { "id": "customer-basket-response", "type": "DTO", "name": "CustomerBasketResponse", "stereotypes": { "Proto Message": {} } },
          { "id": "basket-service", "type": "Service", "name": "BasketService",
            "stereotypes": { "gRPC Service": { "Proto File": "Proto/basket.proto", "Proto Service": "Basket" } },
            "children": [
              { "id": "basket-service-get-basket", "type": "Operation", "name": "GetBasket", "typeRef": { "element": "customer-basket-response" },
                "children": [
                  { "id": "basket-service-get-basket-request", "type": "Parameter", "name": "request", "typeRef": { "element": "get-basket-request" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Basket.API/Grpc/BasketService.cs
namespace eShop.Basket.API.Grpc;

public class BasketService(IBasketRepository repository) : Basket.BasketBase
{
    public override async Task<CustomerBasketResponse> GetBasket(GetBasketRequest request, ServerCallContext context)
    {
        var data = await repository.GetBasketAsync(context.GetUserIdentity());
        return data is null ? new() : MapToCustomerBasketResponse(data);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "basket-service-get-basket", "outcome": "verified" }
  ]
}
```

## java-proxy-parameters

A Java spike storefront Proxy Operation's Parameters are its method's, by position, name and type. The house pack gives the spike's own Front End designer vocabulary; TypeScript names the method in camel case and writes the model's `guid` as `string`.

```json case
{ "phase": 4, "kinds": ["operation.parameters"], "traces": ["JAV-FE-10"], "requirements": ["R2", "R28", "R41"], "packs": ["intent.core", "house.storefront"], "language": "typescript" }
```

```json pack
{
  "id": "house.storefront",
  "version": "1.0.0",
  "engine": "^1.0.0",
  "languages": ["typescript"],
  "designers": ["Front End"],
  "vocabulary": {
    "Front End": {
      "entries": [
        { "kind": "type.exists", "for": { "element": "Proxy" }, "value": "self", "bindings": { "Name": "name" }, "own": ["Name"], "source": "the Proxy" },
        { "kind": "member.exists", "for": { "element": "Proxy Operation" }, "value": "self", "dependsOn": "parent:type.exists", "source": "the Proxy Operation" },
        { "kind": "operation.parameters", "for": { "element": "Proxy Operation" }, "dependsOn": "member.exists", "source": "the Proxy Operation's parameters" }
      ]
    }
  },
  "conventions": {
    "Front End": {
      "types": {
        "Proxy": { "name": "{Name|camel}", "typeKinds": ["object"], "states": ["method"], "note": "The storefront: a Proxy is the object of its methods" }
      }
    }
  }
}
```

```json model
{
  "designers": {
    "Front End": {
      "packages": [{
        "id": "storefront", "name": "Storefront",
        "elements": [
          { "id": "api", "type": "Proxy", "name": "Api",
            "children": [
              { "id": "api-add-address", "type": "Proxy Operation", "name": "AddAddress", "typeRef": { "type": "string" },
                "children": [
                  { "id": "api-add-address-customer-id", "type": "Parameter", "name": "customerId", "typeRef": { "type": "guid" } },
                  { "id": "api-add-address-line", "type": "Parameter", "name": "line", "typeRef": { "type": "string" } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Storefront", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/api/client.ts
async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
    const res = await fetch(path, { method, body: JSON.stringify(body) });
    return (await res.json()) as T;
}

export const api = {
    addAddress(customerId: string, line: string): Promise<string> {
        return request<string>('POST', `/api/customers/${encodeURIComponent(customerId)}/addresses`, { line });
    },
};
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "api-add-address", "outcome": "verified" }
  ]
}
```

## java-proxy-parameters-reordered

The method takes `line` before `customerId`: the Parameters are compared by position, so the order the model gives isn't the code's.

```json case
{ "phase": 4, "base": "java-proxy-parameters", "kinds": ["operation.parameters"], "traces": ["JAV-FE-10"], "requirements": ["R1", "R11"], "packs": ["intent.core", "house.storefront"], "language": "typescript" }
```

```typescript file src/api/client.ts
async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
    const res = await fetch(path, { method, body: JSON.stringify(body) });
    return (await res.json()) as T;
}

export const api = {
    addAddress(line: string, customerId: string): Promise<string> {
        return request<string>('POST', `/api/customers/${encodeURIComponent(customerId)}/addresses`, { line });
    },
};
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "api-add-address", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "api-add-address" }
  ]
}
```

## grpc-rpc-other-request

The override takes `UpdateBasketRequest`, another rpc's request message, so it isn't the modelled rpc's.

```json case
{ "phase": 2, "base": "grpc-rpc", "kinds": ["operation.parameters"], "traces": ["ESC-SVC-79"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```csharp file src/Basket.API/Grpc/BasketService.cs
namespace eShop.Basket.API.Grpc;

public class BasketService(IBasketRepository repository) : Basket.BasketBase
{
    public override async Task<CustomerBasketResponse> GetBasket(UpdateBasketRequest request, ServerCallContext context)
    {
        var data = await repository.GetBasketAsync(context.GetUserIdentity());
        return data is null ? new() : MapToCustomerBasketResponse(data);
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "basket-service-get-basket", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "basket-service-get-basket" }
  ]
}
```

## java-spring-form-parameters

A Spring MVC form handler (a Spring app's admin product controller): `@Valid @ModelAttribute("product") CreateProductCmd request` is the form object the action binds, one of the Operation's Parameters though it isn't the request body, and `BindingResult` and `Model` are what Spring injects. `@RequestParam @Nullable OrderStatus status` is optional: Spring doesn't require a parameter marked `@Nullable`.

```json case
{ "phase": 4, "kinds": ["operation.parameters", "parameter.nullable"], "requirements": ["R2", "R33", "R41"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "BookStore",
        "elements": [
          { "id": "create-product-cmd", "type": "Command", "name": "CreateProductCmd",
            "children": [
              { "id": "create-product-cmd-code", "type": "DTO-Field", "name": "code", "typeRef": { "type": "string" } }
            ] },
          { "id": "order-status", "type": "Enum", "name": "OrderStatus" },
          { "id": "admin-controller", "type": "Service", "name": "AdminProductWebController",
            "children": [
              { "id": "create-product", "type": "Operation", "name": "createProduct", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "admin/products" } },
                "children": [
                  { "id": "create-product-request", "type": "Parameter", "name": "request", "typeRef": { "element": "create-product-cmd" } }
                ] },
              { "id": "show-orders", "type": "Operation", "name": "showOrders", "typeRef": { "type": "string" },
                "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "admin/orders" } },
                "children": [
                  { "id": "show-orders-status", "type": "Parameter", "name": "status", "typeRef": { "element": "order-status", "nullable": true },
                    "stereotypes": { "Parameter Settings": { "Source": "From Query" } } }
                ] }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "BookStore", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/bookstore/catalog/CreateProductCmd.java
package com.bookstore.catalog;

public record CreateProductCmd(String code) {
}
```

```java file src/main/java/com/bookstore/orders/OrderStatus.java
package com.bookstore.orders;

public enum OrderStatus { NEW, DELIVERED }
```

```java file src/main/java/com/bookstore/web/AdminProductWebController.java
package com.bookstore.web;

import com.bookstore.catalog.CreateProductCmd;
import com.bookstore.orders.OrderStatus;
import jakarta.validation.Valid;
import org.jspecify.annotations.Nullable;
import org.springframework.stereotype.Controller;
import org.springframework.ui.Model;
import org.springframework.validation.BindingResult;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.ModelAttribute;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestParam;

@Controller
public class AdminProductWebController {
    @PostMapping("/admin/products")
    public String createProduct(@Valid @ModelAttribute("product") CreateProductCmd request, BindingResult bindingResult, Model model) {
        return "redirect:/admin/products";
    }

    @GetMapping("/admin/orders")
    public String showOrders(@RequestParam @Nullable OrderStatus status, Model model) {
        return "admin/orders";
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "create-product", "outcome": "verified", "actual": "request: CreateProductCmd" },
    { "kind": "operation.parameters", "element": "show-orders", "outcome": "verified", "actual": "status: OrderStatus" },
    { "kind": "parameter.nullable", "element": "show-orders-status", "outcome": "verified", "expected": "true", "actual": "true" }
  ]
}
```

## java-spring-form-parameters-contradicted

Planted drift: the form object is typed `UpdateProductCmd`, and `status` lost its `@Nullable`. The parameter's type is one finding, and the required `status` against the model's optional one another; the parameter list itself has the same names, so it is left to the type's finding.

```json case
{ "phase": 4, "base": "java-spring-form-parameters", "kinds": ["operation.parameters", "parameter.nullable", "parameter.type"], "requirements": ["R3", "R14"], "packs": ["intent.core", "intent.services", "intent.java", "intent.springmvc"], "language": "java" }
```

```java file src/main/java/com/bookstore/web/AdminProductWebController.java
package com.bookstore.web;

import com.bookstore.catalog.UpdateProductCmd;
import com.bookstore.orders.OrderStatus;
import jakarta.validation.Valid;
import org.springframework.stereotype.Controller;
import org.springframework.ui.Model;
import org.springframework.validation.BindingResult;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.ModelAttribute;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestParam;

@Controller
public class AdminProductWebController {
    @PostMapping("/admin/products")
    public String createProduct(@Valid @ModelAttribute("product") UpdateProductCmd request, BindingResult bindingResult, Model model) {
        return "redirect:/admin/products";
    }

    @GetMapping("/admin/orders")
    public String showOrders(@RequestParam OrderStatus status, Model model) {
        return "admin/orders";
    }
}
```

```java file src/main/java/com/bookstore/catalog/UpdateProductCmd.java
package com.bookstore.catalog;

public record UpdateProductCmd(String name) {
}
```

```json expect
{
  "claims": [
    { "kind": "parameter.type", "element": "create-product-request", "outcome": "contradicted", "actual": "UpdateProductCmd" },
    { "kind": "parameter.nullable", "element": "show-orders-status", "outcome": "contradicted", "expected": "true", "actual": "false" }
  ],
  "findings": [
    { "rule": "claim/parameter.type", "severity": "error", "subject": "create-product-request" },
    { "rule": "claim/parameter.nullable", "severity": "error", "subject": "show-orders-status" }
  ]
}
```

## domain-service-parameter-as-its-interface

`Product.CaptureCategoriesAsync` takes the Domain Service `CategoryService`, and the method takes it as `ICategoryService`, the interface the Domain Service's class implements: the designer has no element for the interface, so the Domain Service is how the model states it. Its `string` collection is an `IEnumerable<string>`, as the C# profile writes a collection.

```json case
{ "phase": 1, "kinds": ["operation.parameters"], "requirements": ["R2", "R43"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "category-service", "type": "Domain Service", "name": "CategoryService" },
          { "id": "product", "type": "Class", "name": "Product",
            "children": [
              { "id": "product-capture-categories", "type": "Operation", "name": "CaptureCategoriesAsync",
                "children": [
                  { "id": "product-capture-categories-names", "type": "Parameter", "name": "categoryNames", "typeRef": { "type": "string", "collection": true } },
                  { "id": "product-capture-categories-service", "type": "Parameter", "name": "categoryService", "typeRef": { "element": "category-service" } }
                ] }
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

```csharp file src/Shop.Domain/Services/ICategoryService.cs
namespace Shop.Domain.Services;

public interface ICategoryService
{
}
```

```csharp file src/Shop.Domain/Services/CategoryService.cs
namespace Shop.Domain.Services;

public class CategoryService : ICategoryService
{
}
```

```csharp file src/Shop.Domain/Entities/Product.cs
#nullable enable
using Shop.Domain.Services;

namespace Shop.Domain.Entities;

public class Product
{
    public async Task CaptureCategoriesAsync(IEnumerable<string> categoryNames, ICategoryService categoryService, CancellationToken cancellationToken = default)
    {
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "product-capture-categories", "outcome": "verified", "at": "src/Shop.Domain/Entities/Product.cs:8" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## domain-service-parameter-as-another-interface

The method takes `IPricingService`, an interface the Domain Service's class also implements but not its own: only the interface its language names for it (`ICategoryService`) is the Domain Service.

```json case
{ "phase": 1, "base": "domain-service-parameter-as-its-interface", "kinds": ["operation.parameters"], "requirements": ["R2", "R43"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Shop.Domain/Services/CategoryService.cs
namespace Shop.Domain.Services;

public interface IPricingService
{
}

public class CategoryService : ICategoryService, IPricingService
{
}
```

```csharp file src/Shop.Domain/Entities/Product.cs
using Shop.Domain.Services;

namespace Shop.Domain.Entities;

public class Product
{
    public async Task CaptureCategoriesAsync(IEnumerable<string> categoryNames, IPricingService categoryService, CancellationToken cancellationToken = default)
    {
    }
}
```

```json expect
{
  "claims": [
    { "kind": "operation.parameters", "element": "product-capture-categories", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/operation.parameters", "severity": "error", "subject": "product-capture-categories" }
  ]
}
```
