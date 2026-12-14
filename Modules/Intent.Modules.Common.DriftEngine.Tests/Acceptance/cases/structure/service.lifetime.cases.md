# service.lifetime

A Domain Service's `Service Registration Settings` Service Registration Scope (Intent.DomainServices), Transient, Scoped or Singleton, against the lifetime the code registers it with: Microsoft.Extensions.DependencyInjection's `AddScoped<ICategoryService, CategoryService>()` and its other forms (one type argument, a factory, `typeof` arguments, keyed, `TryAdd`, `ServiceDescriptor`), or an Autofac `RegisterType<T>()` chain. A registration of the class or of its interface is the service's. `service.lifetime` is `stated: whenSet`: the designer applies the stereotype to every Domain Service, and a scope left empty says nothing. The `ignoreCase` comparer compares the lifetimes' names.

## verified

`CategoryService` is Scoped in the model, and the code registers it with `AddScoped<ICategoryService, CategoryService>()`.

```json case
{ "phase": "later", "kinds": ["service.lifetime"], "requirements": ["R2"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain", "appliedByDesigner": ["Service Registration Settings"],
        "elements": [
          { "id": "category-service", "type": "Domain Service", "name": "CategoryService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Scoped" } } }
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

```csharp file src/Domain/Services/CategoryService.cs
namespace Shop.Domain.Services;

public interface ICategoryService
{
}

public class CategoryService : ICategoryService
{
}
```

```csharp file src/Domain/DependencyInjection.cs
using Microsoft.Extensions.DependencyInjection;
using Shop.Domain.Services;

namespace Shop.Domain;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        return services;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "category-service", "outcome": "verified", "expected": "Scoped", "actual": "Scoped", "at": "src/Domain/DependencyInjection.cs:10" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## contradicted

The code registers it Transient.

```json case
{ "phase": "later", "base": "verified", "kinds": ["service.lifetime"], "requirements": ["R2", "R8"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```csharp file src/Domain/DependencyInjection.cs
using Microsoft.Extensions.DependencyInjection;
using Shop.Domain.Services;

namespace Shop.Domain;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddTransient<ICategoryService, CategoryService>();
        return services;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "category-service", "outcome": "contradicted", "expected": "Scoped", "actual": "Transient", "at": "src/Domain/DependencyInjection.cs:10" }
  ],
  "findings": [
    { "rule": "claim/service.lifetime", "severity": "error", "subject": "category-service" }
  ]
}
```

## left-unset

The Service Registration Scope is empty, as the designer leaves it on every Domain Service: no claim, and no unread stereotype either.

```json case
{ "phase": "later", "base": "verified", "kinds": ["service.lifetime"], "cases": ["engine/noVocabulary"], "requirements": ["R2", "R6"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain", "appliedByDesigner": ["Service Registration Settings"],
        "elements": [
          { "id": "category-service", "type": "Domain Service", "name": "CategoryService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "" } } }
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

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "category-service", "absent": true }
  ],
  "findings": [
    { "rule": "engine/noVocabulary", "count": 0 }
  ]
}
```

## every-microsoft-form

Six Domain Services, each registered another way: a factory given its interface (`AddScoped<IAuditService>(sp => new AuditService())`), the class alone (`AddSingleton<ClockService>()`), `typeof` arguments, keyed, `TryAddEnumerable` of a `ServiceDescriptor`, and a `new ServiceDescriptor(...)` added with `Add`. Each is the lifetime the model gives it.

```json case
{ "phase": "later", "kinds": ["service.lifetime"], "requirements": ["R2"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain", "appliedByDesigner": ["Service Registration Settings"],
        "elements": [
          { "id": "audit-service", "type": "Domain Service", "name": "AuditService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Scoped" } } },
          { "id": "clock-service", "type": "Domain Service", "name": "ClockService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Singleton" } } },
          { "id": "pricing-service", "type": "Domain Service", "name": "PricingService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Transient" } } },
          { "id": "tax-service", "type": "Domain Service", "name": "TaxService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Singleton" } } },
          { "id": "stock-service", "type": "Domain Service", "name": "StockService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Scoped" } } },
          { "id": "invoice-service", "type": "Domain Service", "name": "InvoiceService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Transient" } } }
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

```csharp file src/Domain/Services/Services.cs
namespace Shop.Domain.Services;

public interface IAuditService { }
public class AuditService : IAuditService { }

public class ClockService { }

public interface IPricingService { }
public class PricingService : IPricingService { }

public interface ITaxService { }
public class TaxService : ITaxService { }

public interface IStockService { }
public class StockService : IStockService { }

public interface IInvoiceService { }
public class InvoiceService : IInvoiceService { }
```

