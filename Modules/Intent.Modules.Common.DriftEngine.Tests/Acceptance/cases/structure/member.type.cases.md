# member.type

A modelled attribute, DTO field, Domain Event property, component property, event emitter, Model Definition property or Proto Message field has the type its type reference states. The `type` comparer maps the model's type through the language profile's `types` and `collections`, then compares it with the member's type ref (rules.md, Language profiles): model `guid` is C# `Guid` and Java `UUID`, and model `OrderItem[]` is any collection form the profile lists. A model type that is a modelled element matches the code type that element is located as. Nullability isn't part of it: `expected` shows the model's type with its `?`, but a nullability-only difference is `member.nullable`'s one finding, never a second from `member.type` (claim-catalog.md, Notes on kinds). It is a `stated: always` kind; a member the code lacks blocks its type claim (R5).

## verified

Each attribute's type maps through the C# profile: `guid` to `Guid`, `decimal` to `decimal`, and a collection of `string` to `List<string>`. `BuyerId`'s `Guid?` matches its nullable `guid` on the type alone; that both sides are nullable is `member.nullable`'s claim.

```json case
{ "phase": 1, "kinds": ["member.type"], "traces": ["ESC-DOM-34"], "requirements": ["R2", "R10", "R41", "R42"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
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
              { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" } },
              { "id": "order-buyer-id", "type": "Attribute", "name": "BuyerId", "typeRef": { "type": "guid", "nullable": true } },
              { "id": "order-total", "type": "Attribute", "name": "Total", "typeRef": { "type": "decimal" } },
              { "id": "order-tags", "type": "Attribute", "name": "Tags", "typeRef": { "type": "string", "collection": true } }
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

```xml file src/Domain/Shop.Domain.csproj
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public class Order
{
    public Guid Id { get; private set; }

    public Guid? BuyerId { get; private set; }

    public decimal Total { get; private set; }

    public List<string> Tags { get; private set; } = [];
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-id", "outcome": "verified", "expected": "guid", "actual": "Guid", "at": "src/Domain/Order.cs:5" },
    { "kind": "member.type", "element": "order-buyer-id", "outcome": "verified", "expected": "guid?", "actual": "Guid?", "at": "src/Domain/Order.cs:7" },
    { "kind": "member.type", "element": "order-total", "outcome": "verified", "expected": "decimal", "actual": "decimal", "at": "src/Domain/Order.cs:9" },
    { "kind": "member.type", "element": "order-tags", "outcome": "verified", "expected": "string[]", "actual": "List<string>", "at": "src/Domain/Order.cs:11" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 }
  ]
}
```

## contradicted

`Total` is a `double` in the code. `double` isn't one of the C# profile's names for `decimal`, so the claim is contradicted, and the finding shows both sides (R14).

```json case
{ "phase": 1, "base": "verified", "kinds": ["member.type"], "traces": ["ESC-DOM-34"], "requirements": ["R1", "R11", "R14"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public class Order
{
    public Guid Id { get; private set; }

    public Guid? BuyerId { get; private set; }

    public double Total { get; private set; }

    public List<string> Tags { get; private set; } = [];
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-total", "outcome": "contradicted", "expected": "decimal", "actual": "double", "at": "src/Domain/Order.cs:9" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "order-total", "messageContains": "code `double`" }
  ]
}
```

## contradicted-collection

The model says `Tags` is a collection of `string`; the code has one `string`. The collection flag is part of the type, so the claim is contradicted.

```json case
{ "phase": 1, "base": "verified", "kinds": ["member.type"], "traces": ["ESC-DOM-34"], "requirements": ["R1", "R42"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public class Order
{
    public Guid Id { get; private set; }

    public Guid? BuyerId { get; private set; }

    public decimal Total { get; private set; }

    public string Tags { get; private set; } = "";
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-tags", "outcome": "contradicted", "expected": "string[]", "actual": "string", "at": "src/Domain/Order.cs:11" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "order-tags" }
  ]
}
```

## blocked

`Order` has no `Total`. Its `member.exists` claim is contradicted, and its type claim waits on that one: can't verify, `blocked`. A blocked claim has no finding of its own; only the member's finding is reported (R5).

```json case
{ "phase": 1, "base": "verified", "kinds": ["member.type", "member.exists"], "cases": ["engine/blocked"], "requirements": ["R1", "R5", "R8"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Domain/Order.cs
namespace Shop.Domain;

public class Order
{
    public Guid Id { get; private set; }

    public Guid? BuyerId { get; private set; }

    public List<string> Tags { get; private set; } = [];
}
```

```json expect
{
  "claims": [
    { "kind": "member.exists", "element": "order-total", "outcome": "contradicted" },
    { "kind": "member.type", "element": "order-total", "outcome": "cantVerify", "reason": "blocked", "blockedBy": "member.exists" }
  ],
  "findings": [
    { "rule": "claim/member.exists", "severity": "error", "subject": "order-total" },
    { "rule": "claim/member.type", "count": 0, "note": "A blocked claim has no finding of its own" }
  ]
}
```

## shadow-foreign-key

`BuyerId` has no property on `Order`; EF Core maps it as a shadow property. With the EF Core pack, the attribute's type is the shadow property's type argument: `Property<int?>("BuyerId")` states a nullable `int`.

```json case
{ "phase": 4, "kinds": ["member.type"], "traces": ["ESC-DOM-37"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain", "intent.efcore"], "language": "csharp" }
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
              { "id": "order-buyer-id", "type": "Attribute", "name": "BuyerId", "typeRef": { "type": "int", "nullable": true },
                "stereotypes": { "Foreign Key": { "Association": "order-buyer" } } }
            ] },
          { "id": "buyer", "type": "Class", "name": "Buyer",
            "children": [
              { "id": "buyer-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" }, "stereotypes": { "Primary Key": {} } }
            ] }
        ]
      }],
      "associations": [
        { "id": "order-buyer", "type": "Association",
          "source": { "element": "order", "multiplicity": "*", "navigable": false },
          "target": { "element": "buyer", "name": "Buyer", "multiplicity": "0..1", "navigable": true } }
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
    public Buyer? Buyer { get; private set; }
}
```

```csharp file src/Domain/Buyer.cs
namespace Shop.Domain;

public class Buyer
{
    public int Id { get; private set; }
}
```

```csharp file src/Infrastructure/Persistence/OrderConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain;

namespace Shop.Infrastructure.Persistence;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property<int?>("BuyerId");

        builder.HasOne(o => o.Buyer)
            .WithMany()
            .HasForeignKey("BuyerId");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-buyer-id", "outcome": "verified", "expected": "int?", "actual": "int?", "at": "src/Infrastructure/Persistence/OrderConfiguration.cs:11" }
  ]
}
```

## shadow-foreign-key-contradicted

The shadow property is `Property<long?>`, and `long` isn't one of the C# profile's names for `int`: contradicted.

```json case
{ "phase": 4, "base": "shadow-foreign-key", "kinds": ["member.type"], "traces": ["ESC-DOM-37"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.domain", "intent.efcore"], "language": "csharp" }
```

```csharp file src/Infrastructure/Persistence/OrderConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain;

namespace Shop.Infrastructure.Persistence;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property<long?>("BuyerId");

        builder.HasOne(o => o.Buyer)
            .WithMany()
            .HasForeignKey("BuyerId");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-buyer-id", "outcome": "contradicted", "expected": "int?", "actual": "long?", "at": "src/Infrastructure/Persistence/OrderConfiguration.cs:11" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "order-buyer-id" }
  ]
}
```

## shadow-foreign-key-nullability

The shadow property is `Property<int>`, a non-nullable `int`, while the model's `BuyerId` is nullable. The type is still `int`, so `member.type` is verified; the nullability is `member.nullable`'s, and it is the one finding.

```json case
{ "phase": 4, "base": "shadow-foreign-key", "kinds": ["member.type", "member.nullable"], "traces": ["ESC-DOM-37"], "requirements": ["R1", "R11", "R42"], "packs": ["intent.core", "intent.domain", "intent.efcore"], "language": "csharp" }
```

```csharp file src/Infrastructure/Persistence/OrderConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain;

