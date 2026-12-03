# security.roles

The `Secured` stereotype's Roles on an Operation (or inherited from its Service), against the roles the endpoint's authorization requires: `RequireAuthorization(new AuthorizeAttribute { Roles = ... })`, `RequireRole(...)` or `[Authorize(Roles = ...)]`. `security.roles` is `stated: whenSet` (decision 4) and compared as a set: the same roles in any order. It comes from Common.Drift's recipes alone, with no eShopCustom or Java check of its own ("conversion only"); eShopCustom's ESC-SVC-15 covers roles inside its `security` check, which these cases also show.

The fixtures adapt eShopCustom's `Ordering.API/Apis/OrdersApi.cs`.

## verified-in-any-order

The model's Roles are `Admin, Manager` and the endpoint requires `Manager,Admin`. As sets they are the same, and both sides' canonical text is sorted: `Admin, Manager`. The endpoint is secured too. Traces ESC-SVC-15 (its roles, including `new AuthorizeAttribute{Roles}`).

```json case
{ "phase": 4, "kinds": ["security.roles", "security"], "traces": ["ESC-SVC-15"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" }, "Secured": { "Roles": "Admin, Manager" } } }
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

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync).RequireAuthorization(new AuthorizeAttribute { Roles = "Manager,Admin" });

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "cancel-order", "outcome": "verified", "expected": "Admin, Manager", "actual": "Admin, Manager",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:9" },
    { "kind": "security", "element": "cancel-order", "outcome": "verified", "expected": "Secured", "actual": "Secured",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:9" }
  ]
}
```

## contradicted

The endpoint requires only `Admin`. A set with a role missing is a different set.

```json case
{ "phase": 4, "base": "verified-in-any-order", "kinds": ["security.roles"], "requirements": ["R1", "R10", "R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync).RequireAuthorization(new AuthorizeAttribute { Roles = "Admin" });

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "cancel-order", "outcome": "contradicted", "expected": "Admin, Manager", "actual": "Admin",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:9" }
  ],
  "findings": [
    { "rule": "claim/security.roles", "severity": "error", "subject": "cancel-order", "messageContains": "Manager" }
  ]
}
```

## contradicted-not-stated

The endpoint calls `RequireAuthorization()` with no roles. It is secured, as the model says, but it states no roles, so the modelled roles are contradicted with the code side "not stated" (decision 4).

```json case
{ "phase": 4, "base": "verified-in-any-order", "kinds": ["security.roles", "security"], "requirements": ["R4"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync).RequireAuthorization();

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "cancel-order", "outcome": "contradicted", "expected": "Admin, Manager", "actual": null, "fromSilence": false },
    { "kind": "security", "element": "cancel-order", "outcome": "verified", "expected": "Secured", "actual": "Secured" }
  ],
  "findings": [
    { "rule": "claim/security.roles", "severity": "error", "subject": "cancel-order", "messageContains": "doesn't state" }
  ]
}
```

## unreadable

The roles are a constant from another class. The rule can't read them as a set of roles, so the claim is can't verify, `unreadable`.

```json case
{ "phase": 4, "base": "verified-in-any-order", "kinds": ["security.roles"], "cases": ["engine/unreadable"], "requirements": ["R5"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Apis/OrdersApi.cs
namespace Ordering.API.Apis;

public static class OrdersApi
{
    public static RouteGroupBuilder MapOrdersApiV1(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/orders");

        api.MapPut("/cancel", CancelOrderAsync).RequireAuthorization(new AuthorizeAttribute { Roles = OrderRoles.Cancellers });

        return api;
    }

    public static async Task<Results<Ok, BadRequest<string>>> CancelOrderAsync(CancelOrderCommand command, [AsParameters] OrderServices services)
    {
        var commandResult = await services.Mediator.Send(command);
        return commandResult ? TypedResults.Ok() : TypedResults.BadRequest("Cancel order failed to process.");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "cancel-order", "outcome": "cantVerify", "reason": "unreadable",
      "at": "src/Ordering.API/Apis/OrdersApi.cs:9" }
  ],
  "findings": [
    { "rule": "claim/security.roles", "severity": "error", "subject": "cancel-order", "messageContains": "can't read" }
  ]
}
```

