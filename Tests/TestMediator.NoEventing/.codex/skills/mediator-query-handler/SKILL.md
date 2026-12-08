---
name: mediator-query-handler
description: Implements the whole body of a Mediator query handler from the interactions modelled on the query. MUST load before creating, editing or revisiting any query handler e.g. *QueryHandler.cs, and after any Software Factory run that generates a new query handler stub.
template-id: Intent.Application.Mediator.QueryHandlerSkill
contentHash: 46E2B0C6DEE308315224BF824F3C80B73090948AE937ADFEF38C98F7C2050448
---
# Mediator Query Handler

Write the `Handle` body of a query handler. The generator only emits a stub that throws `NotImplementedException`; the associations modelled on the query in the Services designer are the specification.

## Finding the handlers to write

- After every Software Factory run, search the Application project for `*QueryHandler.cs` files whose `Handle` still throws `NotImplementedException`, and write every one.
- When you add, remove, reorder or change an association on a query, update its handler in the same piece of work. No generated file changes, so nothing else will remind you.

## Rules

- Mark `Handle` with `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` when you write its body. Never change its name, return type or parameters, and keep it `async` even when it awaits nothing.
- The handler implements `IQueryHandler<TQuery, TResponse>` from the `Mediator` library and returns `ValueTask<TResponse>`.
- Change only what the task needs. Leave the rest of the file as it is, and keep unrelated refactors out.
- Start by reading the handler, its query and response, the repository interfaces and the domain types it reads.
- Inject only Domain and Application types. No Entity Framework, Dapper, `DbContext`, SQL client or other infrastructure type belongs in a handler.
- Let the domain model drive the code: use its statuses, identities and business terms rather than names of your own.
- Read through repository interfaces. Filter, sort and page in the query the repository runs, never in memory after loading everything. Project to the response in that query when the repository supports it.
- Apply the same business filters and visibility rules as nearby handlers (for example ownership, tenant, status or soft-delete), and load only what the response needs.
- Never aggregate in memory (Count, Sum, GroupBy and the like). Call a repository method that returns the result.
- When a repository method is missing: if a designer will use it, for example mapped from a command or query, model it as a repository operation; otherwise add it by hand to the repository interface and the repository. Name it for the domain intent (`FindByCriteriaAsync`, `GetSummaryAsync`), not for storage, and keep storage details such as includes, joins and SQL out of the handler.
- Look for similar query handlers, repository methods and projections before writing, and follow the nearest one for paging, sorting, the paged result type, mapping and the not-found pattern. Don't invent a new approach where one exists.
- A query changes no state.
- Pass the `cancellationToken` to every async call.
- Private helper methods in the handler are fine when they make filtering or mapping easier to read.
- Before finishing, check that every association modelled on the query is implemented, and review your code against every rule in this skill, the sections below included.

## Read the model first

Load the `exploring-the-model` skill and call `run_designer_query` with `getElementDetails` on the query. Implement its associations in the order the designer shows them; later steps may use earlier results. Re-read them whenever you revisit the handler.

Field mappings are not modelled. Ignore any minimal mapping or missing-mapping warning on an association, and add none: decide which query field filters which attribute, and which attribute fills which response property, by name and meaning. When a name or meaning is ambiguous, check a similar handler before asking.

- Query Entity: load the matching instances through the repository. This is a query's main interaction; shape the response from its result.
- Call Service Operation (Invoke): call the operation through its Application interface. When it targets another query, dispatch it with `Mediator.ISender`.
- Create, Update or Delete Entity, Publish Integration Event, Send Integration Command: unusual on a query. Implement what is modelled and tell the user it is unusual.

## Invoking a generic Query

When the handler invokes a generic Query (one that declares generic types), or a closed use of one (a Query that inherits a generic one with type arguments):

- Send the closed use, such as `GetOrderNameIdentifiedQuery`, through `Mediator.ISender` like any request. Its constructor takes the inherited fields first, then its own; fill them all.
- Never send the generic request itself, even with the type arguments the invocation carries (`IdentifiedQuery<GetOrderNameQuery, string>`). It isn't a Mediator message: a typed `Send` doesn't compile, and sending it as an `object` fails with `InvalidMessageException`. If there is no closed use for those arguments, tell the user one needs modelling.

## Implementing a generic Query and its closed uses

- A generic Query's handler is an abstract base class with a `protected` constructor and a `protected` `Handle`. Write the logic every closed use shares there.
- Each closed use's handler subclasses it. When you add a dependency to the base handler's constructor, give every closed use's handler a constructor that takes it and passes it on, such as `public GetOrderNameIdentifiedQueryHandler(ISender sender) : base(sender)`.
- A closed use's `Handle` starts as `return await base.Handle(request, cancellationToken);`. Use the closed use's own fields before or after that call.

## Persistence (EF Core)

- `Include` and `ThenInclude` are Infrastructure-only. Owned children load with their parent, and lazy loading with proxies is enabled, so navigation properties load when accessed. If that would mean many lazy loads, move the loading into a repository method.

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
