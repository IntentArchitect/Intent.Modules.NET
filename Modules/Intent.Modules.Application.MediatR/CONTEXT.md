# MediatR Module Context

> **Module:** `Intent.Modules.Application.MediatR`
> **Family:** `Intent.Modules.Application.MediatR.Behaviours` (pipeline behaviours),
> `Intent.Modules.Application.MediatR.CRUD` (auto-implemented handlers),
> `Intent.Modules.Application.MediatR.FluentValidation`, `Intent.Modules.MediatR.DomainEvents`,
> `Intent.Modules.Application.DependencyInjection.MediatR`. The controller-layer dispatch module
> (`Intent.Modules.AspNetCore.Controllers.Dispatch.MediatR`) has its own narrow CONTEXT.md about
> `Folder` resolution — not duplicated here.
>
> **Purpose:** durable architectural context for this module family, organized around the *code
> paths* its generation logic has to keep working across — read this before changing templates,
> settings, or pipeline-behaviour ordering, and read it first if you are building a **new CQRS
> dispatch module for a different mediator library** (this repo's other example is
> `Intent.Application.Wolverine` — see the comparison section at the end).

---

## What this module is

The MediatR-based CQRS command/query dispatch provider: generates `IRequest`/`IRequestHandler`
command and query models and handlers, and (via the `.Behaviours` companion) the pipeline
behaviours that wrap them — validation, authorization, unit-of-work, message-bus flush, logging,
performance. This module is the *reference shape* several other modules explicitly mirror or
diverge from on purpose — most notably `Intent.Application.Wolverine`, whose own CONTEXT.md cites
this module's constructor-generation pattern by name.

---

## Code paths this module has to account for

| Axis | Values | Where the branch lives | Notes |
|---|---|---|---|
| File layout | consolidated (handler inlined into the Command/Query model file) / split (separate Handler file) | `CQRSSettings.ConsolidateCommandQueryAssociatedFilesIntoSingleFile()`; `CommandHandlerTemplate.CanRunTemplate()`/`QueryHandlerTemplate.CanRunTemplate()` skip the separate template when consolidated; `CommandModelsTemplatePartial`/`QueryModelsTemplatePartial` call `CommandHandlerTemplate.Configure(this, model)` to inline it instead | Also changes folder/namespace shape (`CqrsTemplateHelpers.GetCommandFolderPath/Namespace`) and which template id AI-task generation treats as "the handler" |
| Constructor generation for Commands/Queries | **always** constructor-based — this is not actually a runtime branch | `CommandModelsTemplatePartial`/`QueryModelsTemplatePartial` unconditionally build one constructor and assign every property in it | Contrast with DTOs, which use `ConstructorMapping` vs `ObjectInitializationMapping` depending on shape (`SendOnMediatorInteractionStrategy`'s `CommandQueryMappingResolver`) — Commands/Queries never take the object-initializer path. `CqrsTemplateHelpers.ShouldSetDefaultValue` enforces the C# rule that only properties at/after the last non-defaultable one may get a default value, widening defaulted collection params to nullable + `??` in the assignment |
| Request/response vs notification dispatch shape | Commands/Queries: single-handler `IRequestHandler<TReq[,TResp]>` / Domain events: fan-out `INotificationHandler<DomainEventNotification<T>>` | `CommandHandlerTemplatePartial`/`QueryHandlerTemplatePartial` vs `Intent.Modules.MediatR.DomainEvents`' `DomainEventHandlerTemplatePartial`/`DomainEventNotificationTemplatePartial`/`DomainEventServiceTemplatePartial` (the last reflectively wraps a raw domain event via `Activator.CreateInstance(typeof(DomainEventNotification<>).MakeGenericType(...))` and calls `IPublisher.Publish`) | Two structurally different MediatR usage patterns coexist in the same app depending on whether the target is a Command/Query or a Domain Event |
| Dispatch call-site generation | constructor call always assumed | `InteractionStrategies/SendOnMediatorInteractionStrategy.cs` — matches when the target is a Command/Query with exactly one Mapping on the association end; branches on whether a response type exists (whether the result is tracked/captured) | Never has to detect "does a constructor exist" the way Wolverine's own dispatch code does, because this module's own model-generation guarantees the constructor unconditionally (see the Wolverine comparison at the end) |
| Handler implementation | stub (`throw new NotImplementedException`) / CRUD-generated | Base module's `Configure` always emits the stub; the `.CRUD` companion's `StrategyFactory`/`ICrudImplementationStrategy` (Create/Update/Delete/GetById/GetAll/GetAllPagination/ODataGetAll/DomainOp/DomainCtor strategies) replaces it when installed and the shape matches | The shipped `CommandHandlerDecorator`/`QueryHandlerDecorator` (`ITemplateDecorator`, `Priority`) contract is a **separate, unused-by-CRUD** extension point — don't assume CRUD hooks in through it |
| AI-task generation | present when a handler still has `NotImplementedException`, or (split-file mode only) when the contract changed but the handler didn't | `AITasksFactoryExtension.cs` — `HasMissingImplementation`, `GetOnlyContractChangedAITasks` (the latter is meaningless in consolidated mode, since there's no separate contract file to diverge) | |
| Authorization | zero, one, or many `Secured` stereotypes | `CqrsTemplateHelpers.AddAuthorization` via `SecurityModelHelpers.GetSecurityModels(element)` | `CommandModelStereotypeExtensions`/`QueryModelStereotypeExtensions` are **hand-maintained duplicates** of what's normally generated from `Intent.Metadata.Security` — a schema change there won't auto-propagate here |
| .NET/MediatR-version `cancellationToken` argument to `next(...)` | pass it / omit it | Repeated verbatim in 5 separate Behaviour templates: `Project.TryGetMaxNetAppVersion(...).Major is <= 2 or > 6` | Not centralized — a fix to this check must be applied in all 5 places |
| Bus interface naming | legacy `EventBusInterface` role (`eventBus` variable) checked **before** `MessageBusInterface` role (`messageBus` variable) | `MessageBusPublishBehaviourTemplatePartial.GetBusVariableName`/`GetMessageBusInterfaceName` | Code comment: "both interfaces have the `MessageBusInterface` role assigned" — the overlap is real, not a stale deprecation, so the check order is load-bearing |
| Bypass pipeline validation | request implements `IBypassPipelineValidation` / doesn't | `ValidationBehaviourTemplatePartial.cs` short-circuits `return await next(...)` before running any `IValidator<T>` | Presumably for CRUD-generated commands that validate differently or not at all |
| Commercial licensing | `UsePreCommercialVersion` on/off | `Intent.Application.DependencyInjection.MediatR`'s `MediatRSettings` | Emits `MediatR:LicenseKey` app-setting placeholder + `cfg.LicenseKey = ...` when off |

