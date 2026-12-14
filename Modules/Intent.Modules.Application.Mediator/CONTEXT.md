# Context: Intent.Application.Mediator

## Purpose

Generates a CQRS dispatch stack on the source-generated Mediator library (`Mediator.Abstractions` and
`Mediator.SourceGenerator` 3.0.2) in place of MediatR (licensing exit) or Wolverine. It is the core of a
family: DomainEvents, FluentValidation, Controllers dispatch and FastEndpoints dispatch plug into it, and
EF Core, MassTransit, NServiceBus and Eventing.Wolverine each carry a small Mediator seam.

What sets it apart from the MediatR and Wolverine modules: **an AI writes every handler body.** Commands,
queries and their interactions are modelled, but no field mappings are, and `Intent.Application.DomainInteractions`
and `Intent.Application.CQRS.CRUD` are never used. The module generates stubs, skills and designer
rules; it never turns interactions into code.

The design source is `intent/.plans/2026-10-13-mediator-dispatch-modules.mdx` (decisions D# from the spike in
`Spike/MediatorSpike`, G# from planning). This file records what implementing it taught us.

## Architectural Decisions

- **The core owns the whole pipeline list, and seams only remove items.** `MediatorConfiguration` builds
  `options.PipelineBehaviors` as one literal `CSharpCollectionExpression` in a fixed order (Logging,
  UnhandledException, Performance, Authorization, MessageBusPublish, Validation, UnitOfWork, outermost first).
  Rejected: letting each module insert its own behaviour, as MediatR modules do. The Mediator source generator
  reads `PipelineBehaviors` as a literal at compile time, `CSharpCollectionExpression` has no ordering support,
  and a computed or reordered array silently produces no pipeline.
- **Each behaviour is included only when its own `CanRunTemplate()` passes.** `GetTypeName(templateId)` alone is
  not a valid check: a template of this always-installed module resolves its type name even when it would be
  skipped, so the pipeline would reference a class that is never generated. `GetPipelineBehaviours` finds the
  instance and asks it. The Validation item is the one exception to "in this module": it is resolved through the
  `Infrastructure.Mediator.Dispatch.Behaviours.ValidationBehaviour` role, which FluentValidation fills.
- **The behaviours live in Infrastructure, as Wolverine's middleware does** (developer decision, 2026-10-20). All
  seven, FluentValidation's included, have role `Infrastructure.Mediator.Dispatch.Behaviours.{Name}` and location
  `Dispatch/Behaviours`, mirroring Wolverine's `Infrastructure.Wolverine.Dispatch.Middleware.{Name}` at
  `Dispatch/Middleware`. They sit beside `MediatorConfiguration`, which lists them; Infrastructure references
  Application, so they still reach `ICommand`, `ICurrentUserService`, the bus and unit-of-work interfaces. The
  template ids did not change, so every module that finds a behaviour by id (EF Core, Eventing.Wolverine,
  FluentValidation) is unaffected. Rejected: MediatR's placement in `Application.Common` (`Common/Behaviours`), which
  this module copied until then. `MessageBusFlushOwner` is not a behaviour and stays at `Common/Eventing` in
  Application.
  - `SequentialNotificationPublisher` sits beside them, at role `Infrastructure.Mediator.Dispatch.SequentialNotificationPublisher`
    and location `Dispatch` (developer decision, 2026-10-20, in `1.0.0-pre.2`). It is dispatch machinery, not
    configuration; `MediatorConfiguration` alone stays in `Configuration`. Its template id did not change, and no module
    outside the core looks it up, so the move touches nothing else. Existing applications keep the file in
    `Configuration` until its Template Output is moved; the merge then adds the `...Infrastructure.Dispatch` using itself.
  - In Infrastructure the `TRequest` constraint is written `global::Mediator.IMessage`. The NServiceBus package adds
    `global using NServiceBus;` to that project, and its `IMessage` made the bare name ambiguous (CS0104, found in
    `Tests/TestMediator.Nsb`). `UseType` cannot see global usings that come from a package, so it would not qualify
    the name itself. The FluentValidation `ValidationBehaviour` does the same.
  - An output, once placed, stays put on a reinstall. An application that installed an earlier pre-release keeps its
    behaviours in `Application/Common/Behaviours` until their Template Outputs are moved to the Infrastructure
    project (or the module is uninstalled and reinstalled). After the move, the merge keeps the old
    `using {App}.Application.Common.Behaviours;` in `MediatorConfiguration.cs`, which no longer compiles; delete that
    line once and regeneration leaves it out (seen in `Tests/TestMediator.Nsb`, 2026-10-20).
- **Logging, UnhandledException, Performance and Authorization are always generated** (developer decision,
  2026-10-20), as Wolverine's middleware is. Rejected: the plan's opt-in settings (D9, the three `Enable ...
  behaviour` switches, removed with their Mediator Settings group) and gating Authorization on Identity plus a
  secured request. Without Identity, `AuthorizationBehaviour` is a pass-through (`return next(message,
  cancellationToken);`): no request can be secured there, because `CqrsModelTemplateHelpers` raises an
  `ElementException` for one that is. Wolverine's equivalent is an empty middleware class; Mediator needs a `Handle`
  to be a valid `IPipelineBehavior`.
- **Behaviours name the message parameter `message`; handlers keep `request`** (`1.1.2-pre.1`, 2026-12-02, after a
  client migrating from MediatR had SonarCloud report S927 on every behaviour). Mediator's `IPipelineBehavior.Handle`
  and `MessagePreProcessor.Handle` declare `TMessage message`; the MediatR-era name `request` differs from it.
  Behaviours are fully generated, so the rename is free. Handlers are not renamed although Mediator declares
  `command` / `query` there: their bodies are AI-written and kept, and a signature rename would leave every existing
  body referring to a `request` that no longer exists. The structured-log property stays `{@Request}`, so log queries
  keep working.
- **`AuthorizationBehaviour.Handle` delegates each check to a private method** (`EnsureAuthenticatedAsync`,
  `EnsureInAnyRoleAsync`, `EnsureAnyPolicyAsync`; `1.1.2-pre.1`). The inline version scored cognitive complexity 27
  in SonarCloud (a client report), above the default limit of 15. The role and policy checks share one emitting
  helper in the template (`AddAnyOfCheck`) because they have the same shape: a blank value requires nothing,
  otherwise at least one item must pass or `ForbiddenAccessException` is thrown. Behaviour is unchanged.
- **`MessageBusFlushOwner` lives in the core** (G12), registered scoped, beside `MessageBusPublishBehaviour`.
  The flush owner lets a unit of work that spans a nested command (an integration handler Invoking a command)
  defer the flush to whoever owns the transaction, so messages never leave before the commit.
- **No Intent.Mediator.Common module.** Wolverine needs `Wolverine.Common` because Application and Eventing both
  contribute to `WolverineConfiguration` and to host registration. Here the core owns the whole pipeline list and
  eventing modules only remove the tagged flush item, so `MediatorConfiguration` lives in the core.
- **`UnitOfWorkBehaviour` uses `ApplyUnitOfWorkImplementations` with `fieldSuffix: "dataSource"`** so the field is
  named `_dataSource`; EF Core's external-transaction guard keys on that field name.
- **Handlers are Merge stubs** (G4): class `Merge, Signature = Fully`, `Handle` with `Signature = Fully`, an
  `IntentInitialGen` TODO and `throw new NotImplementedException`. The AI replaces the body, regeneration keeps it.
  RoslynWeaver strips the `// IntentInitialGen` line when it writes a new stub, so the generated file never holds it.
  The skills therefore tell an agent to look for `Handle` bodies that still throw `NotImplementedException`, not for
  the marker (corrected in `1.0.1-pre.0`; earlier skills named the marker and found nothing).
- **AI guidance travels as designer rules and generated skills, never as AI tasks.** AI task providers
  (`AITasksFactoryExtension` + `TemplateAITask`) are deprecated (developer decision, 2026-10-14), so the planned
  "Implement Command/Query Handler" (G16) and "Finish Integration Event Handler" (G17) tasks were removed. What they
  carried now lives in two places. The `AI Settings` rules on the Command, Query and Integration Event Handler element
  extensions reach an agent while it edits the model: they say the handler is AI-written and must be written or
  updated once the Software Factory has generated it. The generated skills say how, and include a "finding the work"
  section: search for `Handle` bodies that still throw `NotImplementedException` after a run, and for integration
  handlers, check for a `HandleAsync` without `Body = Mode.Ignore` whose subscription has an Invoke or an unmapped
  Publish/Send. Accepted cost: nothing proactively flags an unwritten handler; an agent that neither edits the model
  nor loads the skill will not find it. The skill text alone is the rule for that agent.
- **Satellites add their own guidance to the core's skills; the core's skill text names no satellite.** The
  `mediator-command-handler` skill has no Validator section of its own. `Intent.Application.Mediator.FluentValidation`
  injects one with a factory extension (`BeforeSection("Workflow", ...)`), so it appears only when that module is
  installed (developer decision, 2026-10-20). Rejected: unconditional text in the core ("when the command has a
  validator"), which tells an agent in an app without validation about files that do not exist. The skill is generated
  once per AI harness, so a satellite must use `FindTemplateInstances`, not `FindTemplateInstance` (which throws on the
  duplicates).
  - Since `1.1.1` the skills have no `Workflow` or `Output expectations` sections (trimmed to the evaluated text; see
    `Intent.Application.MediatR`'s `CONTEXT.md`, "Handler skills: trimmed text, no pointer rule"). FluentValidation's
    `BeforeSection("Workflow", ...)` therefore falls back to appending, so its Validator section now follows "Read the
    model first" and precedes the persistence and mapping sections, which register later. That order reads correctly
    and was accepted rather than changing the satellite. A satellite added later should anchor on a section that
    exists (`Rules`, `Read the model first`) or append.
- **No pointer rule; the description follows the consolidation setting.** The handler skills' descriptions name the
  handler file through `{{handlerExample}}`: `*Command.cs` / `*Query.cs` when **Consolidate Command/Query associated
  files into single file** is on, `*CommandHandler.cs` / `*QueryHandler.cs` when off. Why there is no glob-scoped
  pointer rule is recorded in `Intent.Application.MediatR`'s `CONTEXT.md` (evaluation §17 of the skills inventory).
- **The Integration Event Handler rule is back.** It was first removed to keep the core free of the EventInteractions
  modeler, but the Software Factory re-adds that modeler to the imodspec from `modules.config` regardless, and with
  the Finish task gone the rule is the only model-side carrier of the takeover check.
- **No registration factory extension in the core.** A scaffolded `MediatorRegistrationFactoryExtension` was removed
  from the model: the `MediatorConfiguration` template registers `AddMediatorConfiguration` itself through a
  `ServiceConfigurationRequest`. A stale element would keep its id in the imodspec.
- **One icon for the whole family** (developer decision, 2026-10-20). The upstream library has no logo, so all five
  Mediator modules share the same icon: a teal circular badge with a central hub joined to four parts that only
  connect through it, which is the mediator pattern itself. A bolt in the hub (fast, source-generated dispatch) is
  hidden by an SVG media query below 30px, where it would only blot the hub. The Dispatch modules share it too,
  unlike MediatR's dispatch modules, which each have their own. Rejected: code brackets around a diamond (applied
  first, then replaced: it said "fast generated code", not "mediator", and blurred at list size), an "M" monogram
  (easy to confuse with MediatR), a three-node hub (reads as the "share" icon) and six spokes (busy at 16px).
  Teal keeps it apart from MediatR's blue and Intent's own. A new Mediator module should reuse this icon.

- **Consolidating a command or query with its handler and validator follows MediatR's mechanism.** With the setting on,
  `CommandModels` / `QueryModels` drop the per-request sub-folder and namespace (`CqrsModelTemplateHelpers.GetCqrs*`),
  fulfil the `Application.Command.Handler` / `Application.Query.Handler` and `Application.Validation.Command` /
  `Application.Validation.Query` roles (as MediatR's do, so a role lookup filtered on `CanRunTemplate()` still finds the
  file the class is written to; the handler and validator templates keep their roles too) and call the handler template's static
  `Configure` to build the handler class into their own file. The handler templates still register, so their type names
  resolve, but `CanRunTemplate()` is false. The handler skills and the models file's AI context change their wording with
  the setting, so an agent searches `*Command.cs` / `*Query.cs` instead of `*Handler.cs`.
  - **The setting is the core's own, not MediatR's** (developer decision, 2026-10-29). A MediatR value therefore does not
    carry over on a swap; the README's migration steps say to turn it on. Rejected: reusing MediatR's `CQRS Settings`
    group id, which would keep the value. A group's id is its Module Builder element id, a designer script cannot create
    an element with a chosen id, and a hand edit of `<moduleSettings>` in the imodspec is overwritten on the next run.
    Also rejected: an on-install migration copying MediatR's value (more code for a one-off switch), reading MediatR's
    group id directly (the value disappears once MediatR is uninstalled), and putting it in Mediator.DomainEvents' group
    (it would only exist with that module installed).
  - Changing the setting in an application with written handlers moves the handler classes to other files, and the
    merge does not carry a body across. Same as MediatR; documented in the README rather than migrated.
- **Generic Commands and Queries carry the Mediator interfaces on their closed uses, never on the open types**
  (`1.2.0-pre.0`, user decision 2026-12-07, plan `intent/.plans/2026-12-04-cqrs-generics-mediator-wolverine.mdx` in
  Intent.Modules, callout `w-mediator-closed`). The open request is `IdentifiedCommand<T, R> where T : ICommand<R>`
  with no Mediator interface, and the open handler is a plain `abstract IdentifiedCommandHandler<T, R>` with
  `ValueTask<R> Handle(IdentifiedCommand<T, R> request, CancellationToken)`. A closed use adds the interfaces itself:
  `ShipOrderIdentifiedCommand : IdentifiedCommand<ShipOrderCommand, bool>, ICommand<bool>` and
  `ShipOrderIdentifiedCommandHandler : IdentifiedCommandHandler<ShipOrderCommand, bool>, ICommandHandler<ShipOrderIdentifiedCommand, bool>`,
  whose `Handle` delegates to `base.Handle`. Spikes on `Mediator.SourceGenerator` 3.0.2, scratch consoles in the
  Intent.Modules worktree (`scratch/Spikes`):
  - **Open types with the Mediator interfaces break the build of any application with pipeline behaviours**
    (`OpenOnly`, 2026-12-07). The generator registers every behaviour for every message, including the open one, and
    writes `IPipelineBehavior<IdentifiedCommand<T, R>, R>` with unbound `T` and `R` (CS0246). Every generated
    application configures at least four behaviours (see "An empty pipeline is legal, but no longer arises"). The first
    spike (2026-12-02) configured no behaviours, so it saw only the `MSG0003` / `MSG0005` warnings and recorded the
    opposite decision; that entry is superseded by this one.
  - **Interfaces on the closed types only** (`MediatorClosedOnly`) builds with 0 warnings, with two behaviours
    configured. Each send runs the closed `Handle` once, the open `Handle` once and the inner handler once. The
    pipeline runs on the closed message, then on the inner request the open handler sends. The duplicate path works.
    The void (`RetryCommand<T> where T : ICommand`, closed use `: ICommand`) and Query (`IQuery<R>`) variants pass too.
  - The generator routes only non-generic message types: a constructed `IdentifiedCommand<X, R>` is never dispatchable.
    Since the open request carries no Mediator interface, a typed `Send` of it doesn't compile, and `Send((object)…)`
    fails with `InvalidMessageException` ("Tried to send/publish invalid message type to Mediator", measured 2026-12-08
    in `scratch/Spikes/CqrsGenericsMediatorCheck`; the 2026-12-02 spike's `MissingMessageHandlerException` was for an
    open type that still carried the interface). So a closed use is always a non-generic message subclass. MediatR and
    Wolverine moved to this same shape on 2026-12-08 (see their `CONTEXT.md`).
  - Rejected: subclassing a closed handler from an open handler that implements `ICommandHandler<IdentifiedCommand<T, R>, R>`
    (the shape the parent plan assumed). The open interface is what breaks the build. Also rejected: leaving generics
    off Mediator, which lets a modelled generic request break the application's build.
  - **Templating.** The helpers come from the shared `Intent.Modules.Application.Cqrs.Shared` source project
    (`CqrsGenericRequestHelpers` with `CqrsGenericConstraintRules.Mediator`), shared with MediatR, Wolverine and the
    three validation modules. The open request gets its generic parameters and the constraint but no interface; the open
    handler is `abstract` with no handler interface, and its constructor and `Handle` are `protected` (2026-12-08); a
    closed use gets its generic base, its own `ICommand<R>` / `IQuery<R>`, a forwarding constructor, and a handler whose
    `async` `Handle` starts as `return await base.Handle(...)` and is `Body = Mode.Ignore`, like every other handler
    body, so the closed use's own fields can be used there (developer decision 2026-12-07; the reasoning and the
    rejected alternative are in `Intent.Application.MediatR`'s `CONTEXT.md`). It was generated without `async` until
    2026-12-08; with the signature fully managed, a developer who added `async` lost it on the next run. The consolidated `Configure` path builds the same handler into the request's file. Every return-type read
    goes through `GetResponseTypeName`, never `TypeReference.Element`. Commands and Queries marked abstract generate
    abstract classes.
  - **Verified** in `Tests/TestMediator.Publisher` (separate files) and `Tests/TestMediator.Consolidated` (consolidated)
    with the same case set (`IdentifiedCommand<T, R>`, `IdentifiedQuery<T, R>`, void `RetryCommand<T>`, collection
    `BatchCommand<T>`, a closed-use Command with its own field, a closed-use Query): both build with no source-generator
    errors or warnings, rerun with 0 changes, and their integration tests send both closed uses through the pipeline.
    Publisher needed `Intent.Application.Dtos.Pagination` 4.2.3-pre.0, which stops reading a generic Query's own-generic
    return type through `.Element`.
  - The interoperability entry that installs `Intent.Application.Mediator.FluentValidation` is `1.1.0-pre.0`, the first
    that validates generic requests (see "imodspec interoperability" below for the older pins).

## Invariants & Constraints

- **The seam contract is metadata, not text.** `MediatorConfiguration` tags the `AddMediator` invocation with
  `mediator-config` and exposes the collection under `mediator-pipeline`. Every item carries `mediator-behaviour`
  (its name), and the flush item also `eventbus-flush`. A seam finds the invocation by metadata and removes the
  item with `collection.Statements.Remove(item)`.
  - `AddItem` does not set `Parent`, so `CSharpStatement.Remove()` throws on a collection item, and a recursive
    statement search never reaches inside the `PipelineBehaviors` assignment. Do not "simplify" a seam to
    `statement.Remove()`.
  - Seams run in `AfterBuild` at priority 1000; the items are added in an `OnBuild` of this template, so they exist.
- **An empty pipeline is legal, but no longer arises.** Probe (throwaway project, `PipelineBehaviors = []`): the
  source generator accepts an empty literal array, and `Tests/TestMediator.WolverineSubscribeOnly` generated one and
  ran while Logging, UnhandledException and Performance were opt-in. Those three and Authorization are now always in
  the list, so the pipeline always has at least four items. A subscribe-only Eventing.Wolverine app must still not
  get the flush item: putting it back made all that app's tests fail.
- **`NugetPackages` declares Mediator.SourceGenerator with `PrivateAssets=all`.** Declare every NuGet dependency in
  the template constructor, never in an `OnBuild`.
- **Authorization is never silently off:** a secured command or query in an app without Identity raises an
  `ElementException`. That error is what makes the pass-through `AuthorizationBehaviour` safe.
- **Hard-resolved ids and what they mean for the imodspec.** `MediatorConfiguration` calls the throwing
  `GetTypeName("Intent.Application.DependencyInjection.DependencyInjection")` for the assembly marker, so
  `Intent.Application.DependencyInjection` is a real dependency. `CqrsModelTemplateHelpers` / `AuthorizationBehaviour`
  use `Intent.Modules.Metadata.Security` (`SecurityModelHelpers`), so `Intent.Metadata.Security` is a real dependency.
  Neither is in `modules.config`, so the Software Factory does not add them: both are **hand-added** in the imodspec
  (added-if-absent, never pruned). Everything else from `Intent.Application.Identity` and `Intent.Eventing.Contracts`
  is resolved optionally (`TryGetTypeName`, `DoNotThrow`, `CanRunTemplate`), so neither is a dependency.
  `Intent.Modules.Constants`, `Intent.Modules.Common.UnitOfWork` and the `Intent.Modules.Security.Shared` shared
  project compile into the module; `Intent.Common.UnitOfWork` is declared because its behaviour is applied at generation.
- **Domain and Eventing modelers are in the imodspec but not needed.** They appear because they are in
  `modules.config` (installed for designer context), and the Software Factory re-adds them while they are there. No
  C# or designer-settings reference to them exists. To stop shipping them, uninstall them from the module application
  (never edit `modules.config` by hand). `Intent.Modelers.Services.EventInteractions` **is** needed: the
  `Mediator Services Extensions` designer settings extend its Integration Event Handler element type.
- **The Command and Query element extensions also warn about inheritance the templates can't generate yet**
  (developer decision 2026-12-08): a base with no generic types, a request that inherits a generic one but declares
  generic types of its own, and a chain. Warnings, naming Mediator, from the extensions' Validate Function, which
  Intent runs as well as the CQRS designer's own. `Intent.Application.MediatR` and `Intent.Application.Wolverine`
  carry the same checks; the reasoning and the rejected alternatives are in MediatR's `CONTEXT.md`.
- **They also warn when a Command or Query invokes an open generic request** (developer decision 2026-12-08, wording
  approved): "Mediator can't send IdentifiedCommand<ShipOrderCommand, bool>: it only dispatches non-generic messages.
  Invoke a closed use of IdentifiedCommand instead." The generic request isn't a Mediator message (see the spike entry
  above), so such an invocation models a send that can't run, even with its type arguments set. MediatR and Wolverine
  carry the same warning since they moved to the closed-only shape (2026-12-08). The check runs after the inheritance
  checks. Verified in `Tests/TestMediator.Publisher` and `Tests/CqrsGenerics.Mediator`: the open-generic invocation
  showed the warning, a closed-use invocation none.
  - Not covered: an Integration Event Handler's invocations. They hang off its subscription association end, which an
    element extension can't see. The `mediator-integration-event-handler` skill is the only guard there.
- **The `mediator-command-handler` and `mediator-query-handler` skills tell the agent to send the closed use** of a
  generic request (filling the inherited fields) and never the constructed generic, for the same reason, and to
  forward a dependency added to the open handler's constructor through every closed handler's constructor. Runtime
  check (2026-12-08, `Tests/CqrsGenerics.Mediator`, `scratch/Spikes/CqrsGenericsMediatorCheck` on the app's real
  `AddApplication`/`AddInfrastructure`): closed uses of a Command, void Command, collection and Query each run their own
  `Handle` and the included base validator, and two closed uses with the same type arguments each run their own handler.
- **Settings and designer rules are the only AI guidance the model carries.** The element extensions on Command
  and Query hold `AI Settings` rules (G22); the skills carry the same rule from the other side. An agent that edits
  the model without reading the element's rules misses it — accepted, documented in the README. Integration Event
  Handler carries the same kind of rule (see "The Integration Event Handler rule is back").
- **One setting: "Consolidate Command/Query associated files into single file"** in a "Mediator Settings" group
  (added in `1.0.0-pre.3` at a client's request, 2026-10-29). The three opt-in behaviour switches stay removed (see
  Architectural Decisions), and the `Create implicit domain event handlers` switch (G18) belongs to
  Mediator.DomainEvents, not the core. The FluentValidation satellite reads this group by its ids, so the group and
  setting ids are a contract with it: recreating either element in the Module Builder gives it a new id and silently
  stops validators folding in.

## Module Interactions

- **Intent.EntityFrameworkCore** — `UnitOfWorkExternalTransactionExtension` gains a Mediator branch that finds
  `Intent.Application.Mediator.UnitOfWorkBehaviour` by id and inserts the `HasDbTransaction()` guard. It emits
  `next(<first parameter of Handle>, cancellationToken)` itself, reading the name from the method (from EF Core
  `5.3.2-pre.0`; before that it matched the literal `next(request, cancellationToken)`). An EF Core older than that,
  paired with core `1.1.2-pre.1` or later, emits `next()`, which does not compile, so the imodspec floor on EF Core
  moved with the parameter rename.
- **Intent.Eventing.MassTransit / NServiceBus / Wolverine** — under a transactional outbox they remove the
  `eventbus-flush` item by id (`Intent.Application.Mediator.MediatorConfiguration`); no project reference.
  MassTransit's consumer and Wolverine's integration-event middleware claim `MessageBusFlushOwner`.
- **Intent.QuartzScheduler** — CommandModels and QueryModels fill `Application.Contract.Command` / `Application.Contract.Query`,
  as MediatR's do (added in `1.0.1-pre.0`, 2026-11-03, after a client report that a job linked to a command could not
  generate). The Scheduled Job template resolves the command's template in `OnBuild` and emits `Mediator.ISender` when
  its id is `Intent.Application.Mediator.CommandModels`; no project reference. JsonPatch's `TryGetTypeName` on the
  role now resolves the Mediator command type.
