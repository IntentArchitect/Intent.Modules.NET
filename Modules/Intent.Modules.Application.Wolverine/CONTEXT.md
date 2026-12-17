# CONTEXT.md — Intent.Application.Wolverine

This document contains durable architectural decisions, constraints, and patterns for the Wolverine module.

## 🏗️ Architectural Constraints & Rules

### 1. Constructor-Based CQRS Models

- Command and Query models in Wolverine generate parameterized constructors by default, assigning values to properties (aligning with the MediatR module pattern).
- If a command/query contains properties that can be constructor-initialized, we map constructor parameters to those properties.
- A default value is kept only on the trailing run of properties that all have one. The rest are silently dropped, so `designers/Wolverine Services Extensions` adds Command and Query Element Extensions whose Validate Function warns about a property without a default after one with a default. Intent appends an extension's Validate Function to the element's own, so each installed module's check adds its own message. `Intent.Application.MediatR` carries an identical check; keep the two scripts identical. No guard between them is needed because the two modules are alternative dispatch implementations and are never installed together.
- The same Validate Function first warns about inheritance the templates can't generate yet (developer decision 2026-12-08): a base with no generic types, a request that inherits a generic one but declares generic types of its own, and a chain. They come first because a function returns one message. `Intent.Application.MediatR` and `Intent.Application.Mediator` carry the same checks, each naming itself; the reasoning and the rejected alternatives are in MediatR's `CONTEXT.md`.
- The same Validate Function ends by warning when a Command or Query invokes a generic request itself rather than a closed use of it (developer decision 2026-12-08, Mediator's approved text with the name changed): "Wolverine can't send IdentifiedCommand<ShipOrderCommand, bool>: it only dispatches non-generic messages. Invoke a closed use of IdentifiedCommand instead." No handler handles the generic request (see "Generic Commands and Queries" below).
- The `wolverine-command-handler` and `wolverine-query-handler` skills cover invoking a generic request (developer decision 2026-12-08: invocations are written by the agent, not generated): invoke the closed use, filling the inherited fields, and never the generic request itself, which fails with `IndeterminateRoutesException`. They also say to forward a dependency added to the open handler's constructor through every closed handler's constructor, and to keep the closed `Handle` public.
- Version contract with `Intent.Modelers.Services.CQRS`: the floor is 6.0.9 (written against `6.0.9-pre.0`), the first version without its own copy of this check. Until 6.0.8 the check lived there and fired even where no constructor is generated. That module's `<interoperability>` updates this one to 1.1.2 in return.

### 2. Controller Dispatcher Constructor Mapping

- When dispatching queries/commands from controllers using Wolverine's dispatcher, dynamically check if the command/query model template contains a constructor.
- If it does, generate the instantiation using constructor syntax:
  ```csharp
  new GetItemByIdQuery(id: id)
  ```
- If it does not, fallback to object initializer syntax:
  ```csharp
  new GetItemByIdQuery { Id = id }
  ```

### 3. Fluent Builder Type Resolution Timing

- Never call `GetTypeName` or `UseType` directly in a template constructor before the `CSharpFile` fluent structure is defined to avoid premature resolution.
- Instead, invoke type resolutions inside callback actions (e.g., `.AfterBuild(...)`, `.OnBuild(...)`) or class/method configuration lambdas.

### 4. Dependency Management

- Favor NuGet package references over local project references (`<ProjectReference>`) for dependent modules (e.g. `Intent.Modules.AspNetCore.Controllers`) to ensure correct packaging and dependency resolution in the Intent Software Factory ecosystem.

### 5. Host Registration Is Seeded By `Intent.Wolverine.Common`

`WolverineRegistrationFactoryExtension` calls `ConfigureHostBuilderChainStatement("UseWolverine", ...)` directly, appending `{WolverineConfiguration}.Configure(opts)` to the lambda that `Intent.Wolverine.Common` has already seeded. That DSL method is find-or-create, so this appends rather than emitting a competing registration — see `Intent.Wolverine.Common`'s CONTEXT.md for the full mechanism and why it's shaped this way.

This module declares `Intent.Wolverine.Common` as an `.imodspec` `<dependency>` but takes **no `ProjectReference`** on it and references none of its types — see that module's `CONTEXT.md` for why (a `PrivateAssets="All"` reference would bundle a duplicate copy of its DLL).

**`Order` is load-bearing and must stay above `Intent.Wolverine.Common`'s.** The values are Common `0`, this module `10`, `Intent.Eventing.Wolverine` `20`. Statements land inside the lambda in ascending factory-extension `Order`, and Intent's own `priority` argument cannot be used instead — the ASP.NET implementation accepts it and never reads it.

**Never call `lambdaBlock.Statements.Clear()`** inside the callback — the lambda is shared with other contributors, and clearing it discards whatever they already added.

Do not restore the Azure Functions host registration loop this extension used to have — see the "Known Unresolved Problem" section below; it never worked correctly under any `TypeLoadMode`, so its removal (R8.7 of the `wolverine-eventing-module` spec) discards nothing that was functioning.

---

## 🏷️ Technical Profile & Design Choices

### Core Abstractions & Dispatch

- **Primary Send API (no response)**: `IMessageBus.InvokeAsync(command, CancellationToken)`
- **Primary Send API (with response)**: `IMessageBus.InvokeAsync<T>(query, CancellationToken)`
- **Discovery Model**: Assembly scanning by class name suffix (`Handler` or `Consumer`), **plus** an explicit `opts.Discovery.IncludeType<THandler>()` per CQRS handler this module generates (see "Handler discovery — both routes, deliberately" below). Static classes are not used; instance classes are generated by default.
- **Wolverine Version**: Pin `WolverineFx` NuGet package to `5.41.0`, locked (supports .NET 8/9/10, whereas `6.x` drops .NET 8). `Intent.Wolverine.Common` and `Intent.Eventing.Wolverine` still pin `5.39.5`.

### Clean Architecture Layer Boundaries

- **Application Layer**: Zero Wolverine dependency contamination in command/query handler classes. They are POCO classes discovered by convention, using constructor injection for dependencies.
- **Marker Interfaces**: `ICommand` and `IQuery` marker interfaces live in the Application layer (no external dependencies) and act as predicates for routing and middleware policies.
- **Middleware**: Validation, Unit of Work, Exception Handling, Logging, Performance, Authorization, and Message Bus Flush are generated as explicit behaviours in the Application layer first.
  - To prevent broad convention mapping errors, use `Envelope` as the middleware method parameter (e.g. `Envelope envelope`) rather than interface-typed or `object` parameters.
  - Middleware types applied by policy must be explicitly registered via `services.AddTransient<TBehavior>()` inside the Application layer's DI config.
  - Host builder uses `builder.Host.UseWolverine(opts => ...)` registering assembly discovery (`opts.Discovery.IncludeAssembly(typeof(ICommand).Assembly)`) and policies.

### Handler discovery — both routes, deliberately

`WolverineConfiguration.Configure` emits **both** an assembly include and per-type includes, and neither is redundant:

```csharp
opts.Discovery.IncludeAssembly(typeof(ICommand).Assembly);  // scope: the Application layer
opts.Discovery.IncludeType<CreateOrderCommandHandler>();    // one per Command / Query
```

- **The per-type includes exist for attributability** (R18.3 of the `wolverine-eventing-module` spec): every Wolverine module registers the handlers it itself owns, so no handler's registration is attributable to a module that doesn't own it. `GetOwnedHandlerTypeNames()` derives them from `Services.GetCommandModels()` / `GetQueryModels()` via `TryGetTypeName`, deduplicated and ordered, so the emitted set is a pure function of the model and identical across SF runs.
- **The assembly include is load-bearing, not legacy.** Measured against WolverineFx 5.39.5: conventional discovery scans only the **entry** assembly, so a convention-named handler in a _referenced_ assembly is not found without an explicit `IncludeAssembly`/`IncludeType`. Handlers live in the Application layer, not the entry (Api) assembly — so this line is the only thing bringing that assembly into scope. Removing it would silently strand every sibling module that generates convention-named handlers there and registers nothing of its own, notably `Intent.Application.Wolverine.DomainEvents` (whose CONTEXT.md commits to convention discovery and emits no registration at all).
- **Registering the same type by both routes is safe.** Also measured on 5.39.5: with `IncludeAssembly` and `IncludeType<T>()` both present, the message's handler chain holds exactly one `HandlerCall` for that type/method and the handler body runs once. Wolverine de-duplicates by handler type plus method. `Intent.Wolverine.Common`'s CONTEXT.md previously asserted the opposite (a `CS0128` duplicate-local codegen failure); that claim was never measured and has been corrected there.

**Consequence for R18.3:** the per-owner half now holds, but the blanket `IncludeAssembly` still brings other modules' handlers into discovery, so registrations are not _exclusively_ per-owner. Closing that fully requires `Intent.Application.Wolverine.DomainEvents` to register its own handler types explicitly, after which the assembly include can be dropped. Until then, keep it.

### Generic Commands and Queries, and their closed uses (1.3.0-pre.0)

Plan `intent/.plans/2026-12-04-cqrs-generics-mediator-wolverine.mdx` in Intent.Modules. A generic request keeps the `ICommand` / `IQuery` marker and gets **no** constraint (`InvokeAsync<R>(object)` needs none, and anti-pattern 3 forbids MediatR's `IRequest<T>`). Its handler is `abstract IdentifiedCommandHandler<T, R>` with a `protected` constructor and a **`protected`** `Task<R> Handle(IdentifiedCommand<T, R> request, CancellationToken)`. A closed use (a Command or Query inheriting a generic one) is a non-generic subclass with a forwarding constructor, and its handler subclasses the open handler **and declares its own** public `async Task<bool> Handle(ShipOrderIdentifiedCommand request, CancellationToken)` that starts as `return await base.Handle(...)`. That `Handle` is `Body = Mode.Ignore`, like every other handler body, so the closed use's own fields can be used there; the method itself stays generated, because it is the closed use's only route (developer decision 2026-12-07; the reasoning and the rejected alternative are in `Intent.Application.MediatR`'s `CONTEXT.md`). It was generated without `async` until 2026-12-08; with the signature fully managed, a developer who added `async` lost it on the next run.

**Only closed uses have a handler** (developer decision 2026-12-08, the closed-only shape Mediator already had; MediatR moved to it the same day). The open `Handle` was public, so Wolverine discovered it on every closed use's handler as a handler for the open request closed with that use's type arguments. With two closed uses sharing type arguments (`ShipOrderBatchCommand` and `UrgentShipOrderBatchCommand`, both `BatchCommand<ShipOrderCommand>`), invoking `BatchCommand<ShipOrderCommand>` ran **both** handlers, so every side effect happened twice (found in `Tests/CqrsGenerics.Wolverine`). Wolverine discovers public methods only, so a `protected` open `Handle` gives no closed handler a route for the generic request: invoking it fails with `IndeterminateRoutesException`, and each closed use keeps a chain with exactly one handler call. The open request keeps the `ICommand` / `IQuery` marker, which isn't a route. This supersedes the "brownfield" routing below: a hand-written subclass of the open handler with no closed request of its own no longer handles anything (generic requests had never been published). Rejected: a designer warning on a second closed use with the same type arguments.

Runtime check on WolverineFx **5.41.0** (the pin), 2026-12-08, `Tests/CqrsGenerics.Wolverine` with `scratch/Spikes/CqrsGenericsWolverineCheck` (generic host, the app's real `WolverineConfiguration.Configure`, `AddApplication` and `AddInfrastructure`, a counting middleware): closed uses of a Command, a void Command, a collection and a Query each run their own `Handle` once and their included base validator; both closed uses of `BatchCommand<ShipOrderCommand>` have a single-handler chain; invoking `IdentifiedCommand<ShipOrderCommand, bool>` or `BatchCommand<ShipOrderCommand>` itself throws `IndeterminateRoutesException` and runs nothing. It needs no `WolverineFx.RuntimeCompilation` and runs under the default service-location policy, though Wolverine logs that the validation middleware's `IValidatorProvider` uses service location, which "will throw in Wolverine 6.0".

Runtime spike, 2026-12-07, WolverineFx 6.17.0 (what `Tests/Wolverine.AspNetCore.Controllers` resolves) with `WolverineFx.RuntimeCompilation`, scratch console `scratch/Spikes/WolverineClosedUse` in the Intent.Modules worktree, each variant registered alone with `IncludeType<>` and the greenfield one also through assembly-scan discovery:

- **Brownfield worked, with the open `Handle` public** (superseded by "Only closed uses have a handler" above). A hand-written `ShipOrderIdentifiedBrownfieldHandler : IdentifiedCommandHandler<ShipOrderCommand, bool>` with no `Handle` of its own got a chain for the constructed message type through the inherited `Handle`. Invoking `IdentifiedCommand<ShipOrderCommand, bool>` ran it once, and the duplicate path returned the duplicate result.
- **Greenfield runs exactly once.** Invoking `ShipOrderIdentifiedCommand` calls the closed `Handle` 1, the open `Handle` 1 (through `base`) and the inner handler 1. Wolverine's base-type matching does not add the inherited `Handle(IdentifiedCommand<…>)` to that chain. That inherited method still forms a separate chain for the base message type, which also runs once if invoked.
- **The closed handler must declare its own `Handle`.** With only the inherited one, `ShipOrderIdentifiedCommand` is not routed (`IndeterminateRoutesException`).
- **The open handler is never a route**: abstract classes are skipped, and `GetOwnedHandlerTypeNames` skips generic requests, since `IncludeType<IdentifiedCommandHandler>()` would not compile (CS0305).
- Not a constraint, but seen: types declared in the global namespace make Wolverine's code generation emit `(.IdentifiedCommand<…>)`, which doesn't compile. Generated types are always namespaced.
- WolverineFx 6.x no longer ships the runtime compiler: without `WolverineFx.RuntimeCompilation` (or Static type loading with pre-generated code) the host fails to start in the default Dynamic mode.

Templating and verification:

- The shared `Intent.Modules.Application.Cqrs.Shared` source project supplies the helpers (`CqrsGenericRequestHelpers`, with `CqrsGenericConstraintRules.Wolverine`, which returns no constraint), shared with the MediatR and Mediator modules and the three validation modules. Every return-type read goes through `GetResponseTypeName`, never `TypeReference.Element` (an element's type reference to its own generic parameter can't be loaded).
- `Tests/Wolverine.AspNetCore.Controllers` models the case set (`IdentifiedCommand<T, R>`, `IdentifiedQuery<T, R>`, void `RetryCommand<T>`, collection `BatchCommand<T>`, a closed-use Command with its own field and a closed-use Query). It generates, builds and reruns with 0 changes; `IncludeType<>()` lists the closed-use handlers and no generic one. A scratch host (`scratch/Spikes/WolverineAppCheck`) invoked both closed uses through the generated middleware: each chain held exactly one handler call, and an empty `Id` was rejected by the included base validator. That app needed `Intent.Application.CQRS.CRUD` 1.0.1-pre.0 and `Intent.Application.Dtos.Pagination` 4.2.3-pre.0, the versions that stop reading a generic request's own-generic return type through `.Element`.
- Seen in that test app, not caused by this module: its Infrastructure project resolves WolverineFx 6.17.0, raised by an earlier Software Factory run (commit `0991bb7a3e`; the Software Factory never lowers a package version), while this module pins 5.41.0. On 6.x the app neither starts without `WolverineFx.RuntimeCompilation` nor runs any command under the default `ServiceLocationPolicy.NotAllowed`, because the generated validation and unit-of-work middleware need service location. The scratch host added the package and set `AllowedButWarn`. Moving this module to WolverineFx 6 needs both addressed first.
- The interoperability entries that install `Intent.Application.Wolverine.FluentValidation` are `1.2.0-pre.0`, the first that validates generic requests; an older one emits a non-generic validator for `IdentifiedCommand<T, R>`, which doesn't compile. (This supersedes the `1.0.3-pre.0` floor described under "Validation is optional".)

### Message Bus Flush Middleware — Ordering Constraint

`MessageBusFlushMiddleware` (`AfterAsync`) exists to mirror `Intent.Application.MediatR.Behaviours`' `MessageBusPublishBehaviour`: it flushes `IEventBus`/`IMessageBus` (from `Intent.Eventing.Contracts`) after a command/query handler succeeds, so integration events queued via `Publish`/`Send` during the handler actually reach the broker. Without it, apps combining Wolverine with a `Intent.Eventing.*` module would queue events that are never flushed. `CanRunTemplate()` only emits it when `EventBusInterface`/`MessageBusInterface` resolves, so it is a no-op unless an eventing module is installed.

**Registration order in `ApplicationHandlerPolicy.Apply` is load-bearing.** Wolverine's `opts.Policies.AddMiddleware<T>(...)` nests in registration order — the first-added middleware is outermost, so its `After`/`AfterAsync` runs LAST (after every middleware added after it has already run its own `After`). `MessageBusFlushMiddleware` is registered **before** `UnitOfWorkMiddleware` (which is added last, making it innermost) specifically so the flush's `AfterAsync` runs _after_ `UnitOfWorkMiddleware.AfterAsync` commits the transaction — matching the MediatR priorities (`UnitOfWorkBehaviour` = 5 innermost, `MessageBusPublishBehaviour` = 4 wrapping it). Moving the flush registration to after `uowMiddleware` would flush events before the commit, breaking outbox ordering (a rolled-back transaction could still have published its events).

Both the `opts.Policies.AddMiddleware<MessageBusFlushMiddleware>(...)` and its companion `opts.Services.AddTransient<MessageBusFlushMiddleware>();` statement are tagged with `.AddMetadata("eventbus-flush", true)` — the same tag `Intent.Eventing.MassTransit` and `Intent.Eventing.NServiceBus` already use to strip the generic post-handler flush call out of MediatR/ServiceContract dispatch when a DB-backed transactional outbox is selected (see those modules' `MessageBusInteropExtension`/`NServiceBusMessageBusInteropExtension`). In that scenario the flush is spliced directly into `DbContext.SaveChanges`/`SaveChangesAsync` instead (dispatcher-agnostic, unchanged by this addition), so both eventing modules' `InstallXForWolverineDispatch` methods find the tagged statements in the Wolverine `ApplicationHandlerPolicy` template and remove them the same way they already do for the MediatR config lambda and controller dispatch templates.

**Confirmed accurate, not aspirational.** This paragraph described the intended shape before `Intent.Eventing.Wolverine` actually implemented the DbContext splice — until it did, the strip ran with no replacement and every durable-outbox message was silently discarded (see that module's `CONTEXT.md`, D5 carve-out, for the fix). No change was needed in this module: `ApplicationHandlerPolicyTemplatePartial` and `MessageBusFlushMiddlewareTemplatePartial` were already correct, the gate and the tagging were already correct, and the missing half lived entirely on the eventing-module side of the strip/splice pair.

### Validation is optional, keyed to `Intent.Application.FluentValidation.Dtos`

`ValidationMiddleware` is FluentValidation code: it resolves validators through `Intent.Application.FluentValidation.Dtos.ValidatorProviderInterface` and emits `IValidator`, `ValidationContext` and `ValidationException`. Up to 1.1.2 it was generated unconditionally with a throwing `GetTypeName` on the provider, so a Wolverine app without `.Dtos` (Wolverine without Application Services, whose ServiceContract dispatcher is what usually pulls `.Dtos` in through `Intent.Application.FluentValidation`'s interop) failed the Software Factory run. From 1.1.3 (developer decision, 2026-10-26):

- `ValidationMiddlewareTemplate.IsValidationAvailable(ExecutionContext)` is the one condition. `ValidationMiddleware.CanRunTemplate()`, its `AddMiddleware`/`AddTransient` lines in `ApplicationHandlerPolicy`, and the `ValidationException` skip in `UnhandledExceptionMiddleware` all use it.
- **It is `ExecutionContext.TemplateExists`, not `TryGetTypeName`.** Resolving the provider's type from `ApplicationHandlerPolicy` or `UnhandledExceptionMiddleware` adds a using for its namespace to their output even though neither uses the type (seen in `Tests/Wolverine.AspNetCore.Controllers`).
- **The policy checks the condition, not the middleware's type name**, for the same reason as `MessageBusFlushMiddleware`: the type name resolves even when `CanRunTemplate()` skips the file.
- **No FluentValidation NuGet reference here.** The condition implies `.Dtos` is installed, and `.Dtos` depends on `Intent.Application.FluentValidation`, whose `FluentValidationDependencyInjectionExtension` adds `FluentValidation.DependencyInjectionExtensions` (bringing FluentValidation transitively). Do not credit `.Dtos`'s `ValidationService` template: it aborts registration when no plain DTO has validation rules, which is the usual case in a Commands-and-Queries-only app.
- **The interop floors on `Intent.Application.Wolverine.FluentValidation` are load-bearing.** Its 1.0.3 is what guarantees `.Dtos`. Without the floor, updating only this module in an app on Wolverine.FluentValidation 1.0.2 with no `.Dtos` would turn the old crash into validators that silently never run. Both the install rule and the Minimum Compatible Versions entry point at `1.0.3-pre.0`; raise them to `1.0.3` when the pair is promoted.
- **No dependency on `.Dtos`.** Declaring one would force FluentValidation on every Wolverine app; MediatR and Mediator keep validation optional too.
- Rejected for now: moving `ValidationMiddleware` into `Intent.Application.Wolverine.FluentValidation`, MediatR's shape, where the satellite registers its own behaviour and the core never names it. That is the cleaner long-term home, since the template has no Wolverine logic beyond the `Envelope` middleware convention. It was not taken because `ApplicationHandlerPolicy` is one fixed, ordered list that would need a role-based seam, and existing applications' output would move between modules.
- **Validators without the middleware are prevented by `Intent.Application.Wolverine.FluentValidation`, not here.** `Intent.Application.FluentValidation`'s interop installs `.Dtos` only for the MediatR and Services dispatchers. So with only this change, a Wolverine app with FluentValidation and no Application Services built cleanly but registered validators nothing ran (verified in a throwaway app, 2026-10-26). `Intent.Application.Wolverine.FluentValidation` 1.0.3 therefore depends on `.Dtos`. If that dependency is ever removed, this condition goes false and validation silently stops.

### `Handle` body mode is keyed to whether `Intent.Application.CQRS.CRUD` is installed

`CommandHandlerTemplate`/`QueryHandlerTemplate` take the `Handle` attribute from `Templates/HandlerBodyModeExtensions.GetHandleMethodIntentManagedAttribute`. With `Intent.Application.CQRS.CRUD` installed it is `Fully` + `Body = Mode.Merge`, unchanged from published versions, and CQRS.CRUD overrides it to `Body = Mode.Fully` on the handlers it implements. Without it, it is `Fully` + `Body = Mode.Ignore`: nothing can ever generate the body, so it belongs to the developer or AI from the first run.

- **Only CQRS.CRUD counts.** It finds handlers by `TemplateRoles.Application.Handler.*`. `Intent.Application.MediatR.CRUD` matches the MediatR `TemplateId` and never touches Wolverine handlers, so checking for it here would leave stubs Merge with nothing to implement them. (The MediatR module checks both.)
- **Soft lookup, no dependency.** The check is `InstalledModules.Any(...)` by module id.
- **The skills keep the published rule**, worded since 1.2.1 as "Mark `Handle` with `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` when you write its body", which holds in both states. A Merge stub is just "not Ignore yet" to the AI.

### Handler skills: trimmed text, no pointer rule (1.2.1)

The reasoning is shared with the MediatR handler skills and recorded in `Intent.Application.MediatR`'s `CONTEXT.md`, "Handler skills: trimmed text, no pointer rule". Wolverine-specific: the skills keep "handlers are plain classes found by naming convention; never implement a handler interface", because agents trained on MediatR reach for `IRequestHandler`. The descriptions name `*CommandHandler.cs` and `*QueryHandler.cs`; a command or query whose name lacks the `Command`/`Query` suffix gets a `{Name}Handler` (for example `GetProductByIdHandler` in `Tests/Wolverine.Mapperly`), which the descriptions still cover as "any command handler" or "any query handler".

The skills stay in MediatR's bare-rules style (developer decision, 2026-11-26). The 2026-11-26 module spike noted that `Intent.Application.Mediator`'s handler skills also carry "Finding the handlers to write" and "Read the model first" sections. They were not ported: Mediator differs because its handlers are always stubs, MediatR is the evaluated baseline, and MediatR's `CONTEXT.md` says not to add text to these skills without evaluating it first. Port them only together with such an evaluation.
- **Rejected on this branch (never published):** Merge on CRUD-implemented bodies (confused the AI), Fully on every handler (deletes hand-written code in existing apps once the file's output next changes), and Ignore on every unimplemented handler (sticky, so a mapping added later is never implemented). The MediatR `CONTEXT.md` has the reasoning and the RoslynWeaver observations (MediatR handlers and service operations, same mechanics, not re-run on a Wolverine app). The one this design relies on: `Merge`→`Ignore` keeps a hand-written body. `Ignore` is sticky, so installing CQRS.CRUD later does not implement existing handlers until they are switched to `Body = Mode.Fully` by hand.

---

## ⚠️ Anti-Patterns (Must Nots)

1. **No Redundant Attributes**: Do not add `IWolverineHandler` or `[WolverineHandler]` to generated handler classes. Plain naming conventions suffice.
2. **No Handler Contamination**: Do not import `using Wolverine;` in application handler classes (only middlewares import it for `Envelope` manipulation).
3. **No MediatR Coupling**: Do not copy MediatR's `IRequest<T>` or `IRequestHandler<,>` interfaces.
4. **No Action-Method Service Injection**: Do not use `[FromServices] IMessageBus bus` in action methods; use controller constructor injection.

---

## ⚠️ Known Unresolved Problem — Wolverine in Serverless Hosts (Azure Functions / AWS Lambda)

**Status: Investigation abandoned. Do not attempt to build serverless dispatch modules until this is resolved.**

### What was tried

Wolverine dispatch modules for Azure Functions isolated worker and AWS Lambda Annotation Functions were built and tested. The modules correctly configure:

- `opts.Discovery.DisableConventionalDiscovery()` — prevents bin-sweep from loading incompatible host DLLs
- `opts.Discovery.IncludeType<T>()` — registers each handler explicitly
- `opts.Durability.Mode = DurabilityMode.Serverless` — disables background inbox/outbox workers

These three settings work correctly. The **unresolved problem** is `TypeLoadMode`:

### Why every TypeLoadMode fails in Azure Functions

| Mode      | What it does                                                                                                                     | Why it fails                                                                                                                                                                                                                                                                                            |
| --------- | -------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Auto`    | Generates handler executor types dynamically; writes `.cs` files to `bin/Debug/Internal/Generated/WolverineHandlers/` at runtime | Azure Functions file watcher detects the new files and restarts the isolated worker process. Worker 2 tries to re-register already-loaded functions → "function already exists" conflict.                                                                                                               |
| `Static`  | Loads pre-built handler executor types from the assembly; throws `ExpectedTypeMissingException` if not found                     | Requires `wolverine codegen write` CLI (Oakton command routing via `WolverineApplication.RunAsync(args)`). Azure Functions overrides the startup entry point — `dotnet run -- wolverine codegen write` launches the Functions host instead of routing the command. Pre-built types are never generated. |
| `Dynamic` | Compiles handler types in-memory via Roslyn                                                                                      | Not fully investigated; may behave similarly to `Auto` regarding disk writes. User halted investigation.                                                                                                                                                                                                |

### Root cause

Wolverine's code generation mechanism (`JasperFx.CodeGeneration`) was designed for hosted ASP.NET Core / console apps where Oakton controls the startup command routing. Serverless hosts (Azure Functions, Lambda) override or bypass that entry point entirely.

### Possible future paths (not yet pursued)

1. A separate companion console app referencing the same handlers, used only to run `wolverine codegen write` and write executor `.cs` files into the serverless project before publish.
2. A pre-publish MSBuild target that runs codegen as a build step.
3. Wait for WolverineFx to provide native serverless startup hooks in a future version.
4. Investigate whether `TypeLoadMode.Dynamic` actually avoids disk writes (JasperFx source review needed).

## `SendOnWolverineInteractionStrategy` — `Wolverine.IMessageBus` is a hardcoded literal, not `UseType`'s return value

`ImplementInteraction` (the CS0104 fix that removed `AddUsing("Wolverine")`, see the "No Handler Contamination" anti-pattern above) originally still routed the constructor parameter's type through `template.UseType("Wolverine.IMessageBus")`. That call was replaced with the literal string `"Wolverine.IMessageBus"` — `UseType` decides short-vs-qualified from whatever the file already imports **at the moment it is called**, and that moment races against a *different* interaction strategy (owned by `Intent.Eventing.Contracts`) adding the eventing bus's own `IMessageBus` constructor parameter to the same handler. If this strategy runs first, `UseType` sees no clash yet and can return the short `"IMessageBus"`, silently re-importing `using Wolverine;` and reproducing the exact ambiguity the Point-1 fix removed.

Confirmed fixed: `Coexist.Cqrs` (the app with a cross-command `Perform Invocation` interaction, the shape that raced) regenerates and builds cleanly with no `CS0104`, and no stray `using Wolverine;` reappears in its command handlers.

## `WolverineFx` is locked on 5.x, in lockstep with the other Wolverine modules

The `WolverineFx` NuGet package is package-locked on the 5.x line, at the same version as `Intent.Eventing.Wolverine` and `Intent.Wolverine.Common`. Never move it here alone: see "The consumer-facing `WolverineFx` version moves in lockstep across all three Wolverine modules" in `Intent.Wolverine.Common`'s CONTEXT.md.
