# Context: Intent.Modules.Application.Cqrs.Shared

## Purpose

A shared source project (`.shproj` / `.projitems`, not a module) holding the code that generates generic Commands and
Queries (`IdentifiedCommand<T, R>`) and their closed uses (`ShipOrderIdentifiedCommand` inheriting
`IdentifiedCommand<ShipOrderCommand, bool>`). It is compiled into every module that generates or validates them:

| Importer | Constraint rule it passes |
|---|---|
| `Intent.Application.MediatR`, `Intent.Application.MediatR.FluentValidation` | `CqrsGenericConstraintRules.MediatR` (`IRequest<R>` / `IRequest`) |
| `Intent.Application.Mediator`, `Intent.Application.Mediator.FluentValidation` | `CqrsGenericConstraintRules.Mediator` (`ICommand<R>` / `ICommand` / `IQuery<R>`) |
| `Intent.Application.Wolverine`, `Intent.Application.Wolverine.FluentValidation` | `CqrsGenericConstraintRules.Wolverine` (none) |

Design source: `intent/.plans/2026-12-04-cqrs-generics-mediator-wolverine.mdx` in Intent.Modules (callout `d-shared-source`),
following `2026-12-01-cqrs-generics.mdx`.

## Architectural Decisions

- **Shared source, not a package reference** (user decision, 2026-12-04). The Mediator and Wolverine validation modules
  reference their cores with `PrivateAssets=All`, where only inlined constants are safe, so they can't call a core's
  public API the way MediatR.FluentValidation called `CqrsGenericRequests`. Rejected: a `PackageReference` from each
  satellite to its core, which overturns the satellites' recorded reference rule and needs every core packed to the
  local feed. Every type here is `internal`, so the copies compiled into different assemblies never clash.
- **The constraint convention lives in one place, per dispatcher.** A type that refers to the open request must restate
  its constraints exactly, or it doesn't compile (CS0314), so a core and its validation satellite must use the same rule.
  `CqrsGenericConstraintRules` holds one static per dispatcher; templates pass it as a `CqrsGenericConstraintRule`.
  A rule is called only when some generic parameter is constrained by it, so a request with no wrapped parameter
  resolves no constraint type and adds no `using` for one.
- **Never read a request's response type through `TypeReference.Element`.** Intent can't load an element's type
  reference to its own generic parameter (`IdentifiedCommand<T, R> : R` throws "Failed to find type-reference element").
  `GetResponseTypeName` resolves it from the request's generic types by `ElementId`. Members typed with the parent's
  generic parameter (`Command : T`) are fine.
- **A closed use is recognised by its Generalization, and only of the same kind.** `GetClosedUse` returns the base of a
  Command (or Query) that inherits a generic Command (or Query). A base of the other kind is ignored: the CQRS designer
  reports it as an error, and treating it as a closed use made the templates look the base's handler up under the wrong
  template id, which stopped the Software Factory run. Type arguments are matched to the base's generic parameters by
  position, which is how the designer stores them.
- **Only closed uses carry a dispatcher's interfaces, on every dispatcher** (developer decision 2026-12-08). `IsGeneric`
  is the test the templates use to leave the request and handler interfaces off a generic request and its handler, and
  `MakeProtectedWhenGeneric` makes the open handler's constructor and `Handle` `protected`. An open handler that handled
  its own open request handed every closed use's handler a handler for that request closed with its type arguments, so
  two closed uses with the same arguments broke MediatR's registration and made Wolverine run both handlers. A
  `protected` `Handle` is also what keeps Wolverine, which discovers public methods, from finding the inherited one.
  The reasoning is in `Intent.Application.MediatR`'s and `Intent.Application.Wolverine`'s `CONTEXT.md`.
- **`GenericRequestValidators` lives in `Intent.Modules.FluentValidation.Shared`, gated on this project.** It is
  validator logic, so it belongs with the shared validator base, but it needs these helpers.
  `Intent.Modules.Application.FluentValidation.Dtos` also imports `Intent.Modules.FluentValidation.Shared` and has no
  CQRS package. So this project's `.projitems` sets the MSBuild property `IntentCqrsSharedImported`, and
  `FluentValidation.Shared` compiles `GenericRequestValidators.cs` only when it is `true`. MSBuild evaluates properties
  before items, so the import order of the two shared projects doesn't matter. Rejected: importing this project into the
  Dtos module too (a build change to a module that doesn't use it) and putting the validator helper here (it would
  compile into the three cores, which have no validators).

## Invariants & Constraints

- Every file starts with `#nullable enable`: the importers differ (MediatR and Wolverine enable nullable reference
  types, Mediator does not), and the annotations must mean the same thing in each.
- The importers must reference `Intent.Modules.Modelers.Services` (for `DTOFieldModel`, `GeneralizationModel`) and
  `Intent.Modules.Modelers.Services.CQRS` (for `QueryModel.SpecializationTypeId`), and an `Intent.Modules.Common.CSharp`
  with `AddGenericParameter`, `AddGenericTypeConstraint`, `Abstract` and `CallsBase` (3.10.5 or later). Their `.imodspec`
  floors are CQRS 6.1.0-pre.2 and Services 4.1.0-pre.2, the first with generic Commands, Queries and closed uses.
- Changing a helper changes the generated output of six modules. Prove it against each dispatcher's test applications
  (`Tests/CleanArchitecture.Comprehensive`, `Tests/CleanArchitecture.SingleFiles`, `Tests/TestMediator.Publisher`,
  `Tests/TestMediator.Consolidated`, `Tests/Wolverine.AspNetCore.Controllers`, and the full case set in
  `Tests/CqrsGenerics.MediatR`, `Tests/CqrsGenerics.Mediator` and `Tests/CqrsGenerics.Wolverine`, each with a runtime
  console in Intent.Modules' `scratch/Spikes/CqrsGenerics*Check`) and bump every importer whose output moves.