- **Intent.Hangfire** — same seam as Quartz: from Hangfire `1.0.14-pre.0` (2026-11-09) the Hangfire Job template
  resolves the command's template in `OnBuild` and emits `Mediator.ISender` for this module's CommandModels. Before
  that it emitted `using MediatR` and `ISender`, so a job linked to a command did not compile under Mediator.
- **Satellites** (DomainEvents, FluentValidation) reference this project with `PrivateAssets=All`; the dispatch
  modules use string ids. The ids other modules depend on are listed in the plan under "Template ids other modules
  depend on"; renaming or moving any of those elements in the Module Builder breaks them silently.
- **imodspec interoperability.** Detects Controllers, FastEndpoints, FluentValidation and DomainEvents and installs the
  matching satellite at `1.0.0-pre.1` (FluentValidation at `1.0.0-pre.2`, the first that folds validators into the
  command or query file), and every satellite declares the core at `1.0.0-pre.1` (FluentValidation at `1.0.0-pre.3`,
  the first core with the Mediator Settings group it reads). These family links are
  hand-maintained, and the Software Factory keeps a raised version. Move them together: FluentValidation `pre.1` fills
  the `Infrastructure.Mediator.Dispatch.Behaviours.ValidationBehaviour` role, and a `pre.0` core looks for the old one,
  so a mixed pair silently loses validation (found 2026-10-20, when they were all still at `pre.0`). A satellite's
  pin on the core is a minimum, so it moves only when a contract the satellite uses changes: core `pre.2` (the
  publisher move) changes none, so the satellites still declare `pre.1`. Seam modules are pinned to the pre-release that carries the seam (EF Core
  5.3.2-pre.0, the first that reads the behaviour's parameter name rather than expecting `request`; MassTransit
  7.2.4-pre.0, NServiceBus 1.0.4-pre.0, Eventing.Wolverine 1.0.1-pre.0, QuartzScheduler
  1.0.17-pre.0, Hangfire 1.0.14-pre.0). These must match
  those modules' versions in their own packages; they were bumped for the seams. EF Core Repositories 4.8.2,
  AutoMapper 5.3.10 and Mapperly 1.1.4 are minimum-compatible pins copied from Wolverine's imodspec.
  These pins are recorded here and in the imodspec only; the README names the modules without versions
  (developer decision, 2026-10-14), so a version change never has to be mirrored into it.
