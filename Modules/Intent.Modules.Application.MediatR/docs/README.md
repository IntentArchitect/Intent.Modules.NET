# Intent.Application.MediatR

This Intent Architect module realizes a CQRS design pattern using MediatR, for Service's modeled in the Services Designer using the CQRS paradigm.

CQRS (Command Query Responsibility Segregation) using MediatR is a software design pattern and library combination that separates read and write operations in an application. MediatR serves as the Mediator, handling commands and queries, and routing them to their respective command and query handlers. Commands represent intentions to change the application's state, while queries retrieve data without making modifications. This approach promotes separation of concerns, scalability, and testability, allowing for clearer codebases and aligning well with Domain-Driven Design principles, ultimately resulting in more maintainable and efficient applications.

This module produces the following artifacts:

- **Command Interface** - `ICommand` interface for identifying commands.
- **Query Interface**- `IQuery` interface for identifying querys.
- **Commands** - Classes representing all the modelled `Command`s.
- **CommandHandlers** - MediatR request handlers for all the modelled `Command`s
- **Querys**- Classes representing all the modelled `Query`s.
- **QueryHandlers** - MediatR request handlers for all the modelled `Query`s

## CQRS Paradigm

**Intent.Application.MediatR** implements the **CQRS Paradigm** (Command Query Responsibility Segregation), which:

- Separates read and write responsibilities into distinct models optimized for their respective purposes
- Models each operation as a discrete request/response object (use case-centric)
- Enables specialized pipeline behaviors (validation, logging, transactions)
- Provides loose coupling through the mediator pattern
- Ideal for systems with complex requirements or high scalability demands

This paradigm is appropriate when:
- Your operations benefit from independent optimization and pipeline behaviors
- You want strict separation between commands and queries
- Individual operations have complex, distinct concerns
- You require loose coupling via the mediator pattern

## Alternative Paradigm: Traditional Application Services

The **Traditional Service Paradigm** is available through the `Intent.Application.ServiceImplementations` module and:

- Combines read and write logic into a single service
- Uses a unified data model and service structure
- Groups operations naturally by business capability
- Simplifies development with a traditional object-oriented approach
- Common in systems with straightforward requirements or minimal scalability concerns

This paradigm is appropriate when:
- Your domain model and service structure are naturally unified
- Operations are grouped by business capability
- You prefer a class-based approach with methods
- Your team is familiar with traditional service-oriented patterns

## CQRS Settings

### CQRS Settings - Consolidate Command/Query associated files into single file

When set to `disabled` (the default), each command/query is generated into its own sub-folder with its handler and validator (when applicable) alongside it in the same sub-folder.

![File view when consolidation disabled](images/cqrs-consolidate-disabled.png)

When set to `enabled`, commands and queries no longer have their own sub-folders and files which used to be generated alongside them are now instead generated into the handler/command file itself.

![File view when consolidation enabled](images/cqrs-consolidate-enabled.png)

## Examples

This module consumes:

![CQRTS Modelling](images/cqrs-modeling.png)

And produce artifacts similar to:

### Command Example

```csharp
public class CreateCustomerCommand : IRequest<Guid>, ICommand
{
    public CreateCustomerCommand(string name, string surname, string email)
    {
        Name = name;
        Surname = surname;
        Email = email;
    }

    public string Name { get; set; }
    public string Surname { get; set; }
    public string Email { get; set; }
}
```

### CommandHandler Example

```csharp
public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, Guid>
{

    public async Task<Guid> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        ...
    }
}

```

The `[IntentManaged]` attribute on `Handle` depends on whether a module implements handler bodies from the model:

- With `Intent.Application.MediatR.CRUD` or `Intent.Application.CQRS.CRUD` installed: handlers the CRUD module implements are `[IntentManaged(Mode.Fully, Body = Mode.Fully)]`, and the rest are `[IntentManaged(Mode.Fully, Body = Mode.Merge)]` with a TODO and `throw new NotImplementedException()` stub. To customise a handler, change it to `Body = Mode.Ignore` first. After that, model changes no longer update its body.
- Without either: `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` from the first run, as nothing can implement the body. It starts as the same stub and is entirely yours.

An existing `Body = Mode.Ignore` is never switched back automatically, so installing a CRUD module later does not implement handlers generated without one. Change a handler to `Body = Mode.Fully` when you want CRUD to implement it.

The `mediatr-command-handler` and `mediatr-query-handler` AI skills generated by this module tell coding agents to switch a body to `Mode.Ignore` before changing it.

### AI skills

