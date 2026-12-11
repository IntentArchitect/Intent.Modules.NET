# Intent.Types.Net

This module turns the Interface elements modelled with Intent.Modelers.Types into C# interfaces. It generates one C# interface per modelled Interface, adds `: IFoo` to every generated type that implements one, and warns in the designers when an implementer has fallen out of step with its interfaces.

## What This Module Generates

- **`I{Name}` interface**: one C# interface per Interface element, with its properties, methods and base interfaces. There is one template per home project: `Intent.Types.Net.DomainInterface`, `Intent.Types.Net.ApplicationInterface` and `Intent.Types.Net.BlazorInterface`.
- **`: I{Name}` on implementers** (`Intent.Types.Net.InterfaceImplementation` factory extension): adds the interface to the class or record that another module generates for each implementing element.
- **Designer warnings** for implementers in the Domain, Services and User Interface designers.

## Interfaces

An Interface is modelled in the Domain, Services or User Interface designer. Its attributes, fields and properties become get-only properties, and its operations become methods. An Interface that implements another Interface extends it.

```csharp
public interface IAuditable
{
    DateTime CreatedAt { get; }
    string CreatedBy { get; }
    void Touch();
}
```

Properties are get-only, so a public, private, protected or `init` setter on the implementing type all satisfy them. Collections use `ICollection<T>` for a Domain interface, which matches Domain entities, and `List<T>` elsewhere, which matches DTOs.

### Where an interface is generated

An interface is generated where the types from its designer are generated. Each designer has its own template, which the module installs into that designer's project in the Codebase Structure designer:

| Interface modelled in | Template | Installed into |
| --- | --- | --- |
| Domain | `Intent.Types.Net.DomainInterface` | the Domain project, beside the entities |
| Services | `Intent.Types.Net.ApplicationInterface` | the Application project, beside the DTOs, commands and queries |
| User Interface | `Intent.Types.Net.BlazorInterface` | the `Components` folder of the Blazor project |

If the application has no such project, the template is installed into one of the other two instead, so it is never left unassigned. It generates nothing there unless its designer has Interfaces. To generate a designer's interfaces somewhere else, move its template in the Codebase Structure designer.

To split one designer's interfaces across several places, for example by package, duplicate the template's Template Output and give each copy a **Registration Filter** (on its Template Output Settings) that selects the interfaces it generates, such as `Package.Name == "Shop.Billing"` or `Name.StartsWith("IHas")`. The filter is evaluated against the Interface element. Keep the filters from overlapping: an interface that more than one output accepts is generated in the first one only, with a warning in the Software Factory log. An interface that every output disables or filters out is not generated at all, and no copies of it are made.

An implementer in another project uses the interface where it is generated, and Intent adds the project reference. The designers form layers: Domain, then Services and Eventing, then User Interface. A higher layer can always use a lower layer's interface. For example, a Blazor Server component or contract that implements `ICustomerContact` from the Services designer uses the one in the Application project, just as it uses the Application project's DTOs. Types in the same project share one interface, even when they are generated into different folders.

The module generates a copy of the interface in the implementer's project only when that project can't reference the interface's project:

- **A lower layer implements a higher layer's interface.** For example, a domain entity implements a Services interface, or a Services DTO implements a User Interface interface. The reference would create a cycle.
- **An Eventing contract in another project implements a Services interface.**
- **The project calls the services over HTTP**, as a Blazor WebAssembly or Auto client does. It already gets its own copies of the service contracts, so it gets copies of the interfaces too, including Domain ones.

A copy's namespace and folder include the interface's package name and folders, so copies from different packages don't collide. The leading parts of the package name that repeat the application name are left out. For example, `ICustomerContact` from the `Shop.Services` package, in its `Customers` folder, is copied into a WebAssembly client project under `Services/Customers`, beside the contracts that implement it, in a namespace ending `.Services.Customers`.

### Interfaces across applications

An application that calls another application's services, or subscribes to its messages, generates its own copies of the contracts it uses. This covers service clients, including Dapr service invocation, and integration event subscribers, including Dapr pub/sub. When one of those contracts implements an Interface, the calling application gets its own copy of the interface beside the contract, so the contract compiles without a reference to the other application.