---

## Pipeline behaviour registration order (load-bearing)

Each behaviour registers via `ContainerRegistrationRequest.ToRegister(...).ForConcern("MediatR").WithPriority(n)`,
collected by `Intent.Modules.Application.DependencyInjection.MediatR`'s
`DependencyInjectionFactoryExtension`, and emitted **`.OrderBy(x => x.Priority)`** as successive
`cfg.AddOpenBehavior(...)` calls. MediatR nests behaviours in *registration* order (first
registered = outermost), so ascending priority = outer → inner:

| Priority | Behaviour | Effect of position |
|---|---|---|
| 0 | `UnhandledExceptionBehaviour` | Outermost — its `catch` wraps every other behaviour and the handler |
| 1 | `PerformanceBehaviour` | Times everything below it |
| 2 | `AuthorizationBehaviour` | Rejects unauthorized calls before validation/UoW/handler run |
| 4 | `ValidationBehaviour` (FluentValidation) **and** `MessageBusPublishBehaviour` (Behaviours) — **same priority, a genuine tie** | Both sit outside `UnitOfWorkBehaviour`. Tie-break depends on which independently-versioned module's factory extension happened to run first — `OrderBy` is stable, but insertion order across two unrelated modules picking the same number is not something either module controls. Treat this as a latent footgun, not an intentional ordering guarantee |
| 5 | `UnitOfWorkBehaviour` | Innermost — commits immediately after the handler returns |

**Why priority 4 outside 5 matters:** `MessageBusPublishBehaviour` does `var response = await
next(...); await _messageBus.FlushAllAsync(cancellationToken);` — sitting outside
`UnitOfWorkBehaviour` means the flush only runs *after* the transaction has already committed. If
this were ever renumbered to ≥5, events could flush before (or despite) a rolled-back transaction.
`Intent.Application.Wolverine`'s CONTEXT.md explicitly cites these exact MediatR priorities as the
precedent for its own `MessageBusFlushMiddleware`-before-`UnitOfWorkMiddleware` ordering — **this
is the invariant to preserve in any new mediator-library module**: outer flush wraps inner
unit-of-work, however that library expresses pipeline nesting.

---

## Cross-module "flush after handler" interop with eventing broker modules

Two different tagging strategies coexist for the same underlying pattern — this module family
uses the **weaker** one, worth fixing forward rather than copying as-is:

- The `services.AddMediatR(cfg => {...})` invocation is tagged `.AddMetadata("mediatr-config",
  true)`, but the individual `cfg.AddOpenBehavior(typeof(MessageBusPublishBehaviour<,>))`
  statement carries **no metadata tag at all**. `Intent.Modules.Eventing.NServiceBus`'s
  `NServiceBusMessageBusInteropExtension` and `Intent.Modules.Eventing.MassTransit`'s
  `MessageBusInteropExtension` strip it (when a transactional outbox is selected) by finding the
  `mediatr-config`-tagged lambda and doing a **fragile string search**:
  `stmt.GetText("").Contains("MessageBusPublishBehaviour")`. Renaming that class silently breaks
  both extensions.
- By contrast, the equivalent flush call sites in controller dispatch and in
  `Intent.Application.Wolverine`'s `ApplicationHandlerPolicy` are tagged
  `.AddMetadata("eventbus-flush", true)` — the convention both eventing modules' interop
  extensions actually prefer, and the one to use for any *new* mediator/dispatch module.
