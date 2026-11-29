# Context: Intent.MediatR.DomainEvents

## Purpose
Generates the MediatR domain event plumbing (notification wrapper, `DomainEventService` dispatch, handler stubs) and the `mediatr-domain-event-handler` AI skill that tells a coding agent how to write a handler body.

## Architectural Decisions
- **The skill template carries the role `AI.Context.Skills.Handler`, not `AI.Context.Skills` (5.4.2).** The EF Core (Order 0), EF Core Repositories (Order 1) and AutoMapper/Mapperly (Order 2) extensions add their Persistence sections to every template found by that role (the AutoMapper and Mapperly extensions skip domain event skills on purpose: a handler returns no DTO, so it gets no Mapping section). With the plain role this skill got no Persistence section, silently. The role is set on the File Template element's Template Settings in the Module Builder designer; the template's `TemplateId` is derived and must not be edited. The EF Core Repositories extension picks its save rule by the substring `DomainEventHandler` in the template id, so the template keeps that name.
- **The skill text is compact, like the command and query handler skills.** It keeps the event-specific rules (the `INotificationHandler<DomainEventNotification<T>>` shape and reading `notification.DomainEvent`, an event that has already happened, no guaranteed handler order, de-duplication on retry, no hand-published domain events) and carries the "Start by reading…" and "Before finishing, review your code against every rule in this skill…" lines. Rejected: the earlier long text with its own persistence and mapping advice, which now comes from the extensions that know the application's stack.

## Invariants & Constraints
- Keep the role `AI.Context.Skills.Handler`. If it reverts, nothing fails: the skill just stops receiving the stack sections.
- The skill is produced only by the Markdown File Builder template. The old static `resources/AISkills/mediatr-domain-event-handler/SKILL.md` was an unreferenced leftover from before that and was deleted (5.4.2-pre.1); do not reintroduce a static copy.

## Module Interactions
- **`Intent.EntityFrameworkCore`, `Intent.EntityFrameworkCore.Repositories`** — append their Persistence sections to this skill by role. `Intent.Application.AutoMapper` and `Intent.Application.Dtos.Mapperly` find it by the same role but skip it (`DomainEventHandler` in the template id).
- **`Intent.Application.Mediator.DomainEvents`** — the same skill for the mediator flavour; it is the reference for this module's text.
- **`Intent.Application.Wolverine.DomainEvents`** — the Wolverine counterpart, adapted for convention-based dispatch.
