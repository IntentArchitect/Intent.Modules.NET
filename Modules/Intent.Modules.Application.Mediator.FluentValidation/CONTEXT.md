# Context: Intent.Application.Mediator.FluentValidation

## Purpose

FluentValidation for the Mediator module family: a validator per Command and Query, the pipeline behaviour that runs
them, the bypass marker interface, and a small patch so validation failures are not logged as unhandled errors. It is a
satellite of `Intent.Application.Mediator` (plan: `intent/.plans/2026-10-13-mediator-dispatch-modules.mdx`, decisions
G1, G5, D20, D21).

## Architectural Decisions

- **The module fills roles; the core places the behaviour.** `ValidationBehaviour` only fulfils
  `Infrastructure.Mediator.Dispatch.Behaviours.ValidationBehaviour`, and is generated into Infrastructure
  `Dispatch/Behaviours` beside the core's behaviours (developer decision, 2026-10-20, mirroring Wolverine, whose
  `ValidationMiddleware` sits in Infrastructure; it was `Application.Common.ValidationBehaviour` at `Common/Behaviours`
  until then, MediatR's placement). Its `TRequest` constraint is `global::Mediator.IMessage`, as in the core's
  behaviours, because NServiceBus's global using brings its own `IMessage` into that project. The core's `MediatorConfiguration` resolves that role and adds the
  Validation item to its literal `PipelineBehaviors` array (order: ... MessageBusPublish, Validation, UnitOfWork).
  Rejected: inserting the item from this module, as the MediatR FluentValidation module does for its own pipeline. The
  Mediator source generator reads `PipelineBehaviors` as a literal at compile time and `CSharpCollectionExpression` has
  no ordering support, so only the module that owns the whole list can keep the order right. The role is also how the
  core knows validation exists at all; an app without this module simply has no Validation item.
- **Validators run one at a time (D21).** The behaviour awaits each `validator.ValidateAsync(context, ...)` in a
  `foreach` and aggregates the failures into one `ValidationException`. Rejected: running validators concurrently
  (`Task.WhenAll`). Async rules such as unique constraint checks share the scoped `DbContext`, which does not support
  concurrent operations. The generated code carries a comment saying so; do not "optimise" it.
- **`IBypassValidation` is a marker, not a convention.** It fills `Application.Common.BypassValidationInterface`, the
  same role the MediatR and Wolverine modules fill, and the behaviour short-circuits with
  `message is IBypassValidation`. Nothing in the family adds the interface to a request automatically.
- **Validators reuse `DtoValidatorTemplateBase` from `Intent.Modules.FluentValidation.Shared`** (a shared project
  imported into this csproj, as in the Wolverine module), keyed to the Mediator `CommandModels` / `QueryModels` template
  ids. Rejected: copying generation logic from a sibling module. All three transports must stay in sync through the
  shared base. `sourceElementAdvancedMappings` is `null`, so the base never injects a repository and emits no
  unique-constraint checks; it still emits explicit field-stereotype rules and whatever domain-constraint rules it can
  reach through the command's own associations. That is accepted, not a gap to fix: as with handlers, rule
  derivation belongs to the AI, guided by a Validator section that this module's `AISkillsExtension` injects into the
  core's `mediator-command-handler` skill, before its `Workflow` section, so the guidance exists only when this module
  is installed (developer decision, 2026-10-20). Only the command handler skill gets it: query validation rarely has
  entity constraints to derive. Rejected: passing the command's `AssociatedElements` as MediatR does, which would
  rebuild the deterministic path this family deliberately leaves behind. Whatever the base still generates by default
  is left alone.
- **`modelParameterName` is `"command"` for commands and `"query"` for queries.** This is what the Wolverine module's
  own CONTEXT.md documents for its validators (see the note under Module Interactions about that module's code). It
  only affects the lambda parameter name in the generated rules.
- **The custom validation AI skill is inherited, never duplicated.** The `fluent-validation-custom-validation` skill is
  owned by `Intent.Application.FluentValidation` and arrives through the imodspec dependency. A second template for the
  same output path collides silently with the base module's template (the Wolverine module's history).
- **The unhandled-exception patch is a factory extension on the core's template, found by id.**
  `UnhandledExceptionBehaviourExtension` looks up `Intent.Application.Mediator.UnhandledExceptionBehaviour` with
  `FindTemplateInstance` and inserts `catch (ValidationException) { throw; }` above the general `catch (Exception)`. The
  core now always generates that behaviour (its opt-in setting was removed, 2026-10-20); the lookup stays null-safe
  so a core that stops generating it does not break this module. Without the patch every
  400-class failure would be logged as an unhandled error. Mirrors the MediatR module's `UnhandledExceptionBahaviorExtension`.

- **Validators fold into the command or query file when the core's consolidate setting is on** (`1.0.0-pre.2`).
  `CombineWithModelsExtension` (after template registration) finds each validator's `CommandModels` / `QueryModels`
  template by the core's template id and calls the validator's static `Configure` on it; the validator templates then
  return false from `CanRunTemplate()` and drop their sub-folder, so their type names match the file they were folded
  into. This mirrors `Intent.Application.MediatR.FluentValidation`'s `CombineWithModelsTemplateFactoryExtension`. The
  models templates are handled as `CSharpTemplateBase<CommandModel>` / `<QueryModel>` (SDK types), never as the core's
  classes.
  - **The setting is read by its group and setting ids** (`Templates/MediatorCoreSettings.cs`), not through the core's
    generated `GetMediatorSettings()`. That accessor is a method in the core's assembly, and the core is referenced with
    `PrivateAssets=All`, where only inlined constants are safe (see Invariants). The ids must match the core's
    `Settings/ModuleSettingsExtensions.cs`; a missing group (an older core) reads as off.