- Once a durable outbox is detected on the eventing side, the generic post-handler flush is
  removed and spliced directly into `DbContext.SaveChanges`/`SaveChangesAsync` instead, regardless
  of which dispatch mechanism is in play.

**Takeaway for a new mediator-library module:** tag your own "flush the bus after the handler
succeeds" statement with `"eventbus-flush"` from day one, rather than leaving eventing modules to
find it by matching your generated class name in source text.

---

## `Handle` body mode is keyed to whether a CRUD module is installed

`CommandHandlerTemplate.Configure`/`QueryHandlerTemplate.Configure` (and so the consolidated
single-file path too) take the `Handle` attribute from
`Templates/HandlerBodyModeExtensions.GetHandleMethodIntentManagedAttribute`:

- **`Intent.Application.MediatR.CRUD` or `Intent.Application.CQRS.CRUD` installed** →
  `Fully` + `Body = Mode.Merge`, unchanged from published versions. A CRUD module overrides it to
  `Body = Mode.Fully` on the handlers it implements. MediatR.CRUD finds those handlers by this
  module's `TemplateId`, CQRS.CRUD by `TemplateRoles.Application.Handler.*`.
- **Neither installed** → `Fully` + `Body = Mode.Ignore`. Nothing can ever generate the body, so it
  belongs to the developer or AI from the first run.

The stub is emitted in both cases. The check is a soft `InstalledModules.Any(...)` string lookup, so
no `.imodspec` dependency on either CRUD module is needed or wanted (CRUD depends on this module, not
the other way round).

**The AI only needs one rule.** `mediatr-command-handler`/`mediatr-query-handler` keep the published
rule, now worded "Mark `Handle` with `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` when you write
its body" (4.7.7). A Merge stub is just "not Ignore yet", the same as a Fully body, so the AI never has
to reason about Merge semantics. Without a CRUD module the rule is already satisfied.

**Why Merge stays on unimplemented handlers when a CRUD module is installed** (decided 2026-10-14 with
the module owner, after trying the alternatives below on this branch, none published):

- It is upgrade-safe: CRUD apps see no change from published output.
- A mapping added to a handler after its first SF run still gets implemented (Merge→Fully is rewritten).

**Rejected alternatives:**

