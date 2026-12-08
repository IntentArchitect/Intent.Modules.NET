# Context: Intent.Application.MediatR.FluentValidation

## Purpose
Generates a FluentValidation validator for each MediatR Command and Query, and the `ValidationBehaviour` that runs
them in the MediatR pipeline. The rules come from the shared `Intent.Modules.FluentValidation.Shared` code, which the
Mediator and Wolverine validation modules compile too.

## Architectural Decisions
- **A generic request gets a generic validator, and a closed use's validator includes it** (4.13.2, developer decision
  2026-12-03, "best practice setup").
  - `IdentifiedCommand<T, R>` gets `IdentifiedCommandValidator<T, R> : AbstractValidator<IdentifiedCommand<T, R>>`, with
    the request's own generic parameters and constraints (`where T : IRequest<R>`), for the request's own fields.
  - A closed use (`ShipOrderIdentifiedCommand`, inheriting `IdentifiedCommand<ShipOrderCommand, bool>`) gets
    `Include(new IdentifiedCommandValidator<ShipOrderCommand, bool>(…))` as its validator's first constructor statement,
    before its own rules.
  - Why it has to be an include: `ValidationBehaviour` asks DI for `IValidator<TRequest>` of the exact type sent.
    Microsoft DI doesn't apply variance, so a validator of the base type never runs for the closed use on its own.
  - FluentValidation's assembly scan (`AddValidatorsFromAssembly`) skips an open generic validator, so the generic
    validator never runs directly and needs no registration. A brownfield closed generic send
    (`new IdentifiedCommand<CreateOrderCommand, bool>(…)`) still needs a hand-written validator for that constructed
    type, which is one line: `Include(new IdentifiedCommandValidator<CreateOrderCommand, bool>(…))`.
  - The include constructs the base validator directly. The closed use's constructor takes whatever the base validator's
    constructor takes (the `IValidatorProvider` when the base validates nested DTOs) and passes it on. Rejected:
    `Include(provider.GetValidator<…>())`, which DTO inheritance uses (`TryAddValidationFromParent` in the shared code).
    It resolves the parent's validator from DI, and a closed generic validator isn't registered there.
  - The inner request isn't validated by the wrapper. The open handler re-sends it through MediatR, which runs its own
    validator.
  - Proven before templating: a hand-written spike on FluentValidation 12.2.0 and MediatR 12.5.0, registered the way
    the generated `AddApplication` registers them. The generated output was then checked in a scratch app, through the
    generated `ValidationBehaviour`: an empty `Id` and a null `Command` were rejected, and a valid command passed.
- **The generic parameters come from the shared `Intent.Modules.Application.Cqrs.Shared` source project** (4.14.0,
  user decision 2026-12-04), with `CqrsGenericConstraintRules.MediatR`, the same rule `Intent.Application.MediatR`'s
  templates pass, so the constraint convention is still owned in one place. `GenericRequestValidators` moved from this
  module into `Intent.Modules.FluentValidation.Shared` (the Mediator and Wolverine validation modules use it too, each
  with its own rule). Until 4.13.2 this module called `Intent.Application.MediatR`'s public `CqrsGenericRequests`
  instead; the Mediator and Wolverine satellites reference their cores with `PrivateAssets=All`, where only inlined
  constants are safe, so that route didn't carry over and all three now compile the helpers themselves.
  - The shared `ConfigureForValidation` takes an optional `configureGenericParameters` callback.
    `DtoValidatorTemplateBase` routes it to a protected virtual that changes nothing by default. So the Mediator,
    Wolverine and DTO validation modules, which compile the same shared code, are unaffected until they opt in.
- **With stubs turned off, a closed use whose base has rules still gets a validator.** Otherwise, a closed use with no
  rules of its own would lose its base's rules. If the base has no validator, nothing is included.

## Module Interactions
- **Intent.Application.MediatR** — written against 4.8.0-pre.0, the first version that generates generic requests and
  closed uses (the floor this module declares). This module compiles against its NuGet package for template ids and
  settings. Raising that reference from 4.6.1 also raised `Intent.Modules.Common` to
  3.11.1, `Intent.Modules.Common.CSharp` to 3.10.5, `Intent.Modules.Modelers.Services` to 4.0.17 and
  `Intent.Modules.Modelers.Services.CQRS` to 6.1.0-pre.2 (NU1605 otherwise). The `.imodspec` floors match.
