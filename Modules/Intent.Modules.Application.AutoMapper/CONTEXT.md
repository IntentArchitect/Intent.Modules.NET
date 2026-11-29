# Context: Intent.Application.AutoMapper

## Purpose

Generates AutoMapper `Profile` mappings for DTOs mapped from domain entities, and the AutoMapper registration. It also
adds a mapping section to the AI handler skills that other modules generate.

## Architectural Decisions

- **AI skill guidance is a "Mapping (AutoMapper)" section, at Order 2.** `AISkillsExtension` appends it to every
  `AI.Context.Skills.Handler` skill with `WithSection`. Order 2 puts it after the "Persistence (EF Core)" section that
  `Intent.EntityFrameworkCore` (Order 0) and `Intent.EntityFrameworkCore.Repositories` (Order 1) write, which reads
  as load, change, then map. `Intent.Application.Dtos.Mapperly` uses the same order and the same section shape.
- **Domain event handler skills are skipped (5.4.1-pre.1).** The extension leaves out any skill whose template id
  contains `DomainEventHandler`. A domain event handler returns no DTO, so "return entity-shaped `*Dto` types through
  AutoMapper" was guidance for something it never does. Recognised by template id, like the other skill-kind checks
  (see `Intent.EntityFrameworkCore.Repositories`). Rejected: skipping by role, since domain event skills share the
  handler role.
- **Two rules and one short example (5.4.1).** The section says to map entity-shaped DTOs through AutoMapper and add a
  missing profile as `Mappings/<Aggregate>/<Entity>DtoProfile.cs`, and to build a DTO by hand only when it is not
  entity-shaped, with a comment saying why. The long example and the "cite file path and excerpt" procedure were
  removed: the evaluated text without them produced the same mappings. The reasoning is recorded in
  `Intent.Application.MediatR`'s `CONTEXT.md`, "Handler skills: trimmed text, no pointer rule".
- **The rule text and the example follow the Profile Location setting (5.4.1).** `AISkillsExtension` reads
  `Settings.GetAutoMapperSettings().ProfileLocation().IsProfileSeparate()` once and wraps it as `profileInDto = !…`,
  so only an explicit `profile-separate` changes the wording and an unset setting falls back to the documented
  default, `profile-in-dto`. With `profile-in-dto` (the module's default) a generated DTO declares its mapping in `IMapFrom<>` + `Mapping(Profile)`; with `profile-separate` it
  lives in a generated `Mappings/<Folder>/<Dto>Profile.cs`, next to the `MapToXxxDto` extensions. One fixed example
  was wrong for whichever setting it did not describe, so an agent following it would look for a mapping in the wrong
  place and could add a duplicate. Rejected: describing both layouts in every skill, which costs tokens for the layout
  the application does not use. `MapToXxxDto(_mapper)` exists in both modes, so that line is shared.
- **The section goes to every handler skill, queries included,** because queries return DTOs too.