- **Merge on CRUD-implemented bodies, with state-aware skill text** ("augment the body, don't edit
  generated statements"), so mapping changes could keep flowing into customised handlers. Withdrawn
  because Merge's contract confused the AI: it has to tell generated statements from its own, and
  editing a generated statement in place makes Intent re-add it as a duplicate. The accepted cost of
  the Fully/Ignore rule is that once a handler is switched to Ignore, mapping changes no longer reach it.
- **Fully on every handler, stubs included, when CRUD is installed** (to remove Merge from output).
  It silently deletes code in existing apps: developers implement handlers directly in published Merge
  stubs. Observed on RoslynWeaver 5.0.1: Merge→Fully rewrites the attribute and keeps the body on the
  next run, and a re-run with no output change keeps it too. But the next model change that alters the
  file's output replaces the body with the stub. The SF flags it as destructive only at that point.
- **Ignore on every unimplemented handler, even with CRUD installed.** Upgrade-safe, but Ignore is
  sticky: a handler whose mapping is added after its first SF run would never be implemented without a
  manual attribute switch.

**How RoslynWeaver treats the attribute on an existing handler** (RoslynWeaver 5.0.1, observed
2026-10-13/14, partly on service operations, same mechanics):

- **`Merge`→`Ignore`** (an app with no CRUD module upgrading): the attribute is rewritten and a
  hand-written body survives.
- **`Fully`→`Merge`**: the attribute is rewritten and the body is unchanged.
- **`Ignore` is sticky.** An existing `Body = Mode.Ignore` is never rewritten; its body survived a model
  change while the template generated `Fully`. So installing a CRUD module into an app whose handlers
  were generated without one does not implement those existing handlers.
- **Switching `Ignore` back to `Body = Mode.Fully` by hand hands the body back to CRUD.** It is replaced
  with the generated statements, flagged destructive, on the next run that changes the file's output,
  not on an unchanged re-run.
- **Uninstalling a CRUD module from an app** removes the statements it generated from bodies that are
  still Merge in that run (observed). Fully bodies were not re-tested.

**Adding a new handler-implementing module?** Add its module id to
`HandlerBodyModeExtensions.CrudImplementationModuleIds`. Otherwise its handlers will be generated
with `Body = Mode.Ignore` in apps without a CRUD module, and Ignore is sticky.

---

## Handler skills: trimmed text, no pointer rule (4.7.7)

Shared by the handler-skill family: this module, `Intent.Application.Mediator`,
`Intent.Application.Mediator.DomainEvents`, `Intent.Application.ServiceImplementations` and
`Intent.Application.Wolverine`. The other modules' `CONTEXT.md` files point here.

- **The skill text is the evaluated text, not a summary of it.** In November 2026 the handler skills
  were cut to the shape that held up in an evaluation of agent output, and only that shape is
  generated. Kept: the `Mode.Ignore` line, Domain/Application-only dependencies, load through
  repositories and change aggregates through domain behaviour, follow the nearest similar handler,
  no in-memory aggregation, the repository-method rule, the `cancellationToken`, helper methods are
  fine, and for queries "filter and page in the query" and "a query changes no state". Removed: text
  that restated those rules, the GPT-era "chatgpt should update the handler" descriptions, and the
  unit-of-work save note in the query skill (a query never saves). Before adding a rule back,
  evaluate it: length was measured to cost attention without changing what agents wrote.
- **Rules the trim dropped and the developer restored (developer decision, 2026-11-26).** The trim
  also dropped rules that were not repetition, and the evaluation could not have caught their loss:
  its rubric scores repository and domain use, no infrastructure, no unneeded save, mapping and code
  management on one command and one query, and none of these. Restored, one line each, without an
  evaluation, across the MediatR, Mediator, Mediator.DomainEvents, Wolverine and service-implementation
  skills: change only what the task needs and keep unrelated refactors out; let the domain model's
  terms drive the code; look for similar handlers, repository methods and domain operations before
  writing, and don't invent a new result or exception style; for commands and service writes, check
  existence and whether the caller may act (ownership, eligibility, status) the way nearby handlers
  do; for queries and service reads, apply nearby handlers' business filters and visibility rules and
  load only what the response needs. Mediator also got back "check a similar handler before asking"
  for ambiguous field mappings. The EF Repositories save rule got back "if unsure, leave it out",
  "once and before returning", the row-version and computed-column examples, and removing unneeded
  `SaveChangesAsync` and `Update` calls in code under review; AutoMapper and Mapperly got back "a
  projection that compiles, or a mapping for another type, is not proof" and "a missing mapping is
  not a reason to build a DTO by hand". A second pass, same day, put back the old Workflow and
  review sections as one line each: "Start by reading the handler, its request, … and the domain
  types it touches" (plus "work out the intended flow from their names and nearby features" where no
  model is the specification, so not in Mediator), and "Before finishing, review your code against
  every rule in this skill, the sections below included" (Mediator adds checking every modelled
  association). AutoMapper and Mapperly each got one short example block instead of the old long
  ones, and the AutoMapper rule now names the generated DTO's own `Mapping(Profile)` (`IMapFrom<T>`)
  and the generated `MapToXxxDto(_mapper)` extensions: before, it said only "in a `Profile`", which
  invited a duplicate profile beside the generated mapping. Still out on purpose: the repeated
  sections, the "cite file path + excerpt" gates and the long code examples. The "evaluate first"
  rule above applies to rules beyond these.
- **The repository-method rule distinguishes modelled from hand-written methods.** "If a designer will
  use the method, for example mapped from a command or query, model it as a repository operation.
  Otherwise add it by hand to the repository interface and the repository." An unmodelled method the
  designer needs is invisible to mapping; a modelled method nothing maps to is model noise.
- **Persistence and mapping sections come from the modules that own them**, through `WithSection`, in
  factory-extension order: `Intent.EntityFrameworkCore` (Order 0) writes the loading rule,
  `Intent.EntityFrameworkCore.Repositories` (Order 1) adds the save and `Update` rules to the same
  "Persistence (EF Core)" section, and AutoMapper or Mapperly (Order 2) add "Mapping (…)". The core
  skills hold no anchor sections for them any more; `WithSection` appends at the end.
- **No pointer rule; standard skills only (developer decision, November 2026).** A glob-scoped
  instruction whose only job was to name the skill to load was built and then removed before release.
  In the evaluation (skills inventory report, §17) the trimmed skills loaded in every run without it:
  agents loaded them from the skill names `get_applications` lists, before the first handler write,
  with the same rubric score. Moving the skill bodies into glob-scoped instructions instead was rejected:
  no measurable saving, Codex reads no scoped instructions, OpenCode loads every instruction file each
  turn, and every consumer would need a migration for outputs it has already placed. So the skill's
  description carries the trigger: it says when to use the skill and names the file kind.

---

## Generic Commands and Queries (4.8.0)

A Command or Query can declare generic type parameters (`Intent.Modelers.Services.CQRS` 6.1.0). The motivating case is
eShop's idempotency wrapper, `IdentifiedCommand<T, R> : IRequest<R>`. The request and handler templates emit the
parameters, and refer to the request as `Name<T, R>` inside the handler.

- **Constraint by convention.** A generic parameter that types a single-valued property of the request is the wrapped
  request, so it is constrained `where T : IRequest<R>` (or `IRequest` when void). Every other parameter, collection-typed
  ones included, is left unconstrained (`CqrsGenericRequestHelpers.AddGenericParameters` with
  `CqrsGenericConstraintRules.MediatR`). Nothing about constraints is modelled.
