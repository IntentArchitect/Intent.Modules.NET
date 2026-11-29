---
name: mediatr-domain-event-handler
description: Implements business logic in MediatR domain event handler Handle methods, the follow-up work a domain event triggers. MUST load before creating, editing or revisiting any domain event handler e.g. *DomainEventHandler.cs or *Handler.cs implementing INotificationHandler, and after any Software Factory run that generates a new domain event handler stub.
template-id: Intent.MediatR.DomainEvents.DomainEventHandlerSkill
contentHash: 85531E26EF1F70998498972E99C42B0792D43CB73363C4B79F42987E5E790FC3
---
# MediatR Domain Event Handler

Fill in the `Handle` method of an existing domain event handler. Its signature is generated; only the body is yours.

## Rules

- Mark `Handle` with `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` when you write its body.
- The handler implements `INotificationHandler<DomainEventNotification<TDomainEvent>>` once per handled event. Never change the interface, the method signature or the notification type; read the event from `notification.DomainEvent`.
- The event has already happened: react to it, and do not move the original command's decision into the handler. Several handlers can handle one event, in no guaranteed order, and one that throws stops the rest and fails the save.
- Change only what the task needs. Leave the rest of the file as it is, and keep unrelated refactors out.
- Start by reading the handler, the domain event it handles, the aggregate that raises it, the repository interfaces and the domain types it touches, and work out the intended flow from their names and from nearby handlers.
- Inject only Domain and Application types. No Entity Framework, Dapper, `DbContext`, SQL client or other infrastructure type belongs in a handler.
- Let the domain model drive the code: use its aggregates, value objects, statuses and business terms rather than names of your own.
- Load aggregates through their repository interface and change them through their domain behaviour. Put durable business rules on the entity or a domain service when nearby code does that. Never publish a domain event by hand.
- Look for similar handlers, repository methods and domain operations before writing, and follow the nearest one for error handling and for stale events or missing data. Don't invent a new result or exception style where one exists.
- A handler can run again when the work that raised the event is retried. Before adding a durable side effect, follow the nearest handler's de-duplication (natural keys, processed-event checks, `AddIfNotExistsAsync`), never an in-memory one.
- Never aggregate in memory (Count, Sum, GroupBy and the like). Call a repository method that returns the result.
- When a repository method is missing: if a designer will use it, for example mapped from a command or query, model it as a repository operation; otherwise add it by hand to the repository interface and the repository. Name it for the domain intent (`FindByIdAsync`, `ExistsBy…Async`), not for storage, and keep storage details such as includes, joins and SQL out of the handler.
- Publish or send integration messages only through the message bus (usually `IMessageBus`), never a broker client, and never flush it or add outbox code yourself.
- Pass the `cancellationToken` to every async call.
- Private helper methods in the handler are fine when they make the flow easier to read.
- Before finishing, review your code against every rule in this skill, the sections below included.

## Persistence (EF Core)

- `Include` and `ThenInclude` are Infrastructure-only. Owned children load with their parent, and lazy loading with proxies is enabled, so navigation properties load when accessed. If that would mean many lazy loads, move the loading into a repository method.
- Do not call `SaveChangesAsync`: the handler runs inside the save that raised the event, and that save writes your changes too. Remove any such call you find in a handler you review.
- Do not call the repository's `Update`. EF tracks the entities it loaded, so changing their properties is enough. Call `Add` or `Remove` only to insert or delete, and remove any `Update` call you find on an entity loaded from a repository.