## not-claimed-when-unset

The Operation is `Secured` with no Roles, and the endpoint requires `Manager,Admin`. No roles claim exists, and nothing is reported for roles (principle 1); the endpoint's security is still checked.

```json case
{ "phase": 4, "base": "verified-in-any-order", "kinds": ["security.roles", "security"], "requirements": ["R4"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "orders-api", "type": "Service", "name": "OrdersApi",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "CancelOrderAsync",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "cancel" }, "Secured": {} } }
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
  "claims": [
    { "kind": "security.roles", "element": "cancel-order", "absent": true },
    { "kind": "security", "element": "cancel-order", "outcome": "verified", "expected": "Secured", "actual": "Secured" }
  ],
  "findings": [
    { "rule": "claim/security.roles", "count": 0 }
  ]
}
```

## custom-attribute-sets-roles

The controller is secured by the code's own `[StaffOnly]`, which derives from `AuthorizeAttribute` and sets its roles in its constructor, as ASP.NET Core reads them from the instance. The model's `Staff, Admin` are those roles.

```json case
{ "phase": 4, "kinds": ["security.roles"], "requirements": ["R2"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Ordering.API",
        "elements": [
          { "id": "orders-controller", "type": "Service", "name": "OrdersController",
            "stereotypes": { "Http Service Settings": { "Route": "api/orders" }, "Secured": { "Roles": "Staff, Admin" } },
            "children": [
              { "id": "cancel-order", "type": "Operation", "name": "Cancel",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "{orderId}/cancel" } },
                "children": [
                  { "id": "cancel-order-order-id", "type": "Parameter", "name": "orderId", "typeRef": { "type": "int" } }
                ] }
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

```csharp file src/Ordering.API/Security/StaffOnlyAttribute.cs
using Microsoft.AspNetCore.Authorization;

namespace Ordering.API.Security;

public class StaffOnlyAttribute : AuthorizeAttribute
{
    public StaffOnlyAttribute()
    {
        Roles = "Staff,Admin";
    }
}
```

```csharp file src/Ordering.API/Controllers/OrdersController.cs
using Microsoft.AspNetCore.Mvc;
using Ordering.API.Security;

namespace Ordering.API.Controllers;