- **The generic-request code lives in the shared source project `Intent.Modules.Application.Cqrs.Shared`** (user
  decision 2026-12-04, plan `intent/.plans/2026-12-04-cqrs-generics-mediator-wolverine.mdx` in Intent.Modules). MediatR,
  Mediator, Wolverine and their three FluentValidation modules compile the same helpers, each passing its own constraint
  rule, so a satellite emits exactly the constraint its core emits. `CqrsTemplateHelpers` keeps only the non-generic
  helpers. The move was proven behaviour-neutral: `Tests/CleanArchitecture.Comprehensive`, `Tests/CleanArchitecture.SingleFiles`
  and `scratch/CqrsGenerics/GenericCqrs.Fresh` regenerated with 0 changes, apart from an unused `using MediatR;` no longer
  emitted on a generic validator whose generic parameters need no constraint (the constraint rule is now resolved only
  when a parameter uses it; never published).
- **The handler templates' `DefineFileConfig` follows the consolidate setting** (`GetCommandNamespace` /
  `GetQueryNamespace`, as their `CSharpFile` already did). With Commands and Queries consolidated, a handler template
  writes no file but its type name still resolves, and a closed use's handler names its base handler through it
  (`GetClosedBaseHandlerName`). The old config always added the concept sub-namespace, so a consolidated closed use got
  a `using …GenericRequests.Identified;` for a namespace that doesn't exist (CS0234). Found modelling the case set in
  `Tests/CleanArchitecture.SingleFiles` (2026-12-07). For separate files the helpers return what the old config did,
  and `Tests/CleanArchitecture.Comprehensive`, `Tests/CleanArchitecture.SingleFiles` and `GenericCqrs.Fresh`
  regenerated with no other change.
- **A base of the other kind is not a closed use.** `GetClosedUse` ignores a Query inheriting a Command (or the reverse),
  which `Intent.Modelers.Services.CQRS` reports as an error. Treating it as a closed use looked the base's handler up
  under the wrong template id and stopped the Software Factory run with "Could not find template from dependency".
- **The open handler is emitted `abstract`, and each closed use subclasses it** (developer decision, 2026-12-03). The
  class stays `Merge, Signature = Fully`, so hand-added abstract hooks (`CreateResultForDuplicateRequest`) survive. Its
  constructor and `Handle` are `protected` (2026-12-08): only closed uses' handlers construct it and call
  `base.Handle`.