The two skills hold the rules for writing a handler body: the `Mode.Ignore` rule above, reading the handler, its request and the domain types first, changing only what the task needs, Domain and Application dependencies only, using the domain model's terms, loading through repositories and changing aggregates through domain behaviour, finding and following the nearest similar handler, no in-memory aggregation, the `cancellationToken`, for commands checking that the entity exists and the caller may act on it, and, for queries, applying the same business filters and visibility rules as nearby handlers, filtering and paging in the repository query and changing no state, and a final review against every rule. Other installed modules add their own sections, for example EF Core persistence from `Intent.EntityFrameworkCore.Repositories` and mapping from `Intent.Application.AutoMapper`.
For more information on MediatR, check out their [official GitHub](https://github.com/jbogard/MediatR/).

## Generic Commands and Queries

A Command or Query can declare generic types (**Add Generic Type**), as a DTO or Operation can. A Command or Query that inherits a generic one of the same kind, with every type argument set, is a *closed use* of it (**New Inheritance**). For example, `IdentifiedCommand<T, R> : R` with `Command : T` and `Id : guid`, and its closed use `ShipOrderIdentifiedCommand : bool` inheriting `IdentifiedCommand<ShipOrderCommand, bool>`, generate:

```csharp
public class IdentifiedCommand<T, R>
    where T : IRequest<R>
{
    public IdentifiedCommand(T command, Guid id) { ... }
    public T Command { get; set; }
    public Guid Id { get; set; }
}

public abstract class IdentifiedCommandHandler<T, R>
    where T : IRequest<R>
{
    protected IdentifiedCommandHandler(ISender sender) { ... }
    protected async Task<R> Handle(IdentifiedCommand<T, R> request, CancellationToken cancellationToken) { ... }
}

public class ShipOrderIdentifiedCommand : IdentifiedCommand<ShipOrderCommand, bool>, IRequest<bool>, ICommand
{
    public ShipOrderIdentifiedCommand(ShipOrderCommand command, Guid id) : base(command, id) { }
}

public class ShipOrderIdentifiedCommandHandler : IdentifiedCommandHandler<ShipOrderCommand, bool>, IRequestHandler<ShipOrderIdentifiedCommand, bool>
{
    public ShipOrderIdentifiedCommandHandler(ISender sender) : base(sender) { }

    [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
    public async Task<bool> Handle(ShipOrderIdentifiedCommand request, CancellationToken cancellationToken)
    {
        return await base.Handle(request, cancellationToken);
    }
}
```

- **Only closed uses are MediatR requests.** The generic Command and its handler carry no MediatR interface; each closed use is a request of its own, handled by its own handler. So any number of closed uses can share the same type arguments, and callers send a closed use: `await sender.Send(new ShipOrderIdentifiedCommand(command, id))`. Sending the generic request itself, `new IdentifiedCommand<ShipOrderCommand, bool>(...)`, doesn't compile.
- **Constraints by convention.** A generic parameter that types a single-valued property is treated as the wrapped request and constrained to `IRequest<R>` (`IRequest` when the wrapper returns nothing), so the open handler can send it. Every other generic parameter, including one that types a collection, is unconstrained, so an open handler that sends a collection's items sends each as an `object`. The convention misreads a single-valued data payload: `SetSettingCommand<T>` with `Value : T` gets `where T : IRequest`, which compiles but can only be closed with a request type.
- **Handlers.** The open handler is an `abstract` base class with a `protected` constructor and a `protected` `Handle`; its body is written like any other handler's, and holds the logic every closed use shares. The closed use's `Handle` starts as `return await base.Handle(...)`, and its body is yours, like any other handler's (`Body = Mode.Ignore`): it is where the closed use's own fields, such as a `RequestedBy` the base doesn't have, can be used before or after the call. Its constructor is Merge mode: when the open handler takes dependencies, add them to every closed handler's constructor and pass them to `base(...)`; that survives regeneration.
- **Validators.** The generic Command gets a generic validator for its own fields. A closed use's validator starts with `Include(new IdentifiedCommandValidator<ShipOrderCommand, bool>(...))`, so sending the closed use validates the inherited fields too.
- **The designer warns** about inheritance this module can't generate yet (inheriting a Command or Query that has no generic types, a Command or Query that inherits a generic one but declares generic types of its own, and chained inheritance), and about invoking a generic Command or Query itself rather than a closed use of it.
- **Invoking one from another element** is written by the agent, not generated; the `mediatr-command-handler` and `mediatr-query-handler` skills say how: send the closed use, filling its inherited fields.
- **Not yet supported:** exposing a generic Command or Query, or a closed use, as an HTTP endpoint.

A Command or Query marked abstract generates an abstract class.

## Property default values

When designing in the Intent Architect Services designer, Commands can be created with properties, and these properties can have default values. When a default value is supplied, it will be used in the constructor of the Command, provided the property is _not proceeded by another property which does not have a default value._.

In the below example, in the Service designer, the _name_ property was set with a default value, however it is not being used in the constructor. This is due to the fact there are properties proceeding it which do not have a default value.

```csharp
public class CreateCustomerCommand : IRequest<Guid>, ICommand
{
    public CreateCustomerCommand(string? name, string surname, string email)
    {
        Name = name;
        Surname = surname;
        Email = email;
    }

    public string? Name { get; set; }
    public string Surname { get; set; }
    public string Email { get; set; }
}
```

To ensure the default is set, in the Intent Architect Services designer the _name_ property should be moved to after all properties without a default value, which will then result in the following code:

```csharp
public class CreateCustomerCommand : IRequest<Guid>, ICommand
{
    public CreateCustomerCommand(string surname, string email, string? name = "my default value")
    {
        Surname = surname;
        Email = email;
        Name = name;
    }

    public string Surname { get; set; }
    public string Email { get; set; }
    public string? Name { get; set; }
}
```

This module adds a Services designer warning on any Command or Query whose properties are ordered this way (the Software Factory can still be executed). The same rule applies to Queries.

## Commercial License Options

Starting with **MediatR v13.0**, a [commercial license](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/) is required. All versions prior to v13.0 remain free to use.

From version `4.5.0+` of `Intent.Application.MediatR`, you can control which version is used via the `Use Pre-Commercial Version` application setting:

![Pre-commercial Version](images/license.png)

- **Enabled** : Locks MediatR to the last free version (pre-commercial).
- **Disabled** : Uses the latest **commercial edition**.

> [!WARNING]  
> If you choose to use a commercial version, you must obtain and configure a valid license key.  
> License keys can be requested following the instructions in [Jimmy Bogard's article](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/).  

Keys should be configured in your `appsettings.json` under:

``` json
{
  "MediatR": {
    "LicenseKey": "<your-license-key>"
  }
}
```

Alternatively, you can set it as an environment variable:

```
 MediatR__LicenseKey=<your-license-key>
```
