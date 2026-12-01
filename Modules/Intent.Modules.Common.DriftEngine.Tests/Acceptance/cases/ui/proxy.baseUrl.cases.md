# proxy.baseUrl

The Base URL stereotype's Url on a Proxy, against the address its requests start with. `proxy.baseUrl` is `stated: whenSet`. A TypeScript proxy's is read from its requests' URLs and its client instance (`component.kind` cases); a C# proxy's from its client's registration with the container.

## csharp-client-registrations

From eShop's WebApp: the typed `HttpClient` of `CatalogService` and the generated gRPC client `BasketService` is given are registered with their addresses, written as target-typed `new("...")` Uris: `AddHttpClient<CatalogService>(o => o.BaseAddress = new("https+http://catalog-api"))` and `AddGrpcClient<Basket.BasketClient>(o => o.Address = new("http://basket-api"))`. `OrderingService`'s client takes its address in a `ConfigureHttpClient` chained on the registration. A registration in a composition root the scope reads as Context counts.

```json case
{ "phase": "later", "kinds": ["proxy.baseUrl"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "webapp", "name": "WebApp", "type": "User Interface Package",
        "elements": [
          { "id": "catalog", "type": "Proxy", "name": "CatalogService", "stereotypes": { "Base URL": { "Url": "https+http://catalog-api" } } },
          { "id": "basket", "type": "Proxy", "name": "BasketService", "stereotypes": { "Base URL": { "Url": "http://basket-api" } } },
          { "id": "ordering", "type": "Proxy", "name": "OrderingService", "stereotypes": { "Base URL": { "Url": "https+http://ordering-api" } } }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [
          { "Glob": "src/WebApp/Services/**", "Scope": "In" },
          { "Glob": "src/WebApp/Extensions/**", "Scope": "Context", "Reason": "The composition root" }
        ] } } }]
    }
  }
}
```

```csharp file src/WebApp/Services/CatalogService.cs
namespace eShop.WebApp.Services;

public class CatalogService(HttpClient httpClient)
{
    public Task<string> GetCatalogItems() => httpClient.GetStringAsync("api/catalog/items");
}
```

```csharp file src/WebApp/Services/BasketService.cs
using eShop.Basket.API.Grpc;

namespace eShop.WebApp.Services;

public class BasketService(Basket.BasketClient basketClient)
{
    public async Task DeleteBasketAsync() => await basketClient.DeleteBasketAsync(new DeleteBasketRequest());
}
```

```csharp file src/WebApp/Services/OrderingService.cs
namespace eShop.WebApp.Services;

public class OrderingService(HttpClient httpClient)
{
    public Task<string> GetOrders() => httpClient.GetStringAsync("api/orders");
}
```

```csharp file src/WebApp/Extensions/Extensions.cs
using eShop.Basket.API.Grpc;
using eShop.WebApp.Services;

namespace eShop.WebApp.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddGrpcClient<Basket.BasketClient>(o => o.Address = new("http://basket-api"));

        builder.Services.AddHttpClient<CatalogService>(o => o.BaseAddress = new("https+http://catalog-api"));

        builder.Services.AddHttpClient<OrderingService>()
            .ConfigureHttpClient(client => client.BaseAddress = new Uri("https+http://ordering-api"));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "proxy.baseUrl", "element": "catalog", "outcome": "verified", "actual": "https+http://catalog-api", "at": "src/WebApp/Extensions/Extensions.cs:12" },
    { "kind": "proxy.baseUrl", "element": "basket", "outcome": "verified", "actual": "http://basket-api", "at": "src/WebApp/Extensions/Extensions.cs:10" },
    { "kind": "proxy.baseUrl", "element": "ordering", "outcome": "verified", "actual": "https+http://ordering-api", "at": "src/WebApp/Extensions/Extensions.cs:15" }
  ]
}
```

## csharp-client-registrations-contradicted

A planted drift: the catalog client is registered with another service's address. One finding; the others hold.

```json case
{ "phase": "later", "base": "csharp-client-registrations", "kinds": ["proxy.baseUrl"], "requirements": ["R3", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```csharp file src/WebApp/Extensions/Extensions.cs
using eShop.Basket.API.Grpc;
using eShop.WebApp.Services;

namespace eShop.WebApp.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddGrpcClient<Basket.BasketClient>(o => o.Address = new("http://basket-api"));

        builder.Services.AddHttpClient<CatalogService>(o => o.BaseAddress = new("https+http://catalog"));

        builder.Services.AddHttpClient<OrderingService>()
            .ConfigureHttpClient(client => client.BaseAddress = new Uri("https+http://ordering-api"));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "proxy.baseUrl", "element": "catalog", "outcome": "contradicted", "expected": "https+http://catalog-api", "actual": "https+http://catalog" },
    { "kind": "proxy.baseUrl", "element": "basket", "outcome": "verified" },
    { "kind": "proxy.baseUrl", "element": "ordering", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/proxy.baseUrl", "severity": "error", "subject": "catalog" }
  ]
}
```

## csharp-address-from-configuration

An address the registration reads from configuration (`new Uri(builder.Configuration["CatalogUrl"]!)`) is computed: can't verify, unreadable.

```json case
{ "phase": "later", "base": "csharp-client-registrations", "kinds": ["proxy.baseUrl"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```csharp file src/WebApp/Extensions/Extensions.cs
using eShop.Basket.API.Grpc;
using eShop.WebApp.Services;

namespace eShop.WebApp.Extensions;

public static class Extensions
{
    public static void AddApplicationServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddGrpcClient<Basket.BasketClient>(o => o.Address = new("http://basket-api"));

        builder.Services.AddHttpClient<CatalogService>(o => o.BaseAddress = new Uri(builder.Configuration["CatalogUrl"]!));

        builder.Services.AddHttpClient<OrderingService>()
            .ConfigureHttpClient(client => client.BaseAddress = new Uri("https+http://ordering-api"));
    }
}
```

```json expect
{
  "claims": [
    { "kind": "proxy.baseUrl", "element": "catalog", "outcome": "cantVerify", "reason": "unreadable" }
  ]
}
```
