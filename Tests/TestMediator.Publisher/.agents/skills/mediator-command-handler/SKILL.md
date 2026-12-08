---
name: mediator-command-handler
description: Implements the whole body of a Mediator command handler from the interactions modelled on the command. MUST load before creating, editing or revisiting any command handler e.g. *CommandHandler.cs, and after any Software Factory run that generates a new command handler stub.
template-id: Intent.Application.Mediator.CommandHandlerSkill
contentHash: B5FCBA6A5BEDEDCA6E3EBA0EE45B165E6BB74C3ACA4A30B97C6350C375AB45C4
---
# Mediator Command Handler

Write the `Handle` body of a command handler. The generator only emits a stub that throws `NotImplementedException`; the associations modelled on the command in the Services designer are the specification.

## Finding the handlers to write

- After every Software Factory run, search the Application project for `*CommandHandler.cs` files whose `Handle` still throws `NotImplementedException`, and write every one.
- When you add, remove, reorder or change an association on a command, update its handler in the same piece of work. No generated file changes, so nothing else will remind you.

## Rules

- Mark `Handle` with `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` when you write its body. Never change its name, return type or parameters, and keep it `async` even when it awaits nothing.
- The handler implements `ICommandHandler<TCommand, TResponse>` from the `Mediator` library and returns `ValueTask<TResponse>`. A command with no response returns `ValueTask<Unit>` and ends every normal path with `return Unit.Value;`.
- Change only what the task needs. Leave the rest of the file as it is, and keep unrelated refactors out.
- Start by reading the handler, its command, response and validator, the repository interfaces and the domain types it touches.
- Inject only Domain and Application types. No Entity Framework, Dapper, `DbContext`, SQL client or other infrastructure type belongs in a handler.
- Let the domain model drive the code: use its aggregates, value objects, statuses and business terms rather than names of your own.
- Load aggregates through their repository interface and change them through their domain behaviour, not by setting state ad hoc. Put durable business rules on the entity or a domain service when nearby code does that. Let entities raise domain events themselves; never dispatch one by hand.
- Before changing state, check what nearby handlers check: that the entity exists, and that the caller may act on it (ownership, eligibility, status).
- Look for similar handlers, repository methods and domain operations before writing, and follow the nearest similar handler for result types, error handling and the not-found pattern. Don't invent a new result or exception style where one exists.
- Never aggregate in memory (Count, Sum, GroupBy and the like). Call a repository method that returns the result.
- When a repository method is missing: if a designer will use it, for example mapped from a command or query, model it as a repository operation; otherwise add it by hand to the repository interface and the repository. Name it for the domain intent (`FindByIdAsync`, `ExistsBy…Async`), not for storage, and keep storage details such as includes, joins and SQL out of the handler.
- Publish or send messages only through the message bus (usually `IMessageBus`). The pipeline flushes it after the unit of work commits, so never flush it yourself and add no transaction or outbox code.
- Pass the `cancellationToken` to every async call.
- Private helper methods in the handler are fine when they make the flow easier to read.
- Before finishing, check that every association modelled on the command is implemented and a command with no response returns `Unit.Value`, and review your code against every rule in this skill, the sections below included.

## Read the model first

Load the `exploring-the-model` skill and call `run_designer_query` with `getElementDetails` on the command. Implement its associations in the order the designer shows them; later steps may use what earlier ones loaded or created. Re-read them whenever you revisit the handler.

Field mappings are not modelled. Ignore any minimal mapping or missing-mapping warning on an association, and add none: decide which command field fills which attribute, constructor argument or message property by name and meaning. When a name or meaning is ambiguous, check a similar handler before asking.

- Create Entity: construct the entity through its constructor or factory with the matching command fields, and add it through its repository.
- Update Entity: load it by the identity on the command, fail with the not-found pattern when it is missing, then apply the command's fields, through domain methods where they exist.
- Delete Entity: load it by the identity on the command, fail with the not-found pattern when it is missing, then remove it through the repository.
- Query Entity: load the matching instances through the repository for the steps that follow.
- Call Service Operation (Invoke): call the operation through its Application interface. When it targets a command or query, dispatch it with `Mediator.ISender`.
- Publish Integration Event or Send Integration Command: populate every property of the message from the command and earlier results, then publish or send it through the message bus.

## Invoking a generic Command or Query

When the handler invokes a generic Command or Query (one that declares generic types), or a closed use of one (a Command or Query that inherits a generic one with type arguments):