```csharp file src/Domain/DependencyInjection.cs
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shop.Domain.Services;

namespace Shop.Domain;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddScoped<IAuditService>(sp => new AuditService());
        services.AddSingleton<ClockService>();
        services.AddTransient(typeof(IPricingService), typeof(PricingService));
        services.AddKeyedSingleton<ITaxService, TaxService>("default");
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStockService, StockService>());
        services.Add(new ServiceDescriptor(typeof(IInvoiceService), typeof(InvoiceService), ServiceLifetime.Transient));
        return services;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "audit-service", "outcome": "verified", "actual": "Scoped", "at": "src/Domain/DependencyInjection.cs:11" },
    { "kind": "service.lifetime", "element": "clock-service", "outcome": "verified", "actual": "Singleton", "at": "src/Domain/DependencyInjection.cs:12" },
    { "kind": "service.lifetime", "element": "pricing-service", "outcome": "verified", "actual": "Transient", "at": "src/Domain/DependencyInjection.cs:13" },
    { "kind": "service.lifetime", "element": "tax-service", "outcome": "verified", "actual": "Singleton", "at": "src/Domain/DependencyInjection.cs:14" },
    { "kind": "service.lifetime", "element": "stock-service", "outcome": "verified", "actual": "Scoped", "at": "src/Domain/DependencyInjection.cs:15" },
    { "kind": "service.lifetime", "element": "invoice-service", "outcome": "verified", "actual": "Transient", "at": "src/Domain/DependencyInjection.cs:16" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## registered-in-top-level-statements

`Program.cs` registers the service in its top-level statements.

```json case
{ "phase": "later", "base": "verified", "without": ["src/Domain/DependencyInjection.cs"], "kinds": ["service.lifetime"], "requirements": ["R2"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```csharp file src/Api/Program.cs
using Shop.Domain.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<ICategoryService, CategoryService>();
var app = builder.Build();
app.Run();
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "category-service", "outcome": "verified", "actual": "Scoped", "at": "src/Api/Program.cs:4" }
  ]
}
```

## autofac

Autofac registers `CategoryService` as its interface with `InstancePerLifetimeScope()`, Scoped; and `PricingService` with no lifetime, so as Autofac's default, Transient, which the model states.

```json case
{ "phase": "later", "kinds": ["service.lifetime"], "requirements": ["R2"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain", "appliedByDesigner": ["Service Registration Settings"],
        "elements": [
          { "id": "category-service", "type": "Domain Service", "name": "CategoryService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Scoped" } } },
          { "id": "pricing-service", "type": "Domain Service", "name": "PricingService",
            "stereotypes": { "Service Registration Settings": { "Service Registration Scope": "Transient" } } }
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

```csharp file src/Domain/Services/Services.cs
namespace Shop.Domain.Services;

public interface ICategoryService { }
public class CategoryService : ICategoryService { }

public interface IPricingService { }
public class PricingService : IPricingService { }
```

```csharp file src/Domain/DomainModule.cs
using Autofac;
using Shop.Domain.Services;

namespace Shop.Domain;

public class DomainModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<CategoryService>().As<ICategoryService>().InstancePerLifetimeScope();
        builder.RegisterType<PricingService>().As<IPricingService>();
    }
}
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "category-service", "outcome": "verified", "actual": "Scoped", "at": "src/Domain/DomainModule.cs:10" },
    { "kind": "service.lifetime", "element": "pricing-service", "outcome": "verified", "actual": "Transient", "fromSilence": true, "at": "src/Domain/DomainModule.cs:11" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## not-registered

The code registers another service but not `CategoryService`, nor its interface: the model states a lifetime for a service the container doesn't provide.

```json case
{ "phase": "later", "base": "verified", "kinds": ["service.lifetime"], "requirements": ["R2", "R8"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```csharp file src/Domain/DependencyInjection.cs
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Domain;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddScoped<IClock, SystemClock>();
        return services;
    }
}

public interface IClock { }
public class SystemClock : IClock { }
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "category-service", "outcome": "contradicted", "expected": "Scoped", "actual": "none" }
  ],
  "findings": [
    { "rule": "claim/service.lifetime", "severity": "error", "subject": "category-service", "messageContains": "isn't registered with the container" }
  ]
}
```

## registered-by-scanning

The code registers its services by scanning an assembly with Scrutor, which names none of them, so `CategoryService`'s lifetime can't be read.

```json case
{ "phase": "later", "base": "verified", "kinds": ["service.lifetime"], "cases": ["engine/unresolved"], "requirements": ["R2", "R5"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```csharp file src/Domain/DependencyInjection.cs
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Domain;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.Scan(scan => scan.FromAssemblyOf<DependencyInjection>().AddClasses().AsImplementedInterfaces().WithScopedLifetime());
        return services;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "category-service", "outcome": "cantVerify", "reason": "unresolved" }
  ]
}
```

## registered-with-several-lifetimes

The code registers `CategoryService` as its interface, Scoped, and as itself, Singleton: two lifetimes, where the model states one.

```json case
{ "phase": "later", "base": "verified", "kinds": ["service.lifetime"], "requirements": ["R2", "R8"], "packs": ["intent.core", "intent.domain", "intent.dependencyinjection"], "language": "csharp" }
```

```csharp file src/Domain/DependencyInjection.cs
using Microsoft.Extensions.DependencyInjection;
using Shop.Domain.Services;

namespace Shop.Domain;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddSingleton<CategoryService>();
        return services;
    }
}
```

```json expect
{
  "claims": [
    { "kind": "service.lifetime", "element": "category-service", "outcome": "contradicted", "expected": "Scoped", "actual": "Scoped, Singleton" }
  ],
  "findings": [
    { "rule": "claim/service.lifetime", "severity": "error", "subject": "category-service", "messageContains": "registered with several lifetimes" }
  ]
}
```