- **Generic Commands and Queries get a generic validator, and a closed use's validator includes it** (`1.1.0-pre.0`,
  plan `intent/.plans/2026-12-04-cqrs-generics-mediator-wolverine.mdx` in Intent.Modules). Same shape as
  `Intent.Application.MediatR.FluentValidation` 4.14.0: `IdentifiedCommandValidator<T, R>` validates the open type with
  the core's constraints (`CqrsGenericConstraintRules.Mediator`: `ICommand<R>` / `ICommand` / `IQuery<R>`), and a closed
  use's validator starts with `Include(new IdentifiedCommandValidator<ShipOrderCommand, bool>())`. The Mediator
  `ValidationBehaviour` only asks for the sent type's validators, and the source generator only dispatches the closed
  use, so the base's rules run only through that include. Covered on both paths: the consolidated `Configure` passes
  `configureGenericParameters` and includes the base validator from the base request's own file.
  - **The code is shared source, not the core's API.** `GenericRequestValidators` (in
    `Intent.Modules.FluentValidation.Shared`) and `CqrsGenericRequestHelpers` (in `Intent.Modules.Application.Cqrs.Shared`)
    are compiled into this module. That keeps "Reference the core by constants, not types" true: the only core references
    are still the `CommandModels` / `QueryModels` template id constants.
  - Registrations are unfiltered (a validator per Command and Query), so no "closed use with no rules of its own" filter
    is needed, unlike MediatR's.
  - Proven in `Tests/TestMediator.Publisher` (separate files) and `Tests/TestMediator.Consolidated` (consolidated): an
    empty `Id` on `ShipOrderIdentifiedCommand` is rejected through the generated pipeline, by the included base validator.

## Invariants & Constraints

- **Reference the core by constants, not types.** The core project is referenced with `PrivateAssets=All`, so only
  constants (template ids, which the compiler inlines) are safe. The core's `UnhandledExceptionBehaviour` id is a string
  constant in the extension; `CommandModelsTemplate.TemplateId` and `QueryModelsTemplate.TemplateId` are used as inlined
  constants. Renaming or moving any of those File Templates in the core's Module Builder breaks this module silently.
- **The `ValidationBehaviour` and `BypassValidationInterface` template ids and roles are a contract with the core.**
  The core finds `Infrastructure.Mediator.Dispatch.Behaviours.ValidationBehaviour` by role (its
  `ValidationBehaviourRole` constant); changing the role on either side removes validation from the pipeline without
  any error. The two must move together, as they did when the behaviour moved to Infrastructure.
- **The patch depends on the core's catch block shape.** It matches a `CSharpCatchBlock` whose `ExceptionType` is
  exactly `"Exception"` and silently does nothing if the core changes it (the method is found with `FindMethod("Handle")`
  and `FindStatement`, both of which return null rather than throw). If the core's behaviour changes shape, re-check
  this extension.
- **Mediator signatures.** Handle is `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest,
  TResponse> next, CancellationToken cancellationToken)`, with `TRequest : IMessage`, and calls `next(message,
  cancellationToken)`. Not interchangeable with MediatR's `next()`. The parameter is `message` because Mediator's
  `IPipelineBehavior` declares it so (SonarAnalyzer S927; `1.0.2-pre.0`, in step with the core's behaviours).
- **The file declares `using System.Linq;` itself** (`1.0.2-pre.0`). `Handle` calls `Any()` and `Where()`; until then
  it relied on the global `System.Linq` that `ImplicitUsings` brings, so a client project with it off did not compile.
  Every `Tests/TestMediator.*` app has `ImplicitUsings` on, which is why the gap went unnoticed. The builder drops the
  using where implicit usings already cover it, so those apps' output does not change.
- **NuGet dependencies are declared in the template constructor** (`AddNugetDependency(NugetPackages.FluentValidation(...))`),
  never in an `OnBuild`.

## Module Interactions

- **Intent.Application.Mediator** - declared at `1.2.0-pre.0` (since `1.1.0-pre.0`), the first core that generates generic
  requests and closed uses: with an older core a generic request is emitted non-generic, and this module's
  `IdentifiedCommandValidator<T, R>` would not compile against it. The core's interoperability installs this module at
  `1.1.0-pre.0` for the same reason. Before that the floor was `1.0.0-pre.3`, the first core with the Mediator Settings group whose
  consolidate switch this module follows (`pre.1` was the first with the Infrastructure `ValidationBehaviour` role this
  module fills); never pair this module with an older core. Supplies the pipeline list, `CommandModels` /
  `QueryModels` templates and `UnhandledExceptionBehaviour`. Its imodspec interoperability installs this module when
  `Intent.Application.FluentValidation` is detected.
- **Intent.Application.FluentValidation** - floor `3.12.2`. Versions up to `3.12.0` generated the custom validation skill at
  a different, since-renamed path; a lower floor would delete and recreate the file at the wrong path on install (finding
  recorded in the Wolverine module's CONTEXT.md, adopted here unchanged).
- **Intent.Application.Wolverine.FluentValidation / Intent.Application.MediatR.FluentValidation** - siblings on the same
  shared validator base.
  - The Wolverine module's own CONTEXT.md says its `QueryValidator` uses `modelParameterName: "query"`, but its code
    passes `"command"` for queries (the MediatR module does the same). This module follows the documented intent, `"query"`.
    The difference only shows in the lambda parameter name of the generated rules, not in behaviour.

## Superseded

- Nothing yet.