- Send the closed use, such as `ShipOrderIdentifiedCommand`, through `Mediator.ISender` like any request. Its constructor takes the inherited fields first, then its own; fill them all.
- Never send the generic request itself, even with the type arguments the invocation carries (`IdentifiedCommand<ShipOrderCommand, bool>`). It isn't a Mediator message: a typed `Send` doesn't compile, and sending it as an `object` fails with `InvalidMessageException`. If there is no closed use for those arguments, tell the user one needs modelling.

## Implementing a generic Command and its closed uses

- A generic Command's handler is an abstract base class with a `protected` constructor and a `protected` `Handle`. Write the logic every closed use shares there.
- Each closed use's handler subclasses it. When you add a dependency to the base handler's constructor, give every closed use's handler a constructor that takes it and passes it on, such as `public ShipOrderIdentifiedCommandHandler(ISender sender) : base(sender)`.
- A closed use's `Handle` starts as `return await base.Handle(request, cancellationToken);`. Use the closed use's own fields before or after that call.

## Validator

Every command has a generated validator (`*CommandValidator.cs`), and its rules are also yours to write. The generator emits only the rules modelled explicitly on the command's fields, plus `NotNull`, enum and nested DTO checks. It does not reliably derive rules from the entities the command touches, so write them when you write the handler.

- Load the `fluent-validation-custom-validation` skill before editing the validator, and follow its rules.
- Write the rules in `ConfigureValidationRules`. Derive them from the entity the command creates or updates, found through the Create Entity and Update Entity associations, and match each command field to an entity attribute by name and meaning, as for the handler.
- Take each rule from evidence on that entity: required attributes, maximum lengths, numeric ranges, formats such as email or regular expressions, and unique indexes. The evidence is the entity itself, its Domain Constraints stereotypes, and its persistence configuration (for example `IsRequired`, `HasMaxLength` or a unique `HasIndex`). Do not invent rules the entity does not carry.
- Check uniqueness with `MustAsync` through a repository abstraction, e.g. an `ExistsBy...Async` method, extending the repository if the method is missing. For an Update Entity command, exclude the entity being updated from the check.
- Keep the rules that are already generated, and do not add a second rule for a field that one of them already covers.
- ALWAYS, when you add rules, put `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` on `ConfigureValidationRules` so regeneration keeps them. From then on the generator no longer updates that method, so when you revisit the command, also re-read the validation stereotypes on its fields and bring the rules in line.
- A command that only deletes or calls other operations usually needs no rules beyond the generated ones. Leave its validator as generated.
- Before finishing, check that every rule in the validator is traceable to the target entity or a field stereotype.

## Persistence (EF Core)

- `Include` and `ThenInclude` are Infrastructure-only. Owned children load with their parent, and lazy loading with proxies is enabled, so navigation properties load when accessed. If that would mean many lazy loads, move the loading into a repository method.
- Do not call `SaveChangesAsync`: the pipeline's unit of work commits after the handler. Call it, once and before returning, only when the handler returns a value the database generates, such as a new Id, a row version or a computed column. If unsure, leave it out, and remove any call you find that isn't needed.
- Do not call the repository's `Update`. EF tracks the entities it loaded, so changing their properties is enough. Call `Add` or `Remove` only to insert or delete, and remove any `Update` call you find on an entity loaded from a repository.

## Mapping (AutoMapper)

- Return entity-shaped `*Dto` types through AutoMapper, not `new XxxDto { … }`: use the generated `MapToXxxDto(_mapper)` and `MapToXxxDtoList(_mapper)` extensions where they exist, otherwise `Map` or `ProjectTo`. Before you use a mapping, find its `CreateMap<TEntity, TDto>()`: a generated DTO has it in its `<Dto>Profile` class under `Mappings/<Aggregate>/`, anything else in another `Profile` class. A `ProjectTo` call that compiles, or a mapping for another type, does not prove it exists. If there is none, add a profile, nested mappings included, as `Mappings/<Aggregate>/<Entity>DtoProfile.cs` in the Application project, and never map a DTO a second time. Profiles are found by assembly scanning, so leave the AutoMapper registration alone.
- Build a DTO by hand only when it is not entity-shaped, an aggregation for example, and say why in a comment. A missing mapping is not a reason: add it.

**Example**
```csharp
// Generated DTO: Mappings/Customers/CustomerDtoProfile.cs holds the profile and MapToCustomerDto
return customer.MapToCustomerDto(_mapper);

// No mapping yet: Mappings/Customers/CustomerSummaryDtoProfile.cs
public class CustomerSummaryDtoProfile : Profile
{
    public CustomerSummaryDtoProfile() => CreateMap<Customer, CustomerSummaryDto>();
}
```