- **Only closed uses carry MediatR interfaces** (developer decision 2026-12-08, the shape Mediator already had). The open
  request has no `IRequest<R>` or marker interface and the open handler no `IRequestHandler<,>`; each closed use's
  request adds `IRequest<R>` and the marker, and its handler `IRequestHandler<ClosedUse, R>`.
  - Why: with the open handler implementing `IRequestHandler<IdentifiedCommand<T, R>, R>`, every closed use's handler
    inherited `IRequestHandler<IdentifiedCommand<ShipOrderCommand, bool>, bool>`. Two closed uses with the same type
    arguments then both claimed one request type, and `AddMediatR` threw `AmbiguousMatchException` at startup
    (MediatR 12.5.0 `ServiceRegistrar.ConnectImplementationsToTypesClosing` breaks the tie with
    `Type.GetInterface("IRequestHandler`2")`, which throws for a class implementing it twice). Had MediatR picked one,
    the other closed use's handler would have been silently dropped for that type. Found in `Tests/CqrsGenerics.MediatR`.
  - Consequence: sending the generic request itself (`IdentifiedCommand<ShipOrderCommand, bool>`) no longer compiles,
    where it used to route, unvalidated, to whichever closed handler held those arguments. A hand-written subclass of the
    open handler with no closed request of its own (the eShop "brownfield" shape) no longer handles anything; it needs a
    modelled closed use. Generic requests had never been published, so no consumer relied on either.
  - Rejected: a designer warning on a second closed use with the same type arguments, which flagged the shape instead
    of making it work.
- **`cfg.RegisterGenericHandlers = true` is deliberately not emitted.** Measured on MediatR 12.5.0 and 14.3.0:
  - It only closes a generic handler whose every type parameter is constrained. `RetryCommand<T> where T : IRequest`
    resolved.
  - `IdentifiedCommand<T, R>` never did, because `R` is unconstrained. This held even with `R` an application DTO, and
    whether or not a closed use existed.
  - So it can't serve the `<T, R>` shape the feature exists for. It would also scan every type combination at startup.
  - Rejected: emitting it from `Intent.Application.DependencyInjection.MediatR` whenever a generic request exists (the
    original plan).
- **`CqrsGenericRequests` is the public API for other modules** (4.8.0). A type that refers to an open generic request
  must restate its generic parameters and constraints, or it doesn't compile (CS0314). The FluentValidation validator
  for `IdentifiedCommand<T, R>` is the first such type. This module owns the constraint convention, so it exposes the
  convention rather than have each consumer repeat it:
  - `AddGenericParameters` (the parameters with the request's constraints);
  - `GetGenericTypeParameterList`;
  - `GetClosedBase`;
  - `GetClosedTypeArguments`.

  The public methods wrap the internal shared helpers. Rejected:
  - copying the constraints from the request's built class at build time, because the constraint text carries no usings;
  - duplicating the convention in each FluentValidation module, because it would drift from this module.
  Since the shared project, `Intent.Application.MediatR.FluentValidation` compiles the helpers itself and no longer calls
  this API; it stays public for other modules. The interoperability entry that installs
  `Intent.Application.MediatR.FluentValidation` is 4.14.0-pre.0, the first that validates generic requests: an older
  satellite emits a non-generic validator for `IdentifiedCommand<T, R>`, which doesn't compile.
- **A modelled closed use generates its request and handler** (greenfield, developer decisions 2026-12-03). The model
  side is a Command or Query inheriting a generic one with type arguments; see `Intent.Modelers.Services.CQRS`'
  `CONTEXT.md`. `CqrsGenericRequestHelpers.GetClosedUse` finds the Generalization's base end.
  - Request: `ShipOrderIdentifiedCommand : IdentifiedCommand<ShipOrderCommand, bool>, IRequest<bool>, ICommand`. Its
    constructor takes the base's fields first, with the generic parameters closed by the arguments
    (`AddBaseConstructorParameters`), and forwards them to `base(...)`. The arguments are matched to the base's generic
    types by position, which is how the designer stores them.
  - Handler: `ShipOrderIdentifiedCommandHandler : IdentifiedCommandHandler<ShipOrderCommand, bool>,
    IRequestHandler<ShipOrderIdentifiedCommand, bool>`, with an `async` `Handle` that starts as
    `return await base.Handle(request, cancellationToken);` (`await base.Handle(...)` for a void Command). It was
    generated without `async` until 2026-12-08, and since the signature is fully managed, a developer who added `async`
    to await something before `base.Handle` lost it on the next run. It is `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]`, like
    every other handler body (developer decision 2026-12-07, after a review of the MediatR example app). A closed use can
    declare fields of its own (`RequestedBy`), and its `Handle` is the only code that sees the closed type, so the body
    has to be the developer's. It was first fully managed, which left those fields reachable only by casting inside the
    open handler. Rejected: a `protected virtual` handle on the open handler for the closed handler to override, which
    still receives the base type. The CRUD modules never take over a closed handler's body: they only implement handlers
    registered through `RegisterAsProcessingHandlerForModel`, which the closed handler doesn't call, so it is always
    `Body = Mode.Ignore` rather than `GetHandleMethodIntentManagedAttribute()`. The same holds for Mediator and Wolverine.
    The constructor is Merge mode and generated parameterless, so the
    developer wires `base(...)` and any abstract hook overrides. The template can't know what the hand-written open
    handler's constructor takes. Until the developer wires it, the project doesn't compile when the open handler's
    constructor takes parameters. That is accepted, like any handler stub.
  - Rejected: an independent stub per closed use (the shared logic wouldn't be reused), and composition (injecting the
    open handler). The open handler is abstract, so it can't be resolved from DI.
  - The request and handler templates add the Command and Query model templates as type sources only when the request
    is a closed use. So the output for every other request is unchanged.
  - Proven before templating: a hand-written reference in the scratch app ran through MediatR's ordinary scan (closed
    send returned the inner result; the same id took the duplicate path). The generated output matched the reference,
    except for the developer-wired constructor. A Software Factory rerun left the developer's constructor and override
    untouched.
  - An abstract request (Allow Abstract) is emitted `abstract`.
  - Validation of inherited fields is `Intent.Application.MediatR.FluentValidation`'s: the closed use's validator
    includes the generic base's validator. See that module's `CONTEXT.md`.
- **Exposure and the other hosts are not generic-aware** (deferred). A generic request with HTTP settings produces
  broken code, as a generic Service Operation does today. A closed use is non-generic and resolves by name everywhere,
  but a host that maps fields into its constructor sees only the closed use's own fields, not the inherited ones.
- **Invocations of generic requests are written by the agent, not generated** (developer decision 2026-12-08: mapping is
  legacy, and AI writes handler bodies). Measured at runtime in `Tests/CqrsGenerics.MediatR`
  (`scratch/Spikes/CqrsGenericsMediatRCheck`) and the `CqrsGeneric.Invocations` scratch app
  (`scratch/Spikes/MediatRInvocationsCheck`), each running its real `AddApplication()` pipeline against handlers written
  per the skill: the closed use runs its own `Handle` and the included base validator, for a Command, a void Command, a
  collection and a Query, and two closed uses with the same type arguments each run their own handler.
  - An invocation without a mapping never reaches `SendOnMediatorInteractionStrategy` (`IsMatch` needs exactly one
    mapping), so the Software Factory completes and the handler body is the agent's. The `mediatr-command-handler` and
    `mediatr-query-handler` skills say how: send the closed use, filling the inherited fields; never the generic request
    itself, which isn't a MediatR request (see "Only closed uses carry MediatR interfaces"). They also say to forward
    a dependency added to the open handler's constructor through every closed handler's constructor.
  - A Command or Query that invokes a generic request itself, with or without type arguments, shows a designer warning
    from the Command and Query Element Extensions: "MediatR can't send IdentifiedCommand<ShipOrderCommand, bool>: it
    only dispatches non-generic messages. Invoke a closed use of IdentifiedCommand instead." (Mediator's approved text,
    reused with the name changed, developer decision 2026-12-08.)
  - A mapped invocation of a closed use generates and compiles: `new ShipOrderIdentifiedCommand(command: default,
    id: default, requestedBy: …)`, because the mapping can only reach the closed use's own fields. Not a crash, but the
    inherited fields are always `default`.
  - A mapped invocation of an open generic can't be modelled today: Intent's mapping model can't build a generic target
    (the Invocation Mapping dialog fails with `__treeViewId`; a scripted `mapEnd` throws and leaves the designer unusable
    until its unsaved changes are discarded). Reported for the Intent client.
  - The strategy still resolves the invoked request's response without `.Element` (`GetResponseElement`: matched by id
    against the request's generic types, then taken from the invocation's type arguments), so the Software Factory
    doesn't stop once such a mapping can be created. Rejected: emitting `// TODO` plus `throw` for every generic
    invocation. The invocation already carries the type arguments, so a mapped one can be generated once the client
    allows it.

