# Context: Intent.Types.Net

## Purpose

C# code generation and designer validation for the **Interface** element and **Implements**
association that `Intent.Modelers.Types` (Intent.Modules) defines. It generates the C# interface
and adds `: IFoo` to each implementer's generated type through factory extensions.

## Architectural Decisions

- **The `.imodspec` is maintained by hand and opted out of the Software Factory** (user, 2026-12-09).
  This application installs the Domain, Services, Services.CQRS, UI and Eventing modelers with
  `includeAssets="none"` so the Module Builder can extend their element types. The Module Builder's
  imodspec template writes a hard `<dependency>` for every module installed that way, and never
  removes one. A hard dependency would install, say, the Domain designer into an application that
  only uses Services. The imodspec therefore depends only on `Intent.Common`, `Intent.Common.Types`
  and `Intent.Modelers.Types`, plus whatever the templates need at runtime.
  - **`Intent.Common` is declared at 3.11.6, the version the `.csproj` compiles against** (dependency
    audit, 2026-12-10). It had been 3.11.11-pre.0, copied from the Intent.Common this application has
    installed. 3.11.11 only adds the Data Transfer Type trait from another work item, which this module
    doesn't use, and an unpublished floor would block installing this module until that release ships.
    Raise both together if the code starts using a newer API.
  - Opting out means the file is **ignored** in the Software Factory (done 2026-12-09, by hand in the
    Software Factory window: right-click the file, Ignore; no tool can set it). If it is ever
    un-ignored, run the Software Factory with auto-apply off and leave the imodspec change unapplied.
  - Because the file is not generated, every new template, factory extension, metadata install and
    module setting has to be added to it by hand. Compare with the staged Software Factory output
    when one is added.
  - We rejected the alternative the sibling `Intent.Modelers.Types` uses (Module Builder `<path>`
    package references instead of installs): those modelers live in another repository, so there is
    no stable relative path to their `.pkg.config` files.
- **Read implementers through `IElement`, not through the other modelers' typed APIs.** This module
  works in applications that have any subset of Domain, Services, UI and Eventing. Loading a type
  from a modeler assembly that is not installed fails the whole module, as `Intent.Modelers.Types`
  found with its package-extension models.