> [!WARNING]
> Don't type a contract's field as an Interface. System.Text.Json, which Dapr and ASP.NET Core use, can't create an interface when it reads a request, response or message, so the call fails at runtime. A contract that *implements* an interface is fine.

### Interfaces that already exist in code

To model an interface that is already written in C# (in a shared library, a NuGet package, or hand-written code) without generating it, right-click the Interface and choose **Use Existing C# Interface**. This applies the `C#` stereotype. Set its **Namespace** to the namespace the interface lives in, and set its **Type** if the C# name differs from the element's name.

An Interface with the `C#` stereotype:

- is not generated, and no copies of it are made;
- is still implemented: each implementer gets `: IFoo` and a `using` for the stereotype's namespace;
- still needs its members modelled, because **Sync Members from Interfaces** copies them to implementers so the generated types satisfy the interface.

The project the implementers are generated into must reference the assembly that holds the interface. The designer warns when the stereotype's Namespace is blank, since the implementers would then have no `using` for it.

### Default interface members

An interface member with the **Default Implementation** stereotype (from Intent.Modelers.Types) is generated as a C# default interface member. The body is yours: it starts as a `NotImplementedException`, and the member's `Body = Mode.Ignore` keeps whatever you write there on every Software Factory run.

```csharp
public interface IAuditable
{
    string CreatedBy { get; }
    DateTime CreatedDate { get; }

    [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
    string DescribeAudit()
    {
        return $"Created by {CreatedBy} on {CreatedDate:yyyy-MM-dd}";
    }
}
```

Implementers don't get a copy of the member, and the out-of-date warning doesn't ask for one. A C# class only reaches a default member through the interface (`((IAuditable)customer).DescribeAudit()`), not as one of its own members.

## Implementers

When an element implements an Interface, its generated type implements the C# interface:

```csharp
public class Customer : IAuditable
{
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; }
    public string Name { get; set; }

    public void Touch() { ... }
}

public record CustomerDto : INamed
{
    public string Name { get; init; }
}
```

The module adds `: IFoo` to the types these templates generate:

| Element | Generated by |
| --- | --- |
| Class | `Intent.Entities` (domain entities) |
| DTO | `Intent.Application.Dtos`, and the Blazor and service-client contract DTOs |
| Command, Query | the MediatR, Mediator and Wolverine command and query models, and the Blazor and service-client contract DTOs |
| Message, Eventing DTO | `Intent.Eventing.Contracts` (integration event messages and DTOs) |
| Component, Contract | the Blazor component code-behind and model definitions |

> [!NOTE]
> Data Contract and Service elements can implement an Interface in the designer, but no `: IFoo` is added to their generated types yet.

Implementers keep their own copies of the interface's members, made by **Sync Members from Interfaces** in Intent.Modelers.Types. Those copies are what the implementing template generates, so the C# type satisfies the interface.

## Designer Warnings

The module adds two warnings to Class, Data Contract, DTO, Command, Query, Service, Message, Eventing DTO, Component and Contract elements:

- **Duplicate members:** the element has two members with the same name (for operations, the same name and parameter types), for example one it declares and one copied from an interface. The generated type can hold only one.
- **Out of date with its interfaces:** a copied member no longer matches the interface member it came from (name, type, collection, nullability, stereotypes or parameters), a member was removed from the interface, or a member of the interface hasn't been copied yet. Right-click the element and choose **Sync Members from Interfaces** to bring it up to date.

An element shows one of these warnings at a time. Fix a duplicate member first; the out-of-date warning appears after it if the element still needs a sync.

These warnings add to the designers' own validation; they don't replace it.

An Interface that uses an existing C# interface also warns when its `C#` stereotype has no Namespace.

## Related Modules

### Intent.Modelers.Types

Defines the Interface element, the Implements association and **Sync Members from Interfaces**. This module generates the code for them.

### [Intent.Entities](https://docs.intentarchitect.com/articles/modules-dotnet/intent-entities/intent-entities.html)

Generates the domain entities that implement Domain interfaces.

### [Intent.Application.Dtos](https://docs.intentarchitect.com/articles/modules-dotnet/intent-application-dtos/intent-application-dtos.html)

Generates the DTOs that implement Services interfaces.