## Gotchas / footguns

- **Never read a request's response type through `TypeReference.Element`** (4.8.0, generic Commands and Queries).
  A Command or Query can return one of its own generic parameters (`IdentifiedCommand<T, R> : R`). Intent can't load an
  element's type reference to its own generic parameter: reading `TypeReference.Element` throws
  `ElementException: Failed to find type-reference element`, and the Software Factory run stops. A Service Operation
  returning its own `T` fails the same way, and the drift engine records it as known
  (`operation.returns.cases.md`, "generic-operation-returns-its-type-parameter-unloadable"). Members typed with the
  parent's generic parameter (`Command : T`) load fine. So every response-type read in the request and handler
  templates goes through `CqrsTemplateHelpers.GetResponseTypeName`. It matches `TypeReference.ElementId` against the
  request's own `GenericTypes` ids and only falls back to `GetTypeName(typeReference)` for any other type, so the
  output for non-generic requests is unchanged. A new read of the response type must use the helper too.
  `SendOnMediatorInteractionStrategy` follows the same rule through `GetResponseElement` (see "Invocations of generic
  requests" above).
- **Type-source order decides collection types in `CommandModels` / `QueryModels`** (found 2026-12-01). A type
  source keeps the collection formatter that was the default when it was added, so sources added before
  `SetDefaultCollectionFormatter(List)` print collections as `IEnumerable<T>`, while the handler template prints
  `List<T>`. A Query returning a collection from such a source declares `IRequest<IEnumerable<T>>` against a handler
  for `List<T>`, and doesn't compile. `Domain.DataContract` (4.7.8) is therefore added after the formatter. The
  `Domain.Enum` and `Contracts.Enum` sources still sit before it, so a Query returning a collection of enums likely
  has the same mismatch; that predates the Data Contract work and was left alone.
- **Priority-4 tie** between `ValidationBehaviour` and `MessageBusPublishBehaviour` — see above.
- **String-based stripping of `MessageBusPublishBehaviour`** by NSB/MassTransit interop — a class
  rename silently breaks two other modules with no compile error.
- **`EventBusInterface`/`MessageBusInterface` role overlap** — the `if` check order in
  `GetBusVariableName`/`GetMessageBusInterfaceName` is significant, not incidental.
- **`.NET`-version-conditional `cancellationToken` argument** duplicated across 5 files rather than
  centralized.
- **`SendOnMediatorInteractionStrategy` is registered inside `CommandHandlerTemplateRegistration.GetModels`**,
  not a factory-extension `OnBeforeTemplateRegistrations` hook — an easy place to miss when
  auditing where a strategy gets wired up. It's registered once and matches both Commands and
  Queries, so the Query registration class does not re-register it.
- **`Mediator12Migration`** in `CommandHandlerTemplatePartial.cs` strips residual `return
  Unit.Value;` statements left over from MediatR v11→v12 removing `Unit` for void-returning
  requests — evidence this module has had to migrate previously-generated consumer code across a
  breaking upstream API change via `ITemplateMigration`, not just a settings toggle.
- **`Migration_04_03_00_Pre_00`** renamed a bespoke `Authorize` stereotype to the shared `Security`
  stereotype — `CommandModelStereotypeExtensions`/`QueryModelStereotypeExtensions` still carry a
  comment admitting they're "manually copied from Intent.Modules.Metadata.Security from what is
  normally generated" — a manual duplication that can silently go stale.

---

## Module settings and stereotypes

| Setting | Owner | Gates |
|---|---|---|
| `ConsolidateCommandQueryAssociatedFilesIntoSingleFile` | this module | File-layout axis |
| `UsePreCommercialVersion` | `Intent.Application.DependencyInjection.MediatR` | MediatR license-key emission |
| `UseAmbientTransactions` / `AutomaticallyPersistUnitOfWork` | `.Behaviours` | Passed through to `UnitOfWorkBehaviourTemplatePartial`'s shared `ApplyUnitOfWorkImplementations` helper |

| Stereotype/marker | Applies to | Gates |
|---|---|---|
| `Secured`/`Unsecured` | Command/Query models | `[Authorize]`-equivalent attribute via `CqrsTemplateHelpers.AddAuthorization` |
| `IBypassPipelineValidation` (interface, not a stereotype) | Command/Query implementations | Short-circuits `ValidationBehaviour` |

`.imodspec` `<interoperability>` auto-installs, when detected: `Intent.AzureFunctions.Dispatch.MediatR`,
`Intent.HotChocolate.GraphQL.Dispatch.MediatR`, `Intent.Application.MediatR.Behaviours`,
`Intent.Application.MediatR.CRUD`, `Intent.Application.MediatR.FluentValidation`,
`Intent.MediatR.DomainEvents`, `Intent.Dapr.AspNetCore.StateManagement`,
`Intent.EntityFrameworkCore(.Repositories)`, `Intent.Application.AutoMapper`,
`Intent.Application.Dtos.Mapperly` — this module is deliberately the root of a family that
self-assembles based on what else is installed.

---

## Designer validation: inheritance this module can't generate yet

- **The Command and Query Element Extensions warn about inheritance the templates can't generate yet**
  (developer decision 2026-12-08): a base with no generic types, a request that inherits a generic one but declares
  generic types of its own, and a chain. The checks run before the default-value check below, in the same Validate
  Function, because a function returns one message. They're warnings, not errors (developer decision): the modeller
  can still generate and hand-write the unsupported part. The messages name MediatR, so the modeller can tell an
  implementation limit from a modelling error.
- **Why here and not in `Intent.Modelers.Services.CQRS`.** Each shape is valid C#; it's blocked only because the
  templates read just the direct base (`GetClosedUse`, `AddBaseConstructorParameters`) and hosts, interactions and
  validators don't map inherited fields. The CQRS designer keeps only what holds for every stack (one base, same
  kind, every type argument set, a matching return type). Rejected: one shared metadata module for the three
  dispatchers (none exists, and `Intent.Modules.Application.Cqrs.Shared` is source-only).
