---
name: wolverine-domain-event-handler
description: Implements business logic in Wolverine domain event handler Handle methods, the follow-up work a domain event triggers. MUST load before creating, editing or revisiting any domain event handler e.g. *DomainEventHandler.cs or *Handler.cs with a Handle method taking a domain event, and after any Software Factory run that generates a new domain event handler stub.
template-id: Intent.Application.Wolverine.DomainEvents.DomainEventHandlerSkill
contentHash: 01D8999ED6B49993E3A896C0F59BFE07B76FD7CAEA18C5C51D4634E982A17D6B
---
# Wolverine Domain Event Handler

Fill in the `Handle` method of an existing domain event handler. Its signature is generated; only the body is yours.

## Rules

- Mark `Handle` with `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` when you write its body.
- Wolverine handlers are plain classes found by naming convention: a public `Handle` method whose first parameter is the domain event. Never make one implement a handler interface, and never change the method's name or the event parameter.
- The event has already happened: react to it, and do not move the original command's decision into the handler. `DomainEventService` publishes it with `IMessageBus.PublishAsync`, so several handlers can handle one event; do not assume yours is the only one.
- Change only what the task needs. Leave the rest of the file as it is, and keep unrelated refactors out.
- Start by reading the handler, the domain event it handles, the aggregate that raises it, the repository interfaces and the domain types it touches, and work out the intended flow from their names and from nearby handlers.
- Inject only Domain and Application types. No Entity Framework, Dapper, `DbContext`, SQL client or other infrastructure type belongs in a handler.
- Let the domain model drive the code: use its aggregates, value objects, statuses and business terms rather than names of your own.
- Load aggregates through their repository interface and change them through their domain behaviour. Put durable business rules on the entity or a domain service when nearby code does that. Never publish a domain event by hand.
- Look for similar handlers, repository methods and domain operations before writing, and follow the nearest one for error handling and for stale events or missing data. Don't invent a new result or exception style where one exists.
- Treat delivery as at-least-once: Wolverine can invoke a handler again after a retry or redelivery. Before adding a durable side effect, follow the nearest handler's de-duplication (natural keys, processed-event checks, `AddIfNotExistsAsync`), never an in-memory one.
- Never aggregate in memory (Count, Sum, GroupBy and the like). Call a repository method that returns the result.
- When a repository method is missing: if a designer will use it, for example mapped from a command or query, model it as a repository operation; otherwise add it by hand to the repository interface and the repository. Name it for the domain intent (`FindByIdAsync`, `ExistsBy…Async`), not for storage, and keep storage details such as includes, joins and SQL out of the handler.
- Publish or send integration messages only through the message bus (usually `IMessageBus`), never a broker client, and add no outbox code yourself.
- Pass the `cancellationToken` to every async call.
- Private helper methods in the handler are fine when they make the flow easier to read.
- Before finishing, review your code against every rule in this skill, the sections below included.

## Persistence (EF Core)

- `Include` and `ThenInclude` are Infrastructure-only. Owned children load with their parent, and lazy loading with proxies is enabled, so navigation properties load when accessed. If that would mean many lazy loads, move the loading into a repository method.
- Call `SaveChangesAsync` yourself, once, after the handler's last change: Wolverine runs the handler in its own scope, outside any unit of work, so nothing else saves.
- Do not call the repository's `Update`. EF tracks the entities it loaded, so changing their properties is enough. Call `Add` or `Remove` only to insert or delete, and remove any `Update` call you find on an entity loaded from a repository.