namespace Shop.Infrastructure.Persistence;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.Property<int>("BuyerId");

        builder.HasOne(o => o.Buyer)
            .WithMany()
            .HasForeignKey("BuyerId");
    }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-buyer-id", "outcome": "verified", "expected": "int?", "actual": "int", "at": "src/Infrastructure/Persistence/OrderConfiguration.cs:11" },
    { "kind": "member.nullable", "element": "order-buyer-id", "outcome": "contradicted", "expected": "true", "actual": "false", "at": "src/Infrastructure/Persistence/OrderConfiguration.cs:11" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 },
    { "rule": "claim/member.nullable", "severity": "error", "subject": "order-buyer-id" }
  ]
}
```

## services-dto

A Services DTO's fields are the record's positional parameters. `Date` is `DateTime` for model `datetime`, and `OrderItems` is a `List<OrderItemDto>` for a collection of the `OrderItemDto` DTO.

```json case
{ "phase": 1, "kinds": ["member.type"], "traces": ["ESC-SVC-46"], "requirements": ["R2", "R41", "R42"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "order-item-dto", "type": "DTO", "name": "OrderItemDto",
            "children": [
              { "id": "order-item-dto-product-name", "type": "DTO-Field", "name": "ProductName", "typeRef": { "type": "string" } }
            ] },
          { "id": "order-dto", "type": "DTO", "name": "OrderDto",
            "children": [
              { "id": "order-dto-order-number", "type": "DTO-Field", "name": "OrderNumber", "typeRef": { "type": "int" } },
              { "id": "order-dto-date", "type": "DTO-Field", "name": "Date", "typeRef": { "type": "datetime" } },
              { "id": "order-dto-order-items", "type": "DTO-Field", "name": "OrderItems", "typeRef": { "element": "order-item-dto", "collection": true } }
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

```xml file src/Application/Shop.Application.csproj
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

```csharp file src/Application/Orders/OrderItemDto.cs
namespace Shop.Application.Orders;

public record OrderItemDto(string ProductName);
```

```csharp file src/Application/Orders/OrderDto.cs
namespace Shop.Application.Orders;

public record OrderDto(int OrderNumber, DateTime Date, List<OrderItemDto> OrderItems);
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-dto-date", "outcome": "verified", "expected": "datetime", "actual": "DateTime", "at": "src/Application/Orders/OrderDto.cs:3" },
    { "kind": "member.type", "element": "order-dto-order-items", "outcome": "verified", "expected": "OrderItemDto[]", "actual": "List<OrderItemDto>", "at": "src/Application/Orders/OrderDto.cs:3" }
  ]
}
```

## services-dto-contradicted

The record's `Date` is a `string`: the DTO-Field's type is contradicted, `*.field.type` in eShopCustom's terms.

```json case
{ "phase": 1, "base": "services-dto", "kinds": ["member.type"], "traces": ["ESC-SVC-46"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```csharp file src/Application/Orders/OrderDto.cs
namespace Shop.Application.Orders;

public record OrderDto(int OrderNumber, string Date, List<OrderItemDto> OrderItems);
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-dto-date", "outcome": "contradicted", "expected": "datetime", "actual": "string", "at": "src/Application/Orders/OrderDto.cs:3" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "order-dto-date" }
  ]
}
```

## tuple-is-a-value-tuple

A tuple is `System.ValueTuple` of its items, as the compiler makes it. `Totals` is modelled as a `ValueTuple<string, int>`, and the code writes it `(string Name, int Count)`: the same type. `Range` is modelled `ValueTuple<int, int>` and written `(int From, string To)`, so its second item differs. An adopted solution's members typed `ValueTuple` never matched their tuples.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2", "R41", "R42"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "summary-dto", "type": "DTO", "name": "SummaryDto",
            "children": [
              { "id": "summary-dto-totals", "type": "DTO-Field", "name": "Totals", "typeRef": { "type": "ValueTuple", "arguments": [ { "type": "string" }, { "type": "int" } ] } },
              { "id": "summary-dto-range", "type": "DTO-Field", "name": "Range", "typeRef": { "type": "ValueTuple", "arguments": [ { "type": "int" }, { "type": "int" } ] } }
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

```csharp file src/Application/Summaries/SummaryDto.cs
namespace Shop.Application.Summaries;

public class SummaryDto
{
    public (string Name, int Count) Totals { get; set; }

    public (int From, string To) Range { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "summary-dto-totals", "outcome": "verified", "actual": "(string Name, int Count)", "at": "src/Application/Summaries/SummaryDto.cs:5" },
    { "kind": "member.type", "element": "summary-dto-range", "outcome": "contradicted", "actual": "(int From, string To)", "at": "src/Application/Summaries/SummaryDto.cs:7" }
  ]
}
```

## library-type-named-with-its-namespace

A DTO's fields are typed with a library's `WebsiteClient`, which the model holds as a Type-Definition named with its namespace, `Acme.Client.Service.Models.WebsiteClient`. The code writes it qualified in one field and by its own name in the other; both are the element's type. A client model types its REST client's responses this way.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Crm.Services",
        "elements": [
          { "id": "website-client", "type": "Type-Definition", "name": "Acme.Client.Service.Models.WebsiteClient" },
          { "id": "list-response", "type": "DTO", "name": "ClientListResponse",
            "children": [
              { "id": "list-response-clients", "type": "DTO-Field", "name": "clients", "typeRef": { "element": "website-client", "collection": true } }
            ] },
          { "id": "response", "type": "DTO", "name": "ClientResponse",
            "children": [
              { "id": "response-client", "type": "DTO-Field", "name": "client", "typeRef": { "element": "website-client" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Crm", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Crm/RestClients/ClientModels.cs
using Acme.Client.Service.Models;

namespace Crm.RestClients;

public class ClientListResponse
{
    public Acme.Client.Service.Models.WebsiteClient[] clients { get; set; }
}

public class ClientResponse
{
    public WebsiteClient client { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "list-response-clients", "outcome": "verified", "at": "src/Crm/RestClients/ClientModels.cs:7" },
    { "kind": "member.type", "element": "response-client", "outcome": "verified", "at": "src/Crm/RestClients/ClientModels.cs:12" }
  ]
}
```

## binary-is-a-byte-array

The C# profile writes the model's `binary` as `byte[]`, which is also an array's form. A field of type `binary` isn't a collection, so `byte[]` matches it as written, before the array is read as a collection of `byte`. ClientA's first Software Factory run reported a file upload's `byte[]` as contradicting `binary`.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Shop.Services",
        "elements": [
          { "id": "upload-dto", "type": "DTO", "name": "UploadDto",
            "children": [
              { "id": "upload-dto-file-data", "type": "DTO-Field", "name": "FileData", "typeRef": { "type": "binary" } },
              { "id": "upload-dto-chunks", "type": "DTO-Field", "name": "Chunks", "typeRef": { "type": "byte", "collection": true } }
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

```csharp file src/Application/Uploads/UploadDto.cs
namespace Shop.Application.Uploads;

public class UploadDto
{
    public byte[] FileData { get; set; }
    public byte[] Chunks { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "upload-dto-file-data", "outcome": "verified", "expected": "binary", "actual": "byte[]", "at": "src/Application/Uploads/UploadDto.cs:5" },
    { "kind": "member.type", "element": "upload-dto-chunks", "outcome": "verified", "expected": "byte[]", "actual": "byte[]", "at": "src/Application/Uploads/UploadDto.cs:6" }
  ]
}
```

## component-members

A Component's Property is a `[Parameter]` property and its Event Emitter a `[Parameter] EventCallback<T>`. The component's project turns nullable reference types on, so `string?` states a nullable `string`. An Event Emitter's type is the `T` of `EventCallback<T>`, so `EventCallback<int?>` is a nullable `int`.

```json case
{ "phase": 6, "kinds": ["member.type"], "traces": ["ESC-FE-17", "ESC-FE-23"], "requirements": ["R2", "R41", "R42"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop.WebAppComponents",
        "elements": [
          { "id": "catalog-search", "type": "Component", "name": "CatalogSearch",
            "children": [
              { "id": "catalog-search-search-text", "type": "Property", "name": "SearchText", "typeRef": { "type": "string", "nullable": true } },
              { "id": "catalog-search-brand-ids", "type": "Property", "name": "BrandIds", "typeRef": { "type": "int", "collection": true } },
              { "id": "catalog-search-brand-changed", "type": "Event Emitter", "name": "BrandChanged", "typeRef": { "type": "int", "nullable": true } }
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

```xml file src/WebAppComponents/WebAppComponents.csproj
<Project Sdk="Microsoft.NET.Sdk.Razor">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

```razor file src/WebAppComponents/Catalog/CatalogSearch.razor
<input @bind="searchText" placeholder="Search the catalog" />

@code {
    string? searchText;

    [Parameter] public string? SearchText { get; set; }

    [Parameter] public IEnumerable<int> BrandIds { get; set; } = [];

    [Parameter] public EventCallback<int?> BrandChanged { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "catalog-search-search-text", "outcome": "verified", "expected": "string?", "actual": "string?", "at": "src/WebAppComponents/Catalog/CatalogSearch.razor:6" },
    { "kind": "member.type", "element": "catalog-search-brand-ids", "outcome": "verified", "expected": "int[]", "actual": "IEnumerable<int>", "at": "src/WebAppComponents/Catalog/CatalogSearch.razor:8" },
    { "kind": "member.type", "element": "catalog-search-brand-changed", "outcome": "verified", "expected": "int?", "at": "src/WebAppComponents/Catalog/CatalogSearch.razor:10" }
  ]
}
```

## component-property-contradicted

`BrandIds` is a collection of `string`, against the model's collection of `int`: contradicted, `property.type` in eShopCustom's terms. `SearchText` is now a non-nullable `string` against the model's nullable one, and its type claim is still verified: nullability isn't part of `member.type`.

```json case
{ "phase": 6, "base": "component-members", "kinds": ["member.type"], "traces": ["ESC-FE-17"], "requirements": ["R1", "R42"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```razor file src/WebAppComponents/Catalog/CatalogSearch.razor
<input @bind="searchText" placeholder="Search the catalog" />

@code {
    string? searchText;

    [Parameter] public string SearchText { get; set; } = "";

    [Parameter] public IEnumerable<string> BrandIds { get; set; } = [];

    [Parameter] public EventCallback<int?> BrandChanged { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "catalog-search-search-text", "outcome": "verified", "expected": "string?", "actual": "string", "at": "src/WebAppComponents/Catalog/CatalogSearch.razor:6" },
    { "kind": "member.type", "element": "catalog-search-brand-ids", "outcome": "contradicted", "expected": "int[]", "actual": "IEnumerable<string>", "at": "src/WebAppComponents/Catalog/CatalogSearch.razor:8" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "catalog-search-brand-ids" },
    { "rule": "claim/member.type", "subject": "catalog-search-search-text", "count": 0 }
  ]
}
```

## model-definition

A Model Definition's Properties are the record's positional parameters: `decimal` for `Price`, and `string?` for the nullable `PictureUrl`.

```json case
{ "phase": 6, "kinds": ["member.type"], "traces": ["ESC-FE-43"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop.WebAppComponents",
        "elements": [
          { "id": "catalog-item", "type": "Model Definition", "name": "CatalogItem",
            "children": [
              { "id": "catalog-item-id", "type": "Property", "name": "Id", "typeRef": { "type": "int" } },
              { "id": "catalog-item-price", "type": "Property", "name": "Price", "typeRef": { "type": "decimal" } },
              { "id": "catalog-item-picture-url", "type": "Property", "name": "PictureUrl", "typeRef": { "type": "string", "nullable": true } }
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

```xml file src/WebAppComponents/WebAppComponents.csproj
<Project Sdk="Microsoft.NET.Sdk.Razor">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

```csharp file src/WebAppComponents/Catalog/CatalogItem.cs
namespace Shop.WebAppComponents.Catalog;

public record CatalogItem(int Id, decimal Price, string? PictureUrl);
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "catalog-item-price", "outcome": "verified", "expected": "decimal", "actual": "decimal", "at": "src/WebAppComponents/Catalog/CatalogItem.cs:3" },
    { "kind": "member.type", "element": "catalog-item-picture-url", "outcome": "verified", "expected": "string?", "actual": "string?", "at": "src/WebAppComponents/Catalog/CatalogItem.cs:3" }
  ]
}
```

## java-field-type

The same claim over Java fields, through the Java profile: `guid` is `UUID`, `decimal` is `BigDecimal`, a collection of `StockMovement` is a `List<StockMovement>`, and `datetime` is `LocalDateTime`. `DiscontinuedOn` is nullable in the model; `member.type` compares only the type and collection, and whether the unannotated `LocalDateTime` is nullable is `member.nullable`'s question (its reading is `unknown` there).

```json case
{ "phase": 4, "kinds": ["member.type"], "traces": ["JAV-DOM-12"], "requirements": ["R2", "R33", "R41", "R42"], "packs": ["intent.core", "intent.domain", "intent.java"], "language": "java" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "stock-movement", "type": "Class", "name": "StockMovement",
            "children": [
              { "id": "stock-movement-quantity", "type": "Attribute", "name": "Quantity", "typeRef": { "type": "int" } }
            ] },
          { "id": "stock-item", "type": "Class", "name": "StockItem",
            "children": [
              { "id": "stock-item-product-id", "type": "Attribute", "name": "ProductId", "typeRef": { "type": "guid" } },
              { "id": "stock-item-unit-cost", "type": "Attribute", "name": "UnitCost", "typeRef": { "type": "decimal" } },
              { "id": "stock-item-movements", "type": "Attribute", "name": "Movements", "typeRef": { "element": "stock-movement", "collection": true } },
              { "id": "stock-item-discontinued-on", "type": "Attribute", "name": "DiscontinuedOn", "typeRef": { "type": "datetime", "nullable": true } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/shop/domain/StockMovement.java
package com.shop.domain;

public class StockMovement {
    private int quantity;
}
```

```java file src/main/java/com/shop/domain/StockItem.java
package com.shop.domain;

import java.math.BigDecimal;
import java.time.LocalDateTime;
import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

public class StockItem {
    private UUID productId;
    private BigDecimal unitCost;
    private List<StockMovement> movements = new ArrayList<>();
    private LocalDateTime discontinuedOn;
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "stock-item-product-id", "outcome": "verified", "expected": "guid", "actual": "UUID", "at": "src/main/java/com/shop/domain/StockItem.java:10" },
    { "kind": "member.type", "element": "stock-item-unit-cost", "outcome": "verified", "expected": "decimal", "actual": "BigDecimal", "at": "src/main/java/com/shop/domain/StockItem.java:11" },
    { "kind": "member.type", "element": "stock-item-movements", "outcome": "verified", "expected": "StockMovement[]", "actual": "List<StockMovement>", "at": "src/main/java/com/shop/domain/StockItem.java:12" },
    { "kind": "member.type", "element": "stock-item-discontinued-on", "outcome": "verified", "expected": "datetime?", "actual": "LocalDateTime", "at": "src/main/java/com/shop/domain/StockItem.java:13" }
  ]
}
```

## java-field-type-contradicted

`unitCost` is a `double`, which the Java profile doesn't list for `decimal`: contradicted.

```json case
{ "phase": 4, "base": "java-field-type", "kinds": ["member.type"], "traces": ["JAV-DOM-12"], "requirements": ["R1", "R11", "R42"], "packs": ["intent.core", "intent.domain", "intent.java"], "language": "java" }
```

```java file src/main/java/com/shop/domain/StockItem.java
package com.shop.domain;

import java.math.BigDecimal;
import java.time.LocalDateTime;
import java.util.ArrayList;
import java.util.List;
import java.util.UUID;

public class StockItem {
    private UUID productId;
    private double unitCost;
    private List<StockMovement> movements = new ArrayList<>();
    private LocalDateTime discontinuedOn;
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "stock-item-unit-cost", "outcome": "contradicted", "expected": "decimal", "actual": "double", "at": "src/main/java/com/shop/domain/StockItem.java:11" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "stock-item-unit-cost" }
  ]
}
```

## java-record-boxed

A Services DTO in Java is a record, and its fields are the record's components. The Java profile maps `int` to `int` and its boxed `Integer`, so `Integer` matches the model's `int`. A boxed type is nullable, which matches the model's nullable `ReorderLevel` as a `member.nullable` claim.

```json case
{ "phase": 4, "kinds": ["member.type", "member.nullable"], "traces": ["JAV-SVC-19"], "requirements": ["R2", "R33", "R41", "R42"], "packs": ["intent.core", "intent.services", "intent.java"], "language": "java" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "eShop.Backend",
        "elements": [
          { "id": "set-reorder-level-input", "type": "DTO", "name": "SetReorderLevelInput",
            "children": [
              { "id": "set-reorder-level-input-product-id", "type": "DTO-Field", "name": "ProductId", "typeRef": { "type": "guid" } },
              { "id": "set-reorder-level-input-reorder-level", "type": "DTO-Field", "name": "ReorderLevel", "typeRef": { "type": "int", "nullable": true } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "eShop.Backend", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/eshop/backend/application/SetReorderLevelInput.java
package com.eshop.backend.application;

import java.util.UUID;

public record SetReorderLevelInput(UUID productId, Integer reorderLevel) {
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "set-reorder-level-input-reorder-level", "outcome": "verified", "expected": "int?", "actual": "Integer", "at": "src/main/java/com/eshop/backend/application/SetReorderLevelInput.java:5" },
    { "kind": "member.nullable", "element": "set-reorder-level-input-reorder-level", "outcome": "verified", "expected": "true", "actual": "true", "at": "src/main/java/com/eshop/backend/application/SetReorderLevelInput.java:5" }
  ]
}
```

## java-record-primitive

The component is a primitive `int`, which can't be null, against the model's nullable `ReorderLevel`. The type is still `int`, so `member.type` is verified, and the one finding is `member.nullable`'s: a primitive is never nullable.

```json case
{ "phase": 4, "base": "java-record-boxed", "kinds": ["member.type", "member.nullable"], "traces": ["JAV-SVC-19"], "requirements": ["R1", "R42"], "packs": ["intent.core", "intent.services", "intent.java"], "language": "java" }
```

```java file src/main/java/com/eshop/backend/application/SetReorderLevelInput.java
package com.eshop.backend.application;

import java.util.UUID;

public record SetReorderLevelInput(UUID productId, int reorderLevel) {
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "set-reorder-level-input-reorder-level", "outcome": "verified", "expected": "int?", "actual": "int", "at": "src/main/java/com/eshop/backend/application/SetReorderLevelInput.java:5" },
    { "kind": "member.nullable", "element": "set-reorder-level-input-reorder-level", "outcome": "contradicted", "expected": "true", "actual": "false", "at": "src/main/java/com/eshop/backend/application/SetReorderLevelInput.java:5" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 },
    { "rule": "claim/member.nullable", "severity": "error", "subject": "set-reorder-level-input-reorder-level" }
  ]
}
```

## java-record-contradicted

The component is a `String`, which the Java profile doesn't list for `int`: contradicted.

```json case
{ "phase": 4, "base": "java-record-boxed", "kinds": ["member.type"], "traces": ["JAV-SVC-19"], "requirements": ["R1", "R11", "R42"], "packs": ["intent.core", "intent.services", "intent.java"], "language": "java" }
```

```java file src/main/java/com/eshop/backend/application/SetReorderLevelInput.java
package com.eshop.backend.application;

import java.util.UUID;

public record SetReorderLevelInput(UUID productId, String reorderLevel) {
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "set-reorder-level-input-reorder-level", "outcome": "contradicted", "expected": "int?", "actual": "String", "at": "src/main/java/com/eshop/backend/application/SetReorderLevelInput.java:5" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "set-reorder-level-input-reorder-level" }
  ]
}
```

## proto-message-fields

A DTO with eShopCustom's Proto Message stereotype is a `message` in the service's `.proto` file, and its DTO-Fields are the message's fields. The Protobuf reader keeps the `.proto`'s names; the gRPC pack's protoc naming makes the model's `ProductId` the field `product_id`, and its Protobuf profile maps `int` to `int32`. `Items` is a collection of the `BasketItem` DTO, so the field must be `repeated` and of the message `BasketItem` is located as. The house pack says where the messages are, since Proto Message is eShopCustom's own stereotype.

```json case
{ "phase": "later", "kinds": ["member.type"], "traces": ["ESC-SVC-83"], "requirements": ["R2", "R28", "R41", "R42"], "packs": ["intent.core", "intent.services", "intent.grpc", "house.eshop"], "language": "protobuf" }
```

```json pack
{
  "id": "house.eshop",
  "version": "1.0.0",
  "engine": "^1.0.0",
  "requires": [{ "id": "intent.services", "version": "^1.0.0" }, { "id": "intent.grpc", "version": "^1.0.0" }],
  "languages": ["csharp", "protobuf"],
  "designers": ["Services"],
  "conventions": {
    "Services": {
      "types": {
        "DTO": { "where": "hasStereotype('Proto Message')", "typeKinds": ["message"], "locations": ["src/**/Proto/*.proto"], "note": "eShopCustom: a Proto Message DTO is a message in its service's .proto file" }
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
        "id": "services", "name": "Basket.API",
        "elements": [
          { "id": "basket-item", "type": "DTO", "name": "BasketItem", "stereotypes": { "Proto Message": {} },
            "children": [
              { "id": "basket-item-product-id", "type": "DTO-Field", "name": "ProductId", "typeRef": { "type": "int" } },
              { "id": "basket-item-quantity", "type": "DTO-Field", "name": "Quantity", "typeRef": { "type": "int" } }
            ] },
          { "id": "customer-basket-response", "type": "DTO", "name": "CustomerBasketResponse", "stereotypes": { "Proto Message": {} },
            "children": [
              { "id": "customer-basket-response-items", "type": "DTO-Field", "name": "Items", "typeRef": { "element": "basket-item", "collection": true } }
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

```proto file src/Basket.API/Proto/basket.proto
syntax = "proto3";

option csharp_namespace = "eShop.Basket.API.Grpc";

package BasketApi;

message CustomerBasketResponse {
    repeated BasketItem items = 1;
}

message BasketItem {
    int32 product_id = 2;
    int32 quantity = 6;
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "basket-item-product-id", "outcome": "verified", "expected": "int", "actual": "int32", "at": "src/Basket.API/Proto/basket.proto:12" },
    { "kind": "member.type", "element": "basket-item-quantity", "outcome": "verified", "expected": "int", "actual": "int32", "at": "src/Basket.API/Proto/basket.proto:13" },
    { "kind": "member.type", "element": "customer-basket-response-items", "outcome": "verified", "expected": "BasketItem[]", "at": "src/Basket.API/Proto/basket.proto:8" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 }
  ]
}
```

## proto-message-fields-contradicted

`product_id` is a `string`, which the Protobuf profile doesn't list for `int`, and `items` isn't `repeated`, so it is one `BasketItem` where the model has a collection: both contradicted, `.field.type` in eShopCustom's terms.

```json case
{ "phase": "later", "base": "proto-message-fields", "kinds": ["member.type"], "traces": ["ESC-SVC-83"], "requirements": ["R1", "R11", "R42"], "packs": ["intent.core", "intent.services", "intent.grpc", "house.eshop"], "language": "protobuf" }
```

```proto file src/Basket.API/Proto/basket.proto
syntax = "proto3";

option csharp_namespace = "eShop.Basket.API.Grpc";

package BasketApi;

message CustomerBasketResponse {
    BasketItem items = 1;
}

message BasketItem {
    string product_id = 2;
    int32 quantity = 6;
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "basket-item-product-id", "outcome": "contradicted", "expected": "int", "actual": "string", "at": "src/Basket.API/Proto/basket.proto:12" },
    { "kind": "member.type", "element": "customer-basket-response-items", "outcome": "contradicted", "expected": "BasketItem[]", "actual": "BasketItem", "at": "src/Basket.API/Proto/basket.proto:8" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "basket-item-product-id" },
    { "rule": "claim/member.type", "severity": "error", "subject": "customer-basket-response-items" }
  ]
}
```

## type-definition-written-as-items

A reverse-engineered model types a collection's items with a Type-Definition named as the code writes them, `int?`, which no profile maps. The collection of it is the code's `int?[]`.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Quoting.Domain",
        "elements": [
          { "id": "quote-batch", "type": "Class", "name": "QuoteBatch",
            "children": [
              { "id": "quote-batch-ids", "type": "Attribute", "name": "QuoteIds", "typeRef": { "type": "int?", "collection": true } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Quoting", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Quoting/QuoteBatch.cs
namespace Quoting.Domain;

public class QuoteBatch
{
    public int?[] QuoteIds { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "quote-batch-ids", "outcome": "verified", "at": "src/Quoting/QuoteBatch.cs:5" }
  ]
}
```

## jagged-array

A jagged array is an array of arrays: the code's `ValidationResult[][]` is a collection whose items are `ValidationResult[]`, which a reverse-engineered model writes as a collection of the Type-Definition `ValidationResult[]`.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Acme.Crm",
        "elements": [
          { "id": "order-validation", "type": "DTO", "name": "OrderValidationModel",
            "children": [
              { "id": "order-validation-errors", "type": "DTO-Field", "name": "Errors", "typeRef": { "type": "ValidationResult[]", "collection": true } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Acme", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Acme.Crm/Models/OrderValidationModel.cs
using System.ComponentModel.DataAnnotations;

namespace Acme.Crm.Models;

public class OrderValidationModel
{
    public ValidationResult[][] Errors { get; set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-validation-errors", "outcome": "verified", "at": "src/Acme.Crm/Models/OrderValidationModel.cs:7" }
  ]
}
```

## jagged-array-contradicted

The model says one level of collection, `ValidationResult[]`, and the code has two, `ValidationResult[][]`: its items are arrays, not `ValidationResult`s, so the type is contradicted rather than matched by the items' name.

```json case
{ "phase": 1, "base": "jagged-array", "kinds": ["member.type"], "requirements": ["R1", "R11"], "packs": ["intent.core", "intent.services"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Acme.Crm",
        "elements": [
          { "id": "order-validation", "type": "DTO", "name": "OrderValidationModel",
            "children": [
              { "id": "order-validation-errors", "type": "DTO-Field", "name": "Errors", "typeRef": { "type": "ValidationResult", "collection": true } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Acme", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "order-validation-errors", "outcome": "contradicted", "at": "src/Acme.Crm/Models/OrderValidationModel.cs:7" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "order-validation-errors" }
  ]
}
```

## association-collection

A navigable association end's type is its target, and a collection of it when the end is `*` (`association.type`): `Buyer.PaymentMethods` is an `IEnumerable<PaymentMethod>`.

```json case
{ "phase": 1, "kinds": ["member.type"], "traces": ["ESC-DOM-55"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "buyer", "type": "Class", "name": "Buyer",
            "children": [
              { "id": "buyer-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" } }
            ] },
          { "id": "payment-method", "type": "Class", "name": "PaymentMethod",
            "children": [
              { "id": "payment-method-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" } }
            ] }
        ]
      }],
      "associations": [
        { "id": "buyer-payment-methods", "type": "Association",
          "source": { "element": "buyer", "name": "Buyer", "multiplicity": "1", "navigable": false },
          "target": { "element": "payment-method", "name": "PaymentMethods", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Ordering", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Domain/Buyer.cs
namespace Ordering.Domain;

public class Buyer
{
    private readonly List<PaymentMethod> _paymentMethods = new();

    public int Id { get; private set; }

    public IEnumerable<PaymentMethod> PaymentMethods => _paymentMethods.AsReadOnly();
}
```

```csharp file src/Domain/PaymentMethod.cs
namespace Ordering.Domain;

public class PaymentMethod
{
    public int Id { get; private set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "buyer-payment-methods", "outcome": "verified", "at": "src/Domain/Buyer.cs:9" }
  ]
}
```

## association-collection-class

A collection class of the code's own is the collection its base makes it: `Account.Credits` is a `CreditsCollection`, which derives from `List<Credit>`, so it is a collection of `Credit`, as the `*` end says. `Account.Debits` is a `DebitsCollection`, which derives from `List<Credit>` too, so it isn't the model's collection of `Debit`.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Bank.Domain",
        "elements": [
          { "id": "account", "type": "Class", "name": "Account" },
          { "id": "credit", "type": "Class", "name": "Credit" },
          { "id": "debit", "type": "Class", "name": "Debit" }
        ]
      }],
      "associations": [
        { "id": "account-credits", "type": "Association",
          "source": { "element": "account", "name": "Account", "multiplicity": "1", "navigable": false },
          "target": { "element": "credit", "name": "Credits", "multiplicity": "*", "navigable": true } },
        { "id": "account-debits", "type": "Association",
          "source": { "element": "account", "name": "Account", "multiplicity": "1", "navigable": false },
          "target": { "element": "debit", "name": "Debits", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Bank", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Domain/Account.cs
namespace Bank.Domain;

public class Account
{
    public CreditsCollection Credits { get; } = new();

    public DebitsCollection Debits { get; } = new();
}
```

```csharp file src/Domain/Credit.cs
namespace Bank.Domain;

public class Credit
{
}

public sealed class CreditsCollection : List<Credit>
{
}
```

```csharp file src/Domain/Debit.cs
namespace Bank.Domain;

public class Debit
{
}

public sealed class DebitsCollection : List<Credit>
{
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "account-credits", "outcome": "verified", "actual": "CreditsCollection", "at": "src/Domain/Account.cs:5" },
    { "kind": "member.type", "element": "account-debits", "outcome": "contradicted", "actual": "DebitsCollection", "at": "src/Domain/Account.cs:7" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "account-debits" }
  ]
}
```

## association-collection-keyed

Many of a type held by a key is a collection of them, which a `*` end states less precisely but truly: `Cache.Modules` is an `IDictionary<string, Module>`, `Cache.Files` a generic dictionary class of the code's own, `XmlDictionary<string, CachedFile>`, deriving from `Dictionary<TKey, TValue>`, and `Cache.Heard` holds lists of `Activity` by a key, `Dictionary<string, List<Activity>>`. `Cache.Notes` holds `string`s by a key, not the model's `Note`s.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Store.Domain",
        "elements": [
          { "id": "cache", "type": "Class", "name": "Cache" },
          { "id": "module", "type": "Class", "name": "Module" },
          { "id": "cached-file", "type": "Class", "name": "CachedFile" },
          { "id": "activity", "type": "Class", "name": "Activity" },
          { "id": "note", "type": "Class", "name": "Note" }
        ]
      }],
      "associations": [
        { "id": "cache-modules", "type": "Association",
          "source": { "element": "cache", "name": "Cache", "multiplicity": "1", "navigable": false },
          "target": { "element": "module", "name": "Modules", "multiplicity": "*", "navigable": true } },
        { "id": "cache-files", "type": "Association",
          "source": { "element": "cache", "name": "Cache", "multiplicity": "1", "navigable": false },
          "target": { "element": "cached-file", "name": "Files", "multiplicity": "*", "navigable": true } },
        { "id": "cache-heard", "type": "Association",
          "source": { "element": "cache", "name": "Cache", "multiplicity": "1", "navigable": false },
          "target": { "element": "activity", "name": "Heard", "multiplicity": "*", "navigable": true } },
        { "id": "cache-notes", "type": "Association",
          "source": { "element": "cache", "name": "Cache", "multiplicity": "1", "navigable": false },
          "target": { "element": "note", "name": "Notes", "multiplicity": "*", "navigable": true } }
      ]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Store", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```csharp file src/Domain/Cache.cs
namespace Store.Domain;

public class Cache
{
    public IDictionary<string, Module> Modules { get; } = new Dictionary<string, Module>();

    public XmlDictionary<string, CachedFile> Files { get; } = new();

    public Dictionary<string, List<Activity>> Heard { get; } = [];

    public Dictionary<string, string> Notes { get; } = [];
}

public class Module { }

public class CachedFile { }

public class Activity { }

public class Note { }

public class XmlDictionary<TKey, TValue> : Dictionary<TKey, TValue> where TKey : notnull
{
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "cache-modules", "outcome": "verified", "at": "src/Domain/Cache.cs:5" },
    { "kind": "member.type", "element": "cache-files", "outcome": "verified", "at": "src/Domain/Cache.cs:7" },
    { "kind": "member.type", "element": "cache-heard", "outcome": "verified", "at": "src/Domain/Cache.cs:9" },
    { "kind": "member.type", "element": "cache-notes", "outcome": "contradicted", "at": "src/Domain/Cache.cs:11" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "cache-notes" },
    { "rule": "claim/member.type", "count": 1 }
  ]
}
```

## association-collection-flag

The model says a buyer has at most one payment method (`0..1`), but the code navigates a collection: the end's type is contradicted, as one finding. The type differs only in being a collection, so the finding says what that means for the end, its multiplicity, with the code's type.

```json case
{ "phase": 1, "base": "association-collection", "kinds": ["member.type"], "traces": ["ESC-DOM-55"], "requirements": ["R1", "R14"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Ordering.Domain",
        "elements": [
          { "id": "buyer", "type": "Class", "name": "Buyer",
            "children": [
              { "id": "buyer-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" } }
            ] },
          { "id": "payment-method", "type": "Class", "name": "PaymentMethod",
            "children": [
              { "id": "payment-method-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "int" } }
            ] }
        ]
      }],
      "associations": [
        { "id": "buyer-payment-methods", "type": "Association",
          "source": { "element": "buyer", "name": "Buyer", "multiplicity": "1", "navigable": false },
          "target": { "element": "payment-method", "name": "PaymentMethods", "multiplicity": "0..1", "navigable": true } }
      ]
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
    { "kind": "member.type", "element": "buyer-payment-methods", "outcome": "contradicted", "at": "src/Domain/Buyer.cs:9" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "buyer-payment-methods", "count": 1,
      "messageContains": "`Buyer.PaymentMethods` multiplicity: model `0..1`, code `*` (`IEnumerable<PaymentMethod>`)." }
  ]
}
```

## association-single-for-collection

The model says a buyer has many payment methods (`*`), but the code navigates one. Outside a nullable context the code doesn't say whether the one may be missing, so the finding says it is a single one.

```json case
{ "phase": 1, "base": "association-collection", "kinds": ["member.type"], "traces": ["ESC-DOM-55"], "requirements": ["R1", "R14"], "packs": ["intent.core", "intent.domain"], "language": "csharp" }
```

```csharp file src/Domain/Buyer.cs
namespace Ordering.Domain;

public class Buyer
{
    private readonly List<PaymentMethod> _paymentMethods = new();

    public int Id { get; private set; }

    public PaymentMethod PaymentMethods { get; private set; }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "buyer-payment-methods", "outcome": "contradicted", "at": "src/Domain/Buyer.cs:9" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "buyer-payment-methods",
      "messageContains": "`Buyer.PaymentMethods` multiplicity: model `*`, code a single `PaymentMethod`." }
  ]
}
```

## python-field-type

The same claim over a Python dataclass's annotations, through the Python profile: `guid` is `UUID`, `decimal` is `Decimal`, a collection of `StockMovement` is a `list[StockMovement]`, and a nullable `datetime` is an `Optional[datetime]`, whose `Optional` only makes it nullable.

```json case
{ "phase": 4, "kinds": ["member.type"], "traces": ["ESC-DOM-34"], "requirements": ["R2", "R33", "R41", "R42"], "packs": ["intent.core", "intent.domain", "intent.python"], "language": "python" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "stock-movement", "type": "Class", "name": "StockMovement",
            "children": [
              { "id": "stock-movement-quantity", "type": "Attribute", "name": "Quantity", "typeRef": { "type": "int" } }
            ] },
          { "id": "stock-item", "type": "Class", "name": "StockItem",
            "children": [
              { "id": "stock-item-product-id", "type": "Attribute", "name": "ProductId", "typeRef": { "type": "guid" } },
              { "id": "stock-item-unit-cost", "type": "Attribute", "name": "UnitCost", "typeRef": { "type": "decimal" } },
              { "id": "stock-item-movements", "type": "Attribute", "name": "Movements", "typeRef": { "element": "stock-movement", "collection": true } },
              { "id": "stock-item-discontinued-on", "type": "Attribute", "name": "DiscontinuedOn", "typeRef": { "type": "datetime", "nullable": true } }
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

```python file src/shop/domain/stock_movement.py
from dataclasses import dataclass


@dataclass
class StockMovement:
    quantity: int
```

```python file src/shop/domain/stock_item.py
from dataclasses import dataclass, field
from datetime import datetime
from decimal import Decimal
from typing import Optional
from uuid import UUID

from .stock_movement import StockMovement


@dataclass
class StockItem:
    product_id: UUID
    unit_cost: Decimal
    movements: list[StockMovement] = field(default_factory=list)
    discontinued_on: Optional[datetime] = None
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "stock-item-product-id", "outcome": "verified", "expected": "guid", "actual": "UUID", "at": "src/shop/domain/stock_item.py:12" },
    { "kind": "member.type", "element": "stock-item-unit-cost", "outcome": "verified", "expected": "decimal", "actual": "Decimal", "at": "src/shop/domain/stock_item.py:13" },
    { "kind": "member.type", "element": "stock-item-movements", "outcome": "verified", "expected": "StockMovement[]", "actual": "list[StockMovement]", "at": "src/shop/domain/stock_item.py:14" },
    { "kind": "member.type", "element": "stock-item-discontinued-on", "outcome": "verified", "expected": "datetime?", "actual": "Optional[datetime]", "at": "src/shop/domain/stock_item.py:15" }
  ]
}
```

## python-field-type-contradicted

`unit_cost` is a `float`, which the Python profile doesn't list for `decimal`: contradicted.

```json case
{ "phase": 4, "base": "python-field-type", "kinds": ["member.type"], "traces": ["ESC-DOM-34"], "requirements": ["R1", "R11", "R42"], "packs": ["intent.core", "intent.domain", "intent.python"], "language": "python" }
```

```python file src/shop/domain/stock_item.py
from dataclasses import dataclass, field
from datetime import datetime
from decimal import Decimal
from typing import Optional
from uuid import UUID

from .stock_movement import StockMovement


@dataclass
class StockItem:
    product_id: UUID
    unit_cost: float
    movements: list[StockMovement] = field(default_factory=list)
    discontinued_on: Optional[datetime] = None
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "stock-item-unit-cost", "outcome": "contradicted", "expected": "decimal", "actual": "float", "at": "src/shop/domain/stock_item.py:13" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "stock-item-unit-cost" }
  ]
}
```

## jsx-component-members-untyped

A React component written in JavaScript: its props are the names it destructures, and its state a `useState` value, none of them with a declared type, which JavaScript has no way to write. The model states each type, and the code can't be wrong about one it doesn't state, so each claim is can't verify, `unresolved`, with no finding of its own, and one `engine/notStated` note lists them, as for a nullability the code doesn't state (R35). `useState(1)` in TypeScript is the same: TypeScript infers the type the code leaves out.

```json case
{ "phase": 6, "kinds": ["member.type"], "cases": ["engine/unresolved", "engine/notStated"], "requirements": ["R2", "R35", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "product-card", "type": "Component", "name": "ProductCard",
            "children": [
              { "id": "product-card-product-id", "type": "Property", "name": "ProductId", "typeRef": { "type": "string" } },
              { "id": "product-card-quantity", "type": "Property", "name": "Quantity", "typeRef": { "type": "int" } },
              { "id": "product-card-selected", "type": "Event Emitter", "name": "Selected", "typeRef": { "type": "string" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```jsx file src/ProductCard.jsx
import { useState } from 'react';

export function ProductCard({ productId, onSelected }) {
    const [quantity, setQuantity] = useState(1);
    return (
        <article>
            <input type="number" value={quantity} onChange={(e) => setQuantity(Number(e.target.value))} />
            <button onClick={() => onSelected(productId)}>Select</button>
        </article>
    );
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "product-card-product-id", "outcome": "cantVerify", "reason": "unresolved" },
    { "kind": "member.type", "element": "product-card-quantity", "outcome": "cantVerify", "reason": "unresolved" },
    { "kind": "member.type", "element": "product-card-selected", "outcome": "cantVerify", "reason": "unresolved" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 },
    { "rule": "engine/notStated", "severity": "info", "messageContains": "Not checked: 5 claims on types their code leaves out (User Interface 5). Their code leaves the type out", "note": "The three types, and the two Properties' nullability, which an untyped member doesn't state either" }
  ]
}
```

## typescript-initialised-property-untyped

An Electron client's IPC messages are classes in a TypeScript namespace: each takes its data as constructor parameter properties and names itself in an initialised property, `eventIdentifier = "BrowserViewFocusedEvent"`, with no annotation. The model types `eventIdentifier` as `string`, as the initialiser states it. TypeScript infers the type the code leaves out, so the claim is can't verify, `unresolved`, with no finding of its own: the property is never typed as the class that holds it, or as the class its value names. `url`, annotated, verifies. Reproduced from an adoption's real file, which a fact extraction was taken to read as typed `IpcEvents.BrowserViewFocusedEvent`; the engine read it as here.

```json case
{ "phase": 6, "kinds": ["member.type"], "cases": ["engine/unresolved", "engine/notStated"], "requirements": ["R2", "R35"], "packs": ["intent.core", "intent.services", "intent.ui", "intent.messaging"], "language": "typescript" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "events", "name": "Client.Messages", "type": "Eventing Package",
        "elements": [
          { "id": "focused", "type": "Message", "name": "BrowserViewFocusedEvent",
            "children": [
              { "id": "focused-url", "type": "Property", "name": "url", "typeRef": { "type": "string" } },
              { "id": "focused-event-identifier", "type": "Property", "name": "eventIdentifier", "typeRef": { "type": "string" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "wwwroot/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file wwwroot/App/Services/Ipc/IpcEvents.ts
namespace IpcEvents {

    export interface IIpcEvent {
        eventIdentifier: string;
    }

    export class BrowserViewFocusedEvent implements IIpcEvent {
        constructor(
            public url: string,
        ) { }

        eventIdentifier = "BrowserViewFocusedEvent";
    }
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "focused-url", "outcome": "verified", "at": "wwwroot/App/Services/Ipc/IpcEvents.ts:9" },
    { "kind": "member.type", "element": "focused-event-identifier", "outcome": "cantVerify", "reason": "unresolved", "at": "wwwroot/App/Services/Ipc/IpcEvents.ts:12" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 }
  ]
}
```

## typescript-literal-alias-repeated-union-and-object-alias

A terminal request's `kind` is typed by a named alias of string literals, `TerminalSessionKind`, which another file's namespace exports, and the model types it `string`: the alias's target is compared, and a `string` over a string-literal union is less precise, but true. `label` is written `string | null | string`, a union repeating a member, which is `string | null`. The request itself is an object type alias, `type TerminalRequest = { ... }`, which a DTO may be, as a UI Contract may. An adoption reported each of the three: an alias compared by its name, a repeated member never collapsed, and an object alias failing the DTO's kind.

```json case
{ "phase": 1, "kinds": ["member.type", "type.kind"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.services"], "language": "typescript" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Terminals",
        "elements": [
          { "id": "terminal-request", "type": "DTO", "name": "TerminalRequest",
            "children": [
              { "id": "terminal-request-kind", "type": "DTO-Field", "name": "kind", "typeRef": { "type": "string" } },
              { "id": "terminal-request-label", "type": "DTO-Field", "name": "label", "typeRef": { "type": "string", "nullable": true } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/terminals/kinds.ts
namespace Terminals {
    export type TerminalSessionKind = "shell" | "task";
}
```

```typescript file src/terminals/requests.ts
namespace Terminals {
    export type TerminalRequest = {
        kind: TerminalSessionKind;
        label: string | null | string;
    };
}
```

```json expect
{
  "claims": [
    { "kind": "type.kind", "element": "terminal-request", "outcome": "verified", "actual": "typeAlias" },
    { "kind": "member.type", "element": "terminal-request-kind", "outcome": "verified", "at": "src/terminals/requests.ts:3" },
    { "kind": "member.type", "element": "terminal-request-label", "outcome": "verified", "at": "src/terminals/requests.ts:4" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 },
    { "rule": "claim/type.kind", "count": 0 }
  ]
}
```

## typescript-wrappers-that-keep-the-shape

TypeScript's `Readonly<T>`, `Partial<T>`, `Required<T>` and `NonNullable<T>` change what a value's members may be, not what it holds, and a model states no readonly or optional members, so each is its type to the model: a panel's preferences typed `Readonly<PanelPreferences>` or `Partial<PanelPreferences>` are the `PanelPreferences` DTO. A model's `Settings` is still not a `Readonly<PanelPreferences>`.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.services"], "language": "typescript" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Panels",
        "elements": [
          { "id": "preferences", "type": "DTO", "name": "PanelPreferences",
            "children": [ { "id": "preferences-width", "type": "DTO-Field", "name": "width", "typeRef": { "type": "int" } } ] },
          { "id": "settings", "type": "DTO", "name": "Settings" },
          { "id": "panel", "type": "DTO", "name": "PanelState",
            "children": [
              { "id": "panel-current", "type": "DTO-Field", "name": "current", "typeRef": { "element": "preferences" } },
              { "id": "panel-pending", "type": "DTO-Field", "name": "pending", "typeRef": { "element": "preferences" } },
              { "id": "panel-saved", "type": "DTO-Field", "name": "saved", "typeRef": { "element": "settings" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/panels/panel.ts
export interface PanelPreferences {
    width: number;
}

export interface Settings {
}

export interface PanelState {
    current: Readonly<PanelPreferences>;
    pending: Partial<PanelPreferences>;
    saved: Readonly<PanelPreferences>;
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "panel-current", "outcome": "verified", "at": "src/panels/panel.ts:9" },
    { "kind": "member.type", "element": "panel-pending", "outcome": "verified", "at": "src/panels/panel.ts:10" },
    { "kind": "member.type", "element": "panel-saved", "outcome": "contradicted", "at": "src/panels/panel.ts:11" }
  ]
}
```

## python-wrappers-that-keep-the-shape

Python's `Annotated[T, ...]`, which adds metadata such as a Pydantic `Field`, and `Final[T]` are their type to the model: `quantity` is an `int` and `sku` a `str`.

```json case
{ "phase": 4, "kinds": ["member.type"], "requirements": ["R2", "R42"], "packs": ["intent.core", "intent.domain", "intent.python"], "language": "python" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "stock-line", "type": "Class", "name": "StockLine",
            "children": [
              { "id": "stock-line-quantity", "type": "Attribute", "name": "Quantity", "typeRef": { "type": "int" } },
              { "id": "stock-line-sku", "type": "Attribute", "name": "Sku", "typeRef": { "type": "string" } }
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

```python file src/shop/domain/stock_line.py
from dataclasses import dataclass
from typing import Annotated, Final


@dataclass
class StockLine:
    quantity: Annotated[int, "units on hand"]
    sku: Final[str]
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "stock-line-quantity", "outcome": "verified", "at": "src/shop/domain/stock_line.py:7" },
    { "kind": "member.type", "element": "stock-line-sku", "outcome": "verified", "at": "src/shop/domain/stock_line.py:8" }
  ]
}
```

## typescript-union-every-member-of-which-the-model-is

A union is the model's type when every member is, nulls aside: a value of it is always one of them. A diagram's `cursor` is `"default" | "copy" | string`, a diff entry's `section` an alias of string literals or `"history"`, and a group's `status` the session statuses `Exclude` keeps, or `"ready"`: each is a `string`, less precisely stated. `Exclude<T, U>` and `Extract<T, U>` keep some of `T`'s values, so `phase`, typed `Exclude<SessionStatus, "exited">`, is the `SessionStatus` Enum. `size`, `"small" | number`, is no `string`. An adoption reported the first three.

```json case
{ "phase": 1, "kinds": ["member.type"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.services"], "language": "typescript" }
```

```json model
{
  "designers": {
    "Services": {
      "packages": [{
        "id": "services", "name": "Sessions",
        "elements": [
          { "id": "session-status", "type": "Enum", "name": "SessionStatus",
            "children": [
              { "id": "session-status-running", "type": "Enum-Literal", "name": "running" },
              { "id": "session-status-exited", "type": "Enum-Literal", "name": "exited" }
            ] },
          { "id": "session-group", "type": "DTO", "name": "SessionGroup",
            "children": [
              { "id": "session-group-cursor", "type": "DTO-Field", "name": "cursor", "typeRef": { "type": "string" } },
              { "id": "session-group-section", "type": "DTO-Field", "name": "section", "typeRef": { "type": "string" } },
              { "id": "session-group-status", "type": "DTO-Field", "name": "status", "typeRef": { "type": "string" } },
              { "id": "session-group-phase", "type": "DTO-Field", "name": "phase", "typeRef": { "element": "session-status" } },
              { "id": "session-group-size", "type": "DTO-Field", "name": "size", "typeRef": { "type": "string" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/sessions/session-group.ts
export type SessionStatus = "running" | "exited";
export type ChangeSectionKind = "staged" | "unstaged";

export interface SessionGroup {
    cursor: "default" | "copy" | string;
    section: ChangeSectionKind | "history";
    status: Exclude<SessionStatus, "exited"> | "ready" | null;
    phase: Exclude<SessionStatus, "exited">;
    size: "small" | number;
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "session-group-cursor", "outcome": "verified", "at": "src/sessions/session-group.ts:5" },
    { "kind": "member.type", "element": "session-group-section", "outcome": "verified", "at": "src/sessions/session-group.ts:6" },
    { "kind": "member.type", "element": "session-group-status", "outcome": "verified", "at": "src/sessions/session-group.ts:7" },
    { "kind": "member.type", "element": "session-group-phase", "outcome": "verified", "at": "src/sessions/session-group.ts:8" },
    { "kind": "member.type", "element": "session-group-size", "outcome": "contradicted", "at": "src/sessions/session-group.ts:9" }
  ]
}
```

## python-literal-types-the-model-is-true-of

Python's `Literal["open", "closed"]` is the union of its values, each a `str`, so a model's `string` is true of it, as of `Literal["a", "b"] | str`. `Literal["s"] | int` is no `str`.

```json case
{ "phase": 4, "kinds": ["member.type"], "requirements": ["R2", "R42"], "packs": ["intent.core", "intent.domain", "intent.python"], "language": "python" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "ticket", "type": "Class", "name": "Ticket",
            "children": [
              { "id": "ticket-status", "type": "Attribute", "name": "Status", "typeRef": { "type": "string" } },
              { "id": "ticket-channel", "type": "Attribute", "name": "Channel", "typeRef": { "type": "string" } },
              { "id": "ticket-size", "type": "Attribute", "name": "Size", "typeRef": { "type": "string" } }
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

```python file src/shop/domain/ticket.py
from dataclasses import dataclass
from typing import Literal


@dataclass
class Ticket:
    status: Literal["open", "closed"]
    channel: Literal["email", "phone"] | str
    size: Literal["s"] | int
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "ticket-status", "outcome": "verified", "at": "src/shop/domain/ticket.py:7" },
    { "kind": "member.type", "element": "ticket-channel", "outcome": "verified", "at": "src/shop/domain/ticket.py:8" },
    { "kind": "member.type", "element": "ticket-size", "outcome": "contradicted", "at": "src/shop/domain/ticket.py:9" }
  ]
}
```

## jsx-component-members-untyped-renamed

The prop is renamed in the code: a type the code doesn't state never hides a member that isn't there, which is the member's own finding.

```json case
{ "phase": 6, "base": "jsx-component-members-untyped", "kinds": ["member.type"], "requirements": ["R2", "R8"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```jsx file src/ProductCard.jsx
import { useState } from 'react';

export function ProductCard({ sku, onSelected }) {
    const [quantity, setQuantity] = useState(1);
    return (
        <article>
            <input type="number" value={quantity} onChange={(e) => setQuantity(Number(e.target.value))} />
            <button onClick={() => onSelected(sku)}>Select</button>
        </article>
    );
}
```

```json expect
{
  "claims": [
    { "kind": "member.exists", "element": "product-card-product-id", "outcome": "contradicted" },
    { "kind": "member.type", "element": "product-card-quantity", "outcome": "cantVerify", "reason": "unresolved" }
  ],
  "findings": [
    { "rule": "claim/member.exists", "severity": "error", "subject": "product-card-product-id" },
    { "rule": "engine/notStated", "severity": "info", "messageContains": "Not checked: 3 claims on types their code leaves out (User Interface 3)", "note": "Two types, and the quantity's nullability" }
  ]
}
```

## type-parameter-is-at-least-an-object

A member typed by a type parameter of its generic class (eShop's ClientApp `ValidatableObject<T>`'s `T Value`). A View Model has no generic types in the User Interface designer, so the most its model can state is `object`, which is less precise than `T` but true: it verifies, a `List<T>` as a collection of objects too. A class deriving from it binds the parameter (`UserNameField : ValidatableObject<string>`), so its inherited `Value` is a `string`. A designer with generics states `T` itself, which matches by name as before.

```json case
{ "phase": 6, "kinds": ["member.type"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "validatable", "type": "View Model", "name": "ValidatableObject", "children": [
            { "id": "validatable-value", "type": "Property", "name": "Value", "typeRef": { "type": "object" } },
            { "id": "validatable-errors", "type": "Property", "name": "Errors", "typeRef": { "type": "object", "collection": true } }
          ] },
          { "id": "user-name", "type": "View Model", "name": "UserNameField", "children": [
            { "id": "user-name-value", "type": "Property", "name": "Value", "typeRef": { "type": "string" } }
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

```csharp file src/Shop/Validations/ValidatableObject.cs
namespace Shop.Validations;

public class ValidatableObject<T>
{
    public T Value { get; set; }

    public List<T> Errors { get; } = [];
}

public class UserNameField : ValidatableObject<string>
{
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "validatable-value", "outcome": "verified", "expected": "object", "actual": "T" },
    { "kind": "member.type", "element": "validatable-errors", "outcome": "verified", "actual": "List<T>" },
    { "kind": "member.type", "element": "user-name-value", "outcome": "verified", "expected": "string", "actual": "string" },
    { "kind": "member.nullable", "element": "validatable-value", "outcome": "cantVerify", "reason": "unresolved" },
    { "kind": "member.nullable", "element": "validatable-errors", "outcome": "cantVerify", "reason": "unresolved" },
    { "kind": "member.nullable", "element": "user-name-value", "outcome": "cantVerify", "reason": "unresolved" }
  ],
  "findings": [
    { "rule": "engine/notStated", "severity": "info", "messageContains": "Not checked: 3 nullability claims (User Interface 3)", "note": "The code is outside a nullable context" }
  ],
  "others": "verified",
  "noOtherFindings": true
}
```

## type-parameter-modelled-as-another-type

A planted drift in the model: the generic class's `Value` is modelled as a `string`, which `T` isn't. One finding.

```json case
{ "phase": 6, "base": "type-parameter-is-at-least-an-object", "kinds": ["member.type"], "requirements": ["R3", "R14"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "ui", "name": "Shop", "type": "User Interface Package",
        "elements": [
          { "id": "validatable", "type": "View Model", "name": "ValidatableObject", "children": [
            { "id": "validatable-value", "type": "Property", "name": "Value", "typeRef": { "type": "string" } },
            { "id": "validatable-errors", "type": "Property", "name": "Errors", "typeRef": { "type": "object", "collection": true } }
          ] },
          { "id": "user-name", "type": "View Model", "name": "UserNameField", "children": [
            { "id": "user-name-value", "type": "Property", "name": "Value", "typeRef": { "type": "string" } }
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

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "validatable-value", "outcome": "contradicted", "expected": "string", "actual": "T" },
    { "kind": "member.type", "element": "user-name-value", "outcome": "verified" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "validatable-value" },
    { "rule": "engine/notStated", "severity": "info", "messageContains": "Not checked: 3 nullability claims (User Interface 3)", "note": "The code is outside a nullable context" }
  ],
  "noOtherFindings": true
}
```

## java-generic-parameter-with-constraints

A Domain Data Contract with a generic type parameter, whose attribute is typed by it (a Spring app's `PagedResult<T>` with `List<T> data`), with the Domain Constraints pack installed. Intent gives the attribute's type as a `Generic Type`, which isn't an element; the constraints vocabulary asks every attribute's type for its specialization, and that used to fail the whole run. Its type verifies by name, and the constraint vocabulary finds nothing to claim.

```json case
{ "phase": 4, "kinds": ["member.type"], "requirements": ["R2", "R41"], "packs": ["intent.core", "intent.domain", "intent.java", "intent.beanvalidation"], "language": "java" }
```

```json model
{
  "designers": {
    "Domain": {
      "packages": [{
        "id": "domain", "name": "Shop.Domain",
        "elements": [
          { "id": "paged-result", "type": "Data Contract", "name": "PagedResult", "genericTypes": ["T"],
            "children": [
              { "id": "paged-result-data", "type": "Attribute", "name": "data", "typeRef": { "genericParameter": "T", "collection": true } },
              { "id": "paged-result-total", "type": "Attribute", "name": "totalElements", "typeRef": { "type": "long" } }
            ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/main/java/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```java file src/main/java/com/shop/common/PagedResult.java
package com.shop.common;

import java.util.List;

public record PagedResult<T>(List<T> data, long totalElements) {
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "paged-result-data", "outcome": "verified", "actual": "List<T>", "at": "src/main/java/com/shop/common/PagedResult.java:5" },
    { "kind": "member.type", "element": "paged-result-total", "outcome": "verified", "actual": "long" }
  ]
}
```

## type-argument-a-derived-class-binds-differently

A planted drift in the code: the derived field binds `int`. Its inherited `Value` is an `int`, not the `string` its model states: one finding, naming the bound type.

```json case
{ "phase": 6, "base": "type-parameter-is-at-least-an-object", "kinds": ["member.type"], "requirements": ["R3"], "packs": ["intent.core", "intent.ui"], "language": "csharp" }
```

```csharp file src/Shop/Validations/ValidatableObject.cs
namespace Shop.Validations;

public class ValidatableObject<T>
{
    public T Value { get; set; }

    public List<T> Errors { get; } = [];
}

public class UserNameField : ValidatableObject<int>
{
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "user-name-value", "outcome": "contradicted", "expected": "string", "actual": "int" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "user-name-value" },
    { "rule": "engine/notStated", "severity": "info", "messageContains": "Not checked: 2 nullability claims (User Interface 2)", "note": "The code is outside a nullable context; the int the derived class binds is never null" }
  ],
  "noOtherFindings": true
}
```

## typescript-keyof-and-object-types

TypeScript types a designer states more simply. `keyof CheckoutValues` is the names of its properties, so `string`. An object type written in place is anonymous, as C#'s `new { ... }` is: the model's `object`, or a modelled type of the same shape (`values`), and not one of another shape (`totals`).

```json case
{ "phase": 6, "kinds": ["member.type"], "requirements": ["R2", "R1"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "storefront", "name": "Storefront", "type": "User Interface Package",
        "elements": [
          { "id": "checkout-values", "type": "Contract", "name": "CheckoutValues", "children": [
            { "id": "checkout-values-name", "type": "Property", "name": "name", "typeRef": { "type": "string" } },
            { "id": "checkout-values-email", "type": "Property", "name": "email", "typeRef": { "type": "string" } }
          ] },
          { "id": "field-config", "type": "Contract", "name": "FieldConfig", "children": [
            { "id": "field-config-key", "type": "Property", "name": "key", "typeRef": { "type": "string" } },
            { "id": "field-config-options", "type": "Property", "name": "options", "typeRef": { "type": "object" } },
            { "id": "field-config-values", "type": "Property", "name": "values", "typeRef": { "element": "checkout-values" } },
            { "id": "field-config-totals", "type": "Property", "name": "totals", "typeRef": { "element": "checkout-values" } }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "shop", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```typescript file src/types.ts
export interface CheckoutValues {
    name: string;
    email: string;
}

export interface FieldConfig {
    key: keyof CheckoutValues;
    options: { includeDeactivated: boolean };
    values: { name: string; email: string };
    totals: { amount: number };
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "field-config-key", "outcome": "verified" },
    { "kind": "member.type", "element": "field-config-options", "outcome": "verified" },
    { "kind": "member.type", "element": "field-config-values", "outcome": "verified" },
    { "kind": "member.type", "element": "field-config-totals", "outcome": "contradicted" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "field-config-totals" }
  ]
}
```

## react-callback-prop-emitter

An Event Emitter is a callback prop, and what it emits is what the component hands the callback: `uploadPhoto: (file: Blob) => void` emits a `Blob`, so its type is the callback's one parameter's, not the whole function type. From an adopted application's photo upload widget.

```json case
{ "phase": 6, "kinds": ["member.type"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "client-app", "type": "User Interface Package",
        "elements": [
          { "id": "blob", "type": "Type-Definition", "name": "Blob" },
          { "id": "photo-upload", "type": "Component", "name": "PhotoUpload", "children": [
            { "id": "photo-upload-upload-photo", "type": "Event Emitter", "name": "uploadPhoto", "typeRef": { "element": "blob" } }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client-app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```tsx file src/components/PhotoUpload.tsx
import React from 'react';

interface IProps {
    uploadPhoto: (file: Blob) => void;
    loading: boolean;
}

const PhotoUpload: React.FC<IProps> = ({ uploadPhoto, loading }) => (
    <button disabled={loading} onClick={() => uploadPhoto(new Blob())}>Upload</button>
);

export default PhotoUpload;
```

```json expect
{
  "claims": [
    { "kind": "member.exists", "element": "photo-upload-upload-photo", "outcome": "verified" },
    { "kind": "member.type", "element": "photo-upload-upload-photo", "outcome": "verified", "actual": "Blob" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 }
  ]
}
```

## react-callback-prop-emitter-contradicted

The callback now hands its caller a `string`, which the emitter's `Blob` contradicts.

```json case
{ "phase": 6, "base": "react-callback-prop-emitter", "kinds": ["member.type"], "requirements": ["R14"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```tsx file src/components/PhotoUpload.tsx
import React from 'react';

interface IProps {
    uploadPhoto: (file: string) => void;
    loading: boolean;
}

const PhotoUpload: React.FC<IProps> = ({ uploadPhoto, loading }) => (
    <button disabled={loading} onClick={() => uploadPhoto('photo')}>Upload</button>
);

export default PhotoUpload;
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "photo-upload-upload-photo", "outcome": "contradicted", "actual": "string" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "photo-upload-upload-photo" }
  ]
}
```

## react-callback-prop-emitter-no-arguments

A callback prop that takes nothing, `handleThemeChange: () => void`, is an event that passes nothing, whatever it is named: the component hands it to its switch's `onChange`. An Event Emitter with no type, or typed `void`, states that.

```json case
{ "phase": 6, "kinds": ["member.type"], "requirements": ["R2", "R38"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```json model
{
  "designers": {
    "User Interface": {
      "packages": [{
        "id": "client", "name": "client-app", "type": "User Interface Package",
        "elements": [
          { "id": "header", "type": "Component", "name": "Header", "children": [
            { "id": "header-dark-mode", "type": "Property", "name": "darkMode", "typeRef": { "type": "bool" } },
            { "id": "header-theme-change", "type": "Event Emitter", "name": "handleThemeChange" },
            { "id": "header-menu-toggle", "type": "Event Emitter", "name": "onMenuToggle", "typeRef": { "type": "void" } }
          ] }
        ]
      }]
    },
    "Codebase Structure": {
      "packages": [{ "id": "root", "name": "client-app", "type": "Root Folder",
        "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }]
    }
  }
}
```

```tsx file src/layout/Header.tsx
interface Props {
    darkMode: boolean;
    handleThemeChange: () => void;
    onMenuToggle: () => void;
}

export default function Header({ darkMode, handleThemeChange, onMenuToggle }: Props) {
    return (
        <header>
            <button onClick={onMenuToggle}>Menu</button>
            <input type="checkbox" checked={darkMode} onChange={handleThemeChange} />
        </header>
    );
}
```

```json expect
{
  "claims": [
    { "kind": "member.exists", "element": "header-theme-change", "outcome": "verified" },
    { "kind": "member.type", "element": "header-theme-change", "outcome": "verified", "actual": "none", "at": "src/layout/Header.tsx:3" },
    { "kind": "member.type", "element": "header-menu-toggle", "outcome": "verified", "actual": "none", "at": "src/layout/Header.tsx:4" }
  ],
  "findings": [
    { "rule": "claim/member.type", "count": 0 }
  ]
}
```

## react-callback-prop-emitter-no-arguments-contradicted

The callback now passes the new mode, which an Event Emitter with no type doesn't state.

```json case
{ "phase": 6, "base": "react-callback-prop-emitter-no-arguments", "kinds": ["member.type"], "requirements": ["R14"], "packs": ["intent.core", "intent.ui"], "language": "typescript" }
```

```tsx file src/layout/Header.tsx
interface Props {
    darkMode: boolean;
    handleThemeChange: (dark: boolean) => void;
    onMenuToggle: () => void;
}

export default function Header({ darkMode, handleThemeChange, onMenuToggle }: Props) {
    return (
        <header>
            <button onClick={onMenuToggle}>Menu</button>
            <input type="checkbox" checked={darkMode} onChange={() => handleThemeChange(!darkMode)} />
        </header>
    );
}
```

```json expect
{
  "claims": [
    { "kind": "member.type", "element": "header-theme-change", "outcome": "contradicted", "actual": "boolean", "at": "src/layout/Header.tsx:3" },
    { "kind": "member.type", "element": "header-menu-toggle", "outcome": "verified", "actual": "none" }
  ],
  "findings": [
    { "rule": "claim/member.type", "severity": "error", "subject": "header-theme-change", "messageContains": "passes nothing" }
  ]
}
```