- **One interface template per home project, placed by Codebase Structure role** (user,
  2026-12-10: "install that template in the appropriate projects where the relevant designers are
  going to be dumping their content"). `DomainInterface` (role `Domain.Interface`),
  `ApplicationInterface` (`Application.Contract.Interface`) and `BlazorInterface`
  (`Blazor.Client.Interface`, location `Components`) replace the single `Interface` template, whose
  role `Default` left its Template Output unassigned at the Codebase Structure root. The template is
  chosen by the interface's home designer (`InterfacePlacement.HomeTemplateId`; an Eventing home uses
  the Application one), and a copy uses its interface's template with the implementer's output target.
  - **Each role lists the other two as fallbacks**, for example
    `Blazor.Client.Interface,Application.Contract.Interface,Domain.Interface`. A comma-separated
    role is a fallback list: Intent places the Template Output at a role an Output Anchor matches
    (observed 2026-12-10: a fresh install in InterfaceShowcase put `BlazorInterface` under
    Api/Components, in InterfaceSample.Api under Application/Components). **Intent does not guarantee
    the order the roles are tried in**, so which fallback project is chosen is not guaranteed
    (known limitation, in the README). Without it, an app with
    no Blazor project (or a Blazor-only app with no Domain or Application) got an unassigned Template
    Output at the root with a validation error. The imodspec has no conditional install, so a
    fallback is the only way to keep a template out of the root. A template in its fallback project
    generates nothing unless its designer has interfaces. A Blazor-only app was not tried.
  - Registration: each template's registration asks `InterfacePlacement.Plan` for the whole plan
    and registers only its own entries, so the home and copy rules stay in one place. If the template
    has no Template Output in a project (left at the root), the home falls back to the old rule: the
    first target of the home designer's implementer templates (`Implementers.HomeTemplates`).
  - **The home honours each Template Output's enabled flag and Registration Filter** (user,
    2026-12-10, N2 a). The plan registers with an explicit target, which the Software Factory never
    filters, so `FindHomeTarget` applies them itself through `OutputsTemplate(id, out output)`,
    `output.IsEnabled()` and `output.IsApplicableToModel(interface)`: the first enabled output whose
    filter accepts the interface wins, and an overlap logs a warning instead of failing as the
    engine's own per-model registration would. An interface that every output excludes is
    **suppressed**: no home and no copies, since copies would otherwise appear in every implementer's
    project. Proven in InterfaceShowcase (2026-12-10): with the home filtered to `Name != "INamed"`
    and a duplicate output filtered to `Name == "INamed"`, INamed moved to the duplicate and IAuditable
    stayed; with neither accepting it, INamed was deleted and no copy was staged. The overlap warning
    was not run. Rejected: one template routed purely by filters (user's question, N1 a): every
    application would need the outputs duplicated and filtered by hand before interfaces landed in
    the right projects. The shared code is in the
    bespoke `InterfaceTemplateBase`. The three partials are `[IntentManaged(Mode.Ignore)]` and derive
    from it, as in `Application.Contracts.Clients`' `PagedResultTemplate`.
  - Rejected: keeping one template at the root (the user's complaint); one template per project
    found by implementer-template heuristics alone (the Codebase Structure would still show one
    unassigned output and users could not move it per project); and a separate Blazor module (an
    extra install for one template).
  - **Why `FindHomeTarget` evaluates filters itself** (proven 2026-12-10 in InterfaceShowcase,
    before the change above). The platform applies a Template Output's Registration Filter only
    when it picks the output target itself; `registry.RegisterTemplate(id, target, factory)` names
    the target, so the filter is skipped. With `Name != "INamed"` on the DomainInterface output,
    `INamed.cs` still generated; the same filter on `Intent.Entities.DomainEntity` did exclude
    `Customer`. Removing the in-plan check would silently stop filters working again.
- **Reference the home, copy only when the project can't reach it** (user, 2026-12-10, on the
  test app's `ICustomerContact` copy in Api: "it shouldn't duplicate those instances. it should be
  referenced especially when that element is referenced in the designers"). Replaces the
  2026-12-09 rule, under which every non-Domain home got a copy in each other project.
  `InterfacePlacement.CanUseHome` uses the home when it is in the same project, or when the
  implementer's designer sits in a higher layer than the interface's (Domain 0, Services and
  Eventing 1, User Interface 2; a Domain home counts as below everything). Otherwise it makes a copy.
  - **Why layers and not the project references:** Intent derives `<ProjectReference>`s from
    template dependencies in `ProjectDependencyResolutionFactoryExtensions` at
    `AfterTemplateExecution`, long after registration, so `IOutputTarget.Dependencies()` is still
    empty when the plan runs. Reading the `.csproj` on disk would flip between runs (copies on the
    first run, deleted on the next). Layers can't cycle: a lower layer never references a higher one,
    and `: IFoo` resolving to the home adds the higher-to-lower reference itself.
  - **A project that outputs `Intent.Blazor.HttpClients.DtoContract` always gets copies** (Blazor
    WebAssembly and Auto clients, including of Domain interfaces, which the old rule wrongly
    referenced). It gets copies of the service contracts already, and has no reference to
    Application or Domain. Checked in Tests: `BlazorServerTests` has no Blazor.HttpClients and its
    Api references Application; `Blazor.InteractiveWebAssembly.Jwt` and `Blazor.InteractiveAuto.Jwt`
    install it. The WebAssembly copy path itself was not run after this change.
  - Same layer in another project (an Eventing contract in its own project implementing a Services
    interface, or a UI interface used in a second UI project) still copies: there is no layer
    order to prove the reference safe.
  - Copies recurse into parent interfaces. Rejected (2026-12-09): always one shared interface
    project, because it would add a project and a reference to every layer.
  - **Placement compares projects, not output targets** (InterfaceShowcase sample, 2026-12-09). One
    project holds several output targets: Eventing contracts go to `Application/IntegrationEvents`
    while the home Services interface sits in another target of the same project. Comparing targets
    generated a needless copy there. `InterfacePlacement.ProjectId` uses
    `OutputTarget.GetProject()` and falls back to the target id outside a C# project.
  - **A copy's correlation id adds its output target.** A copy shares its model with the home
    instance, so the default `TemplateId#ModelId` collided ("An item with the same key has already
    been added") when both are in one application.
  - **A copy is named by its package-name parts, less the leading parts that repeat the application
    name, plus folders.** Package `InterfaceShowcase.Services` in app `InterfaceShowcase` gives
    `Api/Components/Services/Customers`. With the full name, the copy declared a nested
    `InterfaceShowcase` namespace under `InterfaceShowcase.Api.Components`, which hid the root
    namespace from every file there (CS0234). The package parts still keep copies from two packages
    apart.
  - **Contracts from another application get a copy too** (user: "make sure this plays well with
    DAPR", 2026-12-09). A service client (Contracts.Clients, Blazor HttpClients; e.g. Dapr service
    invocation) generates the called service's DTOs, Commands and Queries, and a subscriber
    (Eventing.Contracts; e.g. Dapr pub/sub) generates the other application's messages. Those
    elements sit in external packages, which `IDesigner.Elements` leaves out, so before this the
    contract got `: IFoo` and no interface: a compile error. `WithReferencedElements` adds what this
    application's elements reach by type reference and association ends; associations are followed
    from this application's elements only, so the walk doesn't wander into the other model (it would
    otherwise copy, say, a provider entity's interface into the client). A foreign implementer may
    only use `Implementers.ForeignContractTemplates`, so a provider DTO never pulls a copy into this
    application's own DTO project. Verified against CleanArchitecture.Dapr and
    CleanArchitecture.Dapr.InvocationClient: both build. Pub/sub subscribers use the same path but
    were not run.
  - **Interface-typed members don't deserialize.** System.Text.Json (Dapr's serializer, and ASP.NET
    Core's) can't create an interface, so a contract member typed as an Interface fails at runtime
    across any service or message boundary. Unsupported; the README says so. Interfaces on the
    contract itself (`ClientDto : IHasName`) are fine.
- **Type sources are ambiguous by design.** `FindInterfaceInstance` picks the instance in the same
  project, else the home one. A member typed as another interface can still resolve to the wrong
  instance in a project with both a copy and a reference to the home, and a copy's member types may
  not resolve in its project. Both are known limitations, not bugs to "fix" by guessing.
- **The `: IFoo` extension works on `ICSharpFileBuilderTemplate`s only**, taking the first class or
  record. Implementers whose template is not a file builder are skipped silently.
- **A Service's `: IFoo` goes on its implementation class** (`Intent.Application.ServiceImplementations`),
  not on its `I{Name}Service` contract (user decision, 2026-12-14): on the contract every copied
  member would re-declare the interface's member and warn CS0108. So a Service implements only an
  interface's operations, and since a Service operation is async unless «Synchronous» while an
  interface method is sync, the interface operation must be «Synchronous» (user decision,
  2026-12-14: require it, with a warning, rather than generate async interface methods). The sync
  copies the stereotype. Both rules are warnings in the Service Validate Function; it can't check
  whether the «Synchronous» stereotype is installed (`lookup` does not resolve stereotype
  definitions), so it warns regardless.
- **An interface's collection type is explicit, `ICollection<T>` by default** (user decision,
  2026-12-14). C# needs the exact type (no covariance, CS0738), and implementers generate
  collections differently: Domain entity `ICollection<T>`, Data Contract `IEnumerable<T>` (default
  formatter), everything else `List<T>`. So `InterfaceTemplateBase` always uses `ICollection<T>`
  for a plain `[*]` member (it was `List<T>` outside the Domain), and this module ships
  `ICollection<T>`, `IEnumerable<T>` and `List<T>` Type-Definitions (C# stereotype, `Is Collection`,
  folder `Types` in the module package, installed into Domain, Services and User Interface by a
  hand-added `<install>` in the ignored imodspec) to pick another. The sync (Intent.Modelers.Types)
  stays language-agnostic and copies the type as it is, generic arguments included, so the fix for
  a mismatch is on the interface. Step 5 of the Validate Function warns when an in-sync copy, or
  one of its parameters, would generate a different collection type; it identifies the three
  Type-Definitions by id and knows each implementer kind's own collection type
  (`IFS_COLL_NATURAL`), which must follow the implementer templates' collection formatters.
  - Rejected: adapting the copy's type in the sync (Intent.Modelers.Types can't know C#
    collection types, and Types.Net installs Modelers.Types, not the other way round); and typing a
    Domain attribute as a Type-Definition just to match, since EF Core maps a plain `[*]`.
- **Designer validation lives here, not in Intent.Modelers.Types** (team direction). It is an Element
  Extension `Validate Function` on Class, Data Contract, DTO, Command, Query, Service, Message,
  Eventing DTO, Component and Contract. Message and Eventing DTO sit in the Services extensions file:
  Eventing installs into the Services designer, so they need no new `<install>` entry. Proven in a sample (2026-12-09): an extension's validate function **adds to** the host
  element's own validation (Data Contract's uniqueness error still fired), it does not replace it,
  even though the settings file calls it `validateFunctionOverride`.
  - The function repeats the sync script's `IFS_*` keys and `IFS_COPY_AS` map, because a validate
    function can't call another module's script library. **Keep them identical to the Interface
    Sync script** in Intent.Modelers.Types, or the warning disagrees with what Sync does.
  - It compares parameter stereotypes too, and never reports a stereotype listed in the copy's
    `interface-skipped-stereotypes` (one its element type can't hold).
  - It returns **one** warning per element, and the duplicate-member check runs first: while an
    element has a duplicate, its out-of-date warning stays hidden. That is deliberate, because the
    sync can't fix a duplicate, so fixing it comes first.
  - It counts rows the way the sync does (`ifsRowKey`, 2026-12-11): a member that several interfaces
    declare with the same kind and name is satisfied by one copy tagged with any of them. Without
    that, the second interface's member always read as "not on the implementer yet", and syncing
    could not clear it.
  - It warns about a type clash (user, 2026-12-16, D7): a member with a row's name and parameter
    types but another type, or for an operation another return type. One case is an implementer's own
    member, such as its own `CreatedBy: int` against `IAuditable.CreatedBy: string`. The other is two
    interfaces declaring one row with different types, checked against the row's copy, or before a
    sync against the row's first member. The generated code then won't build cleanly (CS0738, or a
    nullability warning when only `?` differs), and the sync can't fix it: it leaves an own member
    alone and copies one member per row. **The sync stays unchanged** (user: "Types.Net needs to add
    a warning. Modelers.Types should not."), so the warning says to make the types match or rename one
    of them. It runs after the duplicate check and before the out-of-date check, and an element still
    gets one warning. Parameter names alone don't count, because C# compiles them.
- **The C#-specific AI rules live here** (user, 2026-12-14). They sit on the Interface Element
  Extension in each designer (where `I{Name}` generates, Use Existing C# Interface, collection types)
  and on the Service extension («Synchronous» operations, `: IFoo` on the implementation class).
  Modelers.Types holds the language-neutral rules (model the Interface, draw Implements, copy the
  members onto implementers). Agents copy members themselves and don't use Sync (user, 2026-12-15),
  so these rules say what each copy needs: the Interface member's explicit collection type, and
  «Synchronous» on a Service's copied operations. Keep the collection-type rule in step with the
  collection-type warning above. The rule says to type a collection member explicitly and give
  every copy that type. It doesn't tell agents to match each implementer's default and split the Interface:
  a Sonnet run took that literally on a Class plus Data Contract interface that built fine with
  `IEnumerable<string>`.
- **An existing C# interface is marked with the `C#` stereotype** (user, 2026-12-09). The
  stereotype is Intent.Common.CSharp's, already installed on every designer, and its Type and Namespace
  are what `CSharpTypeResolver` reads, so implementers get `: IFoo` and the `using` through
  `GetTypeName(@interface)` with no new code path. `IsExistingCSharpInterface()` skips both home
  registration and copies; `GetInterfaceTypeName` and the `: IFoo` extension fall back to the type
  resolver when no template instance exists.
  - Rejected: a dedicated "External Interface" stereotype from Intent.Modelers.Types. It would
    duplicate Type/Namespace and need its own resolver hook.
  - Accepted ambiguity: on an Interface the `C#` stereotype means "exists elsewhere, don't generate",
    whereas on other elements it only overrides the name. The "Use Existing C# Interface" menu
    option (renamed from "Mark as existing C# interface" and given a file-code icon, user
    2026-12-10: "make the text better and the icon better") and the blank-Namespace warning (an Interface Extension validate function on the Domain,
    Services and UI extensions) make that meaning visible.
  - Members are still modelled: Sync needs them, and they are the contract the implementer
    must satisfy. Verified in the showcase sample (2026-12-09): no `IHasTenant.cs`, `Customer :
    IHasTenant` plus `using InterfaceShowcase.Shared;`, and the build passes against a hand-written interface.
- **A member marked «Default Implementation» is a C# default interface member whose body the
  developer owns** (user, 2026-12-11, picked "neutral stereotype" from three options at the
  2026-12-11 meeting). The stereotype is Intent.Modelers.Types', read here by definition id
  (`InterfaceMetadata.DefaultImplementationStereotypeId`).
  - `InterfaceTemplateBase` emits an operation with `WithDefaultImplementation()`, and a property
    with a getter body. Each gets `[IntentManaged(Mode.Fully, Body = Mode.Ignore)]` and a first body
    of `throw new NotImplementedException("Write the default implementation of X here.");`, which
    compiles for any return type. Proven in `InterfaceModeling.Tests` (2026-12-11): a hand-written
    body on both survives a Software Factory re-run (nothing staged), and the implementers build
    without declaring the members.
  - The validate functions skip the member when collecting what an implementer must have, the same
    `ifsIsDefault` check as the sync, so no out-of-date warning asks for a copy the sync won't make.
  - Rejected: generating no body (a property or method with no body is abstract, so every
    implementer must declare it); and a C#-only stereotype here (see Intent.Modelers.Types'
    CONTEXT.md).
- **Known limitations** (user-specified; the README lists the same four; Data Contract and Service
  `: IFoo` was dropped from it on 2026-12-14 once both got implementer templates): an Interface can't be shared across Modular Monolith modules; the
  validator reports one finding per element at a time; the fallback template-role order is not
  guaranteed by Intent; removing a package reference an Implements needs makes the Software Factory
  fail with "Failed to find type-reference element" (added 2026-12-14 after a fresh-solution test
  hit it; the designer shows no error first).
  - Internal gap, not user-facing: `Implementers.ByElementType` still maps `Page` and `Dialog`
    code-behind templates, but Intent.Modelers.Types gives neither an Implements association, so
    those entries never match. (`HomeDesigner.Eventing` is reachable: an Interface can sit in an
    Eventing Package's folders, and from Intent.Modelers.Types 1.0.0-pre.1 at its root, 2026-12-16.)

- **Regression test app: `Tests/InterfaceModeling.Tests`** (user asked for a test app,
  2026-12-10). A Blazor Server app with Domain, Services with CQRS, Eventing contracts and a UI
  Component, so CI's Software Factory and build checks cover every implementer kind, a Domain
  home, an Application home, a Blazor home, a Blazor Server contract using the Application
  `ICustomerContact` without a copy, and one copy: the Domain package references the Services package
  so `Customer` can implement `ICustomerContact`, which puts a copy in
  `Domain/Services/Customers` (user asked for a copy case in CI, 2026-12-10)
  and the `C#` opt-out (`IHasTenant`, hand-written in `Domain/Shared/External`), and default
  members (`IAuditable.DescribeAudit()`, `INamed.DisplayLabel`, bodies hand-written), a Data Contract (`CustomerSummary : INamed, ITagged, IAuditable`, with
  `ITagged.Tags` typed `IEnumerable<string>`) and a traditional Service
  (`Reports/CustomerReportsService : ICustomerReportsService, IReportSource`, its interface
  operations «Synchronous», `GetReportNames` returning `List<string>`; added 2026-12-14). The two
  handlers and `CustomerReportsService.GetReportName`/`GetReportNames` are bespoke (`Body = Ignore`); the handlers map by hand,
  without AutoMapper. Its modules are this
  branch's in-flight versions, as `pre-build-validations.ps1` requires.

## Module Interactions

- **Intent.Modelers.Types** owns the element, the association and the sync metadata keys
  (`interface-member-id`, `interface-id`, `interface-adopted`, `interface-skipped-stereotypes`).
  This module reads them; renaming one there breaks this module silently. The same holds for the
  «Default Implementation» stereotype's name (validate functions) and id (templates).
