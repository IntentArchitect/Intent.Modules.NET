# CONTEXT.md — Intent.Modules.Application.Wolverine.DomainEvents

## Purpose

Generates the `DomainEventService` (dispatches domain events via Wolverine's `IMessageBus`), implicit `{EventName}Handler` stubs for every domain event in the Domain designer, and explicit `DomainEventHandler` classes for handlers modeled in the Services designer.

---

## Key Architectural Decisions

### The `Intent.DomainEvents` dependency is real and harmless (developer decision, 2026-11-26)

The `.imodspec` declares `Intent.DomainEvents`. The Module Builder writes it because the module application has `Intent.DomainEvents` installed for its designer metadata (`includeAssets="designerMetadata"`), so the dependency comes back on every regeneration.

An earlier rule here said this module must never declare that dependency: `Intent.DomainEvents` used to pull in AutoMapper, and Wolverine-only applications without AutoMapper failed at Software Factory time with a `KeyNotFoundException`. That cause is gone. `Intent.DomainEvents` (5.1.x) depends only on `Intent.Common`, `Intent.Common.CSharp`, `Intent.Common.Types`, the Domain and Domain Events designers and RoslynWeaver. The 2026-11-26 module spike ran a Wolverine-only application with it installed and no AutoMapper, and the Software Factory ran clean. The developer chose to keep the dependency and correct the docs, rather than remove the designer metadata from the module application, which could break the model's references to domain event types.

If `Intent.DomainEvents` ever takes on a mapper dependency again, revisit this: the old `KeyNotFoundException` failure would return in Wolverine-only applications.

### Dispatch semantics: `PublishAsync`, not `InvokeAsync`

`DomainEventService` dispatches via `IMessageBus.PublishAsync(domainEvent)`.

- `PublishAsync` is Wolverine's fan-out (pub/sub) semantic — all subscribers receive the event.
- `InvokeAsync` is point-to-point (single handler). It is wrong for domain events, which may have zero or many subscribers.

Do not change the dispatch method.

### Two handler generation modes

**Implicit (`DefaultDomainEventHandler` template):** Iterates `Domain.GetDomainEventModels()` and generates `{EventName}Handler` for every domain event that is NOT already covered by an explicit `DomainEventHandlerModel` in the Services designer. This matches MediatR's default auto-generation behaviour. No Services designer modeling required.

**Explicit (`DomainEventHandler` template):** Iterates `Services.GetDomainEventHandlerModels()` — handler elements explicitly modeled in the Services designer. Supports one handler class with multiple `Handle` overloads for different event types.

The implicit handler is suppressed for any event that has an explicit handler, preventing duplicate handler classes.

### Handler discovery via naming convention

Generated handler classes are discovered by Wolverine's naming convention (class ending in `Handler` or `Consumer`, or method named `Handle`). No `[WolverineHandler]` attribute is needed. This is Wolverine's native pattern — match it exactly.

### Handler stubs use `NotImplementedException` and `[IntentManaged(Body = Mode.Ignore)]`

Generated handler stubs start with `throw new NotImplementedException(...)`. The method body is protected by `[IntentManaged(Body = Mode.Ignore)]` so the developer can fill in the implementation without the SF cycle overwriting it on the next run.

Do not change the merge mode for handler method bodies. Changing to `Mode.Fully` would delete developer-written logic on every SF run.

### `DomainEventService` lifetime is `PerServiceCall` (scoped)

Registered as `PerServiceCall` to align with the unit-of-work pattern used by EF Core and other scoped services. A singleton `DomainEventService` would share state across requests, which is incorrect.

### AI agent skill file mirrors MediatR's, adapted for Wolverine dispatch semantics

`Templates/DomainEventHandlerSkill/DomainEventHandlerSkillTemplatePartial.cs` generates `.agents/skills/wolverine-domain-event-handler/SKILL.md` via a File Template designer element (`Templating Method = Markdown File Builder`, `Role = AI.Context.Skills.Handler`), the same recipe used by `Intent.MediatR.DomainEvents.DomainEventHandlerSkillTemplate`.

The content was rewritten (not copy-pasted) to reflect Wolverine's actual mechanics rather than MediatR's:

- Wolverine discovers handlers by convention (public `Handle` method whose parameter type is the domain event) — there is no `INotificationHandler<T>` marker interface to reference.
- Dispatch flows through `DomainEventService.Publish` → `IMessageBus.PublishAsync`, not a MediatR pipeline.
- Multiple handler classes may react to the same event (pub/sub fan-out) — the skill explicitly warns against assuming single-handler ownership.
- Idempotency guidance calls out Wolverine's at-least-once redelivery assumption explicitly, since Wolverine (unlike in-process MediatR) can durably redeliver messages depending on transport/persistence configuration.

**The role must be `AI.Context.Skills.Handler`, not `AI.Context.Skills`.** The EF Core, EF Core Repositories and AutoMapper/Mapperly extensions find handler skills by that role and add their Persistence sections to them; the AutoMapper and Mapperly extensions skip domain event skills (`DomainEventHandler` in the template id), so there is no Mapping section: a handler returns no DTO. With the plain `AI.Context.Skills` role this skill silently got no Persistence section (fixed in 1.0.1). The EF Core Repositories extension also words the save rule for this skill (call `SaveChangesAsync`, or not when Intent.Eventing.Wolverine's Transactional Outbox is Durable); the skill template itself says nothing about saving. The text is kept as compact as the command and query handler skills, and carries the "Start by reading…" and "Before finishing, review your code against every rule…" lines.

If the MediatR skill template's structure changes (e.g. new sections added upstream), re-derive the Wolverine content from this module's actual dispatch mechanics rather than diffing/copying MediatR's file verbatim — the two transports' handler-discovery and delivery-guarantee models are genuinely different.

---

## Interactions with Other Modules

| Module | Relationship |
|---|---|
| `Intent.Modelers.Domain.Events` | Designer package. Provides the domain event element types the templates read. |
| `Intent.DomainEvents` | Declared dependency. `DomainEventService` implements the interface its `DomainEventServiceInterface` template generates (looked up by role). See the decision above. |
| `Intent.Application.Wolverine` | Sibling module. `DomainEventService` depends on `IMessageBus` which is registered by the core Wolverine module. |
| `Intent.Modelers.Services` | The `.csproj` compiles against 4.0.17 since 2026-12-08, only so it restores beside the Wolverine core's raised reference (NU1605 otherwise). Nothing here uses a newer API, so the module's version and `.imodspec` floor did not move. |

---

## Anti-Patterns

- **Do not use `InvokeAsync` for domain event dispatch.** Domain events are pub/sub; `PublishAsync` is correct.
- **Do not make handler method bodies `[IntentManaged(Body = Mode.Fully)]`.** Developers write business logic in those bodies; overwriting on SF run destroys their work.