- **`Intent.Application.Mediator` and `Intent.Application.Wolverine` carry the same checks**, each naming itself.
  Keep the three scripts identical apart from the name. When a dispatcher starts generating one of these shapes,
  remove its check there only.

## Designer validation: default value order on Commands and Queries

- **The warning lives here, not in the designer module.** `designers/MediatR Services Extensions` holds Command and
  Query Element Extensions whose Extension Settings › Validate Function warns when a property without a default
  value follows one with a default value. It exists because `CqrsTemplateHelpers.ShouldSetDefaultValue` silently
  drops any default that is not part of the trailing run, so the warning belongs to the module whose template drops
  it. Rejected: leaving it in `Intent.Modelers.Services.CQRS` (its home until 6.0.8). There it fired in applications
  that generate no constructor at all.
- **Intent appends an extension's Validate Function; it does not replace the element's own.** The client evaluates
  `settings.validateFunctions` as an array, so every installed module's check runs and each one adds its own
  message. The generated XML calls it `validateFunctionOverride`, but nothing is overridden.
- **Ungated.** Commands and Queries always get a constructor, so there is no setting to check.
- **`Intent.Application.Wolverine` carries an identical check.** The two modules are alternative dispatch
  implementations and are never installed together, so neither guards against the other. Keep the two scripts
  identical.
- **Version contract with `Intent.Modelers.Services.CQRS`:** the floor is 6.0.9 (written against `6.0.9-pre.0`), the
  first version without its own copy of the check. That module's `<interoperability>` updates this one to 4.7.6 in
  return. Lowering either side lets an application run both copies (a duplicate warning) or neither.

---

## How this compares to `Intent.Application.Wolverine`

`Intent.Application.Wolverine`'s CONTEXT.md explicitly credits this module's constructor-generation
shape (§1/axis 2 above) as the pattern it mirrors, and cross-references these exact pipeline
priorities to justify its own middleware ordering. The two modules diverge deliberately, not
accidentally, in one place: this module's Commands/Queries **must** implement `IRequest<T>`/
`IRequestHandler<TReq,TResp>` because MediatR's entire dispatch model is built on those interfaces
— there's no way around that coupling here. Wolverine's own anti-pattern list explicitly forbids
the equivalent (`IWolverineHandler`/`[WolverineHandler]` marker interfaces) because Wolverine
discovers handlers by naming convention instead, so it can and does avoid the coupling MediatR is
forced into. A new mediator-library module should decide early which side of that line its own
library falls on, rather than assuming either shape is "the" correct one.

Similarly, because this module's model-generation guarantees a constructor unconditionally,
`SendOnMediatorInteractionStrategy` never has to *detect* whether one exists at a given call site —
Wolverine's own dispatch code does have to detect it, precisely because Wolverine's message types
don't universally get a generated constructor the way Commands/Queries here always do.
