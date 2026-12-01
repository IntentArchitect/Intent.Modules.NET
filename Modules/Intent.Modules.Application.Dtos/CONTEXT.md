# Context: Intent.Application.Dtos

## Purpose
Generates the C# DTO classes/records and contract enums for the Services designer's DTOs. The DTO Settings group
(class/record, Property Setter Accessibility, Sealed, Static Factory Method) shapes how each DTO is constructed.

## Architectural Decisions
- **The default value order warning lives here.** `designers/DTO Services Extensions` holds a DTO Element Extension
  whose Extension Settings › Validate Function warns when a field without a default value follows one with a default
  value. The DTO template's protected constructor and static `Create` method silently drop any default that is not
  part of the trailing run (`ShouldSetDefaultValue`), so the warning belongs with the template that drops it.
  Rejected: leaving it in `Intent.Modelers.Services` (its home until 4.0.16). There it read this module's settings by
  GUID and fired in applications without this module.
- **The check runs only when a constructor or `Create` method gets parameters.** It is skipped when Property Setter
  Accessibility is public, init or unset, and either Static Factory Method is off or the DTO is abstract. The
  template sets defaults with property initialisers in that case, and ordering doesn't matter. This mirrors
  `IsNonPublicPropertyAccessors()` and `!Model.IsAbstract && StaticFactoryMethod()` in `DtoModelTemplatePartial`.
  Static Factory Method counts as on only for the value `true`, matching the C# `bool.TryParse`. The previous gate
  in the designer module warned on abstract DTOs and treated an unset accessibility as non-public. If the template's
  conditions change, change the script's gate with them.

## Invariants & Constraints
- The script reads DTO Settings fields by id (`aac8a446-…` group, `1b43bdbc-…` accessibility, `c2df571f-…` static
  factory). Never delete and recreate those settings fields.
- The script checks only the DTO's own fields. The template orders constructor parameters with
  `GetFieldsHierarchally` (inherited fields first), so an ordering problem that spans a base DTO isn't flagged.

- **A DTO field can be a Domain `Data Contract`** (4.6.3). Intent.Modelers.Services 4.1.0 lets DTO-Fields (so DTO,
  Command and Query properties) target the `[Data Transfer Type]` trait, which only Data Contract implements. The DTO
  template registers `TemplateRoles.Domain.DataContract` as a type source beside `Domain.Enum`, and so do the
  Command/Query, handler, controller, endpoint, function and service templates that print these types.
- **Surfaces that skip a Data Contract field (deferred, decided 2026-11-27).** These test `IsDTOModel()` and silently
  ignore a Data Contract, without failing: FluentValidation (no nested `SetValidator`), the HttpClient GET query-string
  expansion (falls back to `ToString()`), client-side DTO contracts for HttpClients and Blazor (they copy DTOs only, so
  a client has no Data Contract type), gRPC proto messages and HotChocolate GraphQL types.
- **CRUD auto-implementation (opt-in) and Data Contract fields, tested 2026-12-01 in a DcCrud test app.** Mapping a
  whole Data Contract field onto a Data Contract parameter generated `new Address(street: default, ...)` and dropped
  the value; Intent.Application.DomainInteractions 1.3.2 now passes it through (`request.Address`). Still open, by
  design or upstream: the designer can't map a Data Contract source attribute by attribute (no mappable children), a
  Query or Operation returning a Data Contract gets a TODO stub (no result mapping), and the CRUD accelerator leaves an
  inherited Data Contract attribute (e.g. `ContactPoint.Label`) as `default`. A DTO field mapped from a Domain
  operation that returns the Data Contract (`GetBillingAddress()`) works through AutoMapper.
- **Not covered, and does not compile (found in review 2026-12-01):** Intent.Eventing.MassTransit.RequestResponse's
  `MapperRequestMessage` / `MapperResponseMessage` register no Domain type sources (not even `Domain.Enum`), so a
  Message Triggered Command or Query with a Data Contract field prints a bare type name. Left out because that module
  already has the same gap for Domain enums; fix both together if anyone models it.
- **A Data Contract-typed Command field can't be mapped in a Domain Interaction (found 2026-11-29).** The Services
  designer's entity-action mappings (Intent.Modelers.Services.DomainInteractions) treat a Data Contract as a branch on
  both sides: a target parameter of that type isn't mappable as a whole ("has mapping(s) but is not mappable"), and a
  source field of that type has no mappable children. So such a field can't feed a Domain operation either whole or
  attribute by attribute, and the target lists only the contract's own attributes, not inherited ones. Generation of
  the field itself is fine. **Accepted as is (user decision 2026-12-01):** new applications don't get the CRUD modules
  by default and mapping code is written by AI agents, so the handler passes the value through (in the owning
  application it is already the Domain type) or converts it, in code. Only an application that opts into deterministic
  CRUD / Domain Interactions generation is affected; changing the mapping settings is not planned.
- **Data Contract fields are a brownfield accommodation** (user decision 2026-12-01). They exist so an existing
  system whose DTOs, Commands or Queries already expose a Domain type can be modelled as it is; the designer modules'
  AI rules tell modelling agents not to use them in new designs. This module only has to resolve the type correctly.

## Module Interactions
- **Intent.Modelers.Services**: floor 4.0.17 (written against `4.0.17-pre.2`), the first version without its own copy
  of this check. Its `<interoperability>` updates this module to 4.6.2 in return. Lowering either side lets an
  application run both copies (a duplicate warning) or neither.