[ApiController]
[Route("api/orders")]
[StaffOnly]
public class OrdersController : ControllerBase
{
    [HttpPut("{orderId}/cancel")]
    public IActionResult Cancel(int orderId)
    {
        return Ok();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "cancel-order", "outcome": "verified", "expected": "Admin, Staff", "at": "src/Ordering.API/Security/StaffOnlyAttribute.cs:7" }
  ]
}
```

## custom-attribute-sets-none

The code's own attribute derives from `AuthorizeAttribute` and runs its own checks, but sets no roles, so it requires none. The model's roles are contradicted, read as the code saying nothing, rather than can't verify.

```json case
{ "phase": 4, "base": "custom-attribute-sets-roles", "kinds": ["security.roles"], "requirements": ["R2", "R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Ordering.API/Security/StaffOnlyAttribute.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Ordering.API.Security;

public class StaffOnlyAttribute : AuthorizeAttribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // TokenData.Roles = ...
    }
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "cancel-order", "outcome": "contradicted", "expected": "Admin, Staff" }
  ],
  "findings": [
    { "rule": "claim/security.roles", "severity": "error", "subject": "cancel-order", "messageContains": "doesn't state" }
  ]
}
```

## security-roles-lookup-interpolated-constants

The Operation's `Secured` selects the Security Configuration's Roles, the lookup rather than the text Roles, and the action's `[Authorize]` writes them as an interpolated string of the code's own constants. The claim is the selected roles' names, and the code's roles are the string the constants make: `Admin,Product`.

```json case
{ "phase": 4, "kinds": ["security.roles", "security"], "requirements": ["R2", "R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Api",
        "elements": [
          { "id": "security-configuration", "type": "Security Configuration", "name": "Security Configuration",
            "children": [
              { "id": "admin-role", "type": "Role", "name": "Admin" },
              { "id": "product-role", "type": "Role", "name": "Product" }
            ] },
          { "id": "products-controller", "type": "Service", "name": "ProductsController",
            "stereotypes": { "Http Service Settings": { "Route": "api/products" } },
            "children": [
              { "id": "activate-product", "type": "Operation", "name": "ActivateProduct",
                "stereotypes": { "Http Settings": { "Verb": "PUT", "Route": "{id}/activate" }, "Secured": { "Security Roles": [{ "ref": "admin-role" }, { "ref": "product-role" }] } },
                "children": [
                  { "id": "activate-product-id", "type": "Parameter", "name": "id", "typeRef": { "type": "guid" } }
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

```csharp file src/Application/Security/Permissions.cs
namespace Shop.Application.Security;

public static class Permissions
{
    public const string RoleAdmin = "Admin";
    public const string RoleProduct = "Product";
}
```

```csharp file src/Api/Controllers/ProductsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Security;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    [HttpPut("{id}/activate")]
    [Authorize(Roles = $"{Permissions.RoleAdmin},{Permissions.RoleProduct}")]
    public IActionResult ActivateProduct(Guid id) => NoContent();
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "activate-product", "outcome": "verified", "expected": "Admin, Product", "actual": "Admin, Product",
      "at": "src/Api/Controllers/ProductsController.cs:12" },
    { "kind": "security", "element": "activate-product", "outcome": "verified", "expected": "Secured", "actual": "Secured" }
  ],
  "findings": [
    { "rule": "claim/security.roles", "count": 0 }
  ]
}
```

## security-roles-lookup-interpolated-constants-contradicted

The action's interpolated string makes only `Admin`: a role the model selects is missing.

```json case
{ "phase": 4, "base": "security-roles-lookup-interpolated-constants", "kinds": ["security.roles"], "requirements": ["R10", "R14"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Api/Controllers/ProductsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Security;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    [HttpPut("{id}/activate")]
    [Authorize(Roles = $"{Permissions.RoleAdmin}")]
    public IActionResult ActivateProduct(Guid id) => NoContent();
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "activate-product", "outcome": "contradicted", "expected": "Admin, Product", "actual": "Admin",
      "at": "src/Api/Controllers/ProductsController.cs:12" }
  ],
  "findings": [
    { "rule": "claim/security.roles", "severity": "error", "subject": "activate-product", "messageContains": "Product" }
  ]
}
```

## interpolated-string-with-a-hole-the-code-doesnt-give

One hole of the interpolated string names a value the in-scope code doesn't declare, so the roles are can't verify, `unreadable`, rather than read from the constants alone.

```json case
{ "phase": 4, "base": "security-roles-lookup-interpolated-constants", "kinds": ["security.roles"], "cases": ["engine/unreadable"], "requirements": ["R5"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Api/Controllers/ProductsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Security;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    [HttpPut("{id}/activate")]
    [Authorize(Roles = $"{Permissions.RoleAdmin},{RoleNames.Current}")]
    public IActionResult ActivateProduct(Guid id) => NoContent();
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "activate-product", "outcome": "cantVerify", "reason": "unreadable",
      "at": "src/Api/Controllers/ProductsController.cs:12" }
  ]
}
```

## constant-interpolated-from-constants

The roles are one constant, itself interpolated from two others. It stands for the string they make.

```json case
{ "phase": 4, "base": "security-roles-lookup-interpolated-constants", "kinds": ["security.roles"], "requirements": ["R10"], "packs": ["intent.core", "intent.services", "intent.aspnetcore"], "language": "csharp" }
```

```csharp file src/Application/Security/Permissions.cs
namespace Shop.Application.Security;

public static class Permissions
{
    public const string RoleAdmin = "Admin";
    public const string RoleProduct = "Product";
    public const string ProductManagers = $"{RoleAdmin},{RoleProduct}";
}
```

```csharp file src/Api/Controllers/ProductsController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Application.Security;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    [HttpPut("{id}/activate")]
    [Authorize(Roles = Permissions.ProductManagers)]
    public IActionResult ActivateProduct(Guid id) => NoContent();
}
```

```json expect
{
  "claims": [
    { "kind": "security.roles", "element": "activate-product", "outcome": "verified", "expected": "Admin, Product", "actual": "Admin, Product" }
  ]
}
```