- **First generated run (2026-10-15, `Tests/TestMediator.Publisher`).** The core, FluentValidation and Controllers
  dispatch modules generated into an empty Clean Architecture application. Only an empty model has been generated so
  far; handlers, domain events and the runtime seams are not yet exercised.
- **Where the spike scenarios (`Spike/MediatorSpike/README.md`) are covered by generated applications (2026-10-15).**
  Every `Tests/TestMediator.*` application has a hand-owned `*.IntegrationTests` project; handler bodies are the
  reference implementation, so these tests prove the generated pipeline and seams, not AI-written logic.
  S1 CRUD, S2 validation 400 with nothing buffered/committed, S3b anonymous `ISender` dispatch, S7 flush after the
  final commit, S7b outer-owner scope (plus the half the spike could not test: the consumer claims ownership and flushes
  after its own commit) and S8 queries never commit: `TestMediator.Publisher`. S9 FastEndpoints dispatch including the
  400: `TestMediator.Subscriber`. S5/S6: `Tests/TestMediator.RoundTrip` hosts Publisher and Subscriber against one broker.
  S4 and the nested-commit/rollback domain event checks: `TestMediator.Publisher` (an `Order` constructor raises an event whose handler
  sends a command). Pipeline shape, lifetimes and the notification publisher are pinned per application. **Not covered:** the
  spike's in-process domain-event ordering checks (all handlers run one at a time, an event raised by a handler is dispatched in
  the same save), S3 endpoint authorization (ASP.NET
  Core answers before Mediator), S10 handler idempotency (application code, not module behaviour), and the spike's
  `PerformanceBehaviour` reuse and two-async-validators checks.
- **`method.Async()` turns a `ValueTask` return type into `Task`.** The SDK's `Async()` means `Async(asValueTask: false)`,
  which deliberately rewrites `ValueTask` / `ValueTask<T>` to `Task` / `Task<T>`. Every Mediator handler, behaviour and
  the notification publisher must return `ValueTask`, so each template calls `method.Async(asValueTask: true)`. The
  first run generated `async Task<TResponse> Handle` in three behaviours and the publisher; only the behaviours
  failed to compile (CS0738). Any new template here that returns `ValueTask` must use the overload.
- **Not supported in version 1, grouped by what goes wrong.** Not documented in the README (developer decision,
  2026-10-14); recorded here so a future change knows what it would have to fix.
  - *Software Factory crashes:* `Intent.AspNetCore.Controllers.JsonPatch` (any PATCH command; it looks for an
    `IRequest` interface).
  - *AI-written bodies overwritten:* `Intent.Application.CQRS.CRUD` finds handlers by role, sets `Body = Fully` on what
    it fills, and fills query handlers that have no interactions.
  - *Application does not compile:* `Intent.Eventing.MassTransit.RequestResponse` (emits a `MediatR.ISender` consumer),
    gRPC CQRS service, Dapr PubSub. (Hangfire was here until its `1.0.14-pre.0`.)
  - *Silently missing or wrong:* `Intent.Entities.Constants` (skips the Mediator validators), OData query and
    Pagination defaults, Blazor `ScopedMediator`, Modular Monolith, and Azure Functions / AWS Lambda / GraphQL dispatch
    (no Mediator dispatch module exists for them).
  - *Works, minus flush ownership:* Azure Service Bus, Kafka, AWS SQS, Solace, Azure Event Grid and Azure Queue Storage
    eventing get the pipeline flush but not the nested-dispatch flush ownership the MassTransit and Wolverine seams add.
  - *Combined dispatchers:* running alongside `Intent.Application.MediatR` or `Intent.Application.Wolverine` in one
    application is not guarded by the module and not supported.
