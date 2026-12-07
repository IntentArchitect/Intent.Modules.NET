# Drift guardrails: rule catalog

Every rule considered for the guardrails, from research on what architects and team leads want enforced, especially with agents writing code (2026-12-04). [plan.md](plan.md) holds the decisions and phases.

**Kind:**
- **Design:** modelling the constraint turns it on.
- **Policy:** a rule element, added and configured.
- **Change:** a policy that compares against the base (plan decision 7).

**Reads:**
- **C/C:** code against other code.
- **C:** code alone.
- **M→C:** the model picks the code the rule looks at.
- **F:** files that aren't code, such as manifests, CI configuration and migrations.

**Status:** Built (phase), Planned (phase), Proposed (not yet scheduled), Dropped (with the reason, so it isn't proposed again).

## Generic rule types

Most of a team's own rules are one of these, filled in. They are the Guardrails module's core.

| Rule type | Settings | Kind, reads | Status |
|---|---|---|---|
| Banned API | Members or types; the alternative to use; reason. Every language the engine reads | Policy, C | Built (C) |
| Dependency Restriction | Code under the rule's folder may not use these namespaces, packages or projects. Every language and ecosystem | Policy, C/C | Built (C) |
| New Packages | Needs approval, or an allowlist; major upgrades too (on or off). Every package file under the rule, whichever ecosystem: NuGet, npm, Maven, Gradle, PyPI. Direct packages only: no tools, plugins or lock files | Change (approval) or Policy (allowlist), F | Built (D) |
| Protected Files | Globs, each Unchanged, Existing files frozen (new ones allowed) or No delete | Change, F | Built (D) |
| Required Shape | Types matching X must derive from, implement or carry Y | Policy, C | Built (H); a rule type of its own (decision 32) |
| Naming and Placement | Types deriving from X are named `*Y` and live under Z | Policy, C | Built (H) |
| Must Be Modelled | What: Files, Types, Members (indexes, endpoints and regions too), Interactions, Exposed types, Values | Policy, M→C (engine) | Built (A) |

## Boundaries and dependencies

| Rule | Kind, reads | Notes | Status |
|---|---|---|---|
| Layers and May Depend On, on imports, qualified names and project references | Design, C/C | Layer, a rule element on its folder or project, with May Depend On between Layers (decision 24). The engine's `layer.*` cases describe eShopCustom's house Layers | Built (E) |
| Slices: each folder under the rule's folder is a vertical slice that uses only its own code and code in no slice | Design, C/C | Strict (decision 33). A new feature folder is a slice with no setup, which one Layer per feature can't give | Built (H) |
| A module or bounded context is reached only through its contracts or messages, never its internals, DbContext or tables | Design, C/C | Layers with module boundaries | Proposed |
| No dependency cycles between modules or namespaces | Policy, C/C | | Proposed |
| A library stays in its layer (EF Core, the Azure SDK and `HttpClient` only in Infrastructure; no framework packages in Domain) | Policy, C | Dependency Restriction filled in. 58 of the 184 rules in agent context files are this kind | Built (C, as Dependency Restriction) |
| Placement and naming (handlers under `Features/{Feature}`, `*Controller` only in the API project, file name matches type) | Policy, C | Naming and Placement filled in | Proposed |

## Domain and application patterns

| Rule | Kind, reads | Notes | Status |
|---|---|---|---|
| Aggregates refer to other aggregates by Id only, with no navigation across the boundary | Policy, M→C | Aggregate Boundaries. The Domain model gives the aggregate boundaries (composite associations) | Built (H) |
| Only aggregate roots have repositories | Policy, M→C | Aggregate Boundaries too | Built (H) |
| One aggregate saved per transaction | Policy, M→C | | Proposed |
| Entities have no public setters; value objects are immutable; domain events are raised only inside aggregates | Policy, M→C | | Proposed |
| A query handler never reaches `SaveChanges`, `Add` or `Remove` | Policy, C/C | Read-Only Queries. Reuses the Entity Action reading of what a handler reaches | Built (H) |
| Every command has a validator; every request has exactly one handler | Policy, C/C | | Proposed |
| Controllers are thin: no DbContext or repository, only a mediator or application service call | Policy, C/C | Dependency Restriction on the API folder covers most of it | Proposed |
| Integration events go out through the outbox, never straight to the bus inside a transaction | Policy, C/C | | Proposed |

## Security by default

| Rule | Kind, reads | Notes | Status |
|---|---|---|---|
| Every endpoint is secured explicitly, or carries `AllowAnonymous` with a reason; a fallback policy is configured | Policy, M→C | Endpoint Security. Read from the Services model, whose security the stacks already hold the code to, so every HTTP stack at once (as decision 25) | Built (H) |
| Tenant isolation: every tenant-scoped entity has a query filter; `IgnoreQueryFilters` only where allowed | Design, M→C | A Tenant Scoped mark on Domain classes | Proposed |
| No raw SQL built by concatenation | Policy, C | Banned API filled in: `FromSqlRaw` and `ExecuteSqlRaw`, using `FromSql` and `ExecuteSql`, which parameterise | Built (C, as Banned API) |
| Insecure defaults banned (disabled certificate checks, `BinaryFormatter`, `AllowAnyOrigin` with credentials, weak hashes) | Policy, C | Mostly Banned API filled in; a preset | Proposed |
| No domain entity bound from a request body or returned from an endpoint | Policy, C/C | Builds on the `unmodelled.exposed` walk of what an endpoint exposes | Proposed |
| Data marked personal is never logged and never reaches a public DTO | Design, M→C | A Personal Data mark in the model | Proposed |

## Compiles but fails at run time

| Rule | Kind, reads | Notes | Status |
|---|---|---|---|
| Every injected interface is registered; no singleton depends on a scoped service | Policy, C/C | The DI registration reading exists for Service Registration Settings | Proposed |
| Every options section and configuration key read exists in `appsettings*.json` | Policy, C/C + F | | Proposed |
| No `.Result`, `.Wait()` or `async void`; a `CancellationToken` is passed from endpoint to I/O | Policy, C and C/C | Sync over async is Banned API filled in | Proposed |
| `IHttpClientFactory` only; outbound clients have a resilience policy | Policy, C | | Proposed |
| No empty `catch` | Policy, C | No Swallowed Exceptions. Broad exception handling is the most common smell in AI-authored commits; a catch-all that only logs has legitimate uses, so it isn't one | Built (H) |
| No `DateTime.Now` (use `TimeProvider`) | Policy, C | Banned API filled in | Built (C, as Banned API) |
| Every custom exception maps to ProblemDetails | Policy, C/C | | Proposed |
| Structured log templates, no interpolated strings; no `Console.WriteLine` | Policy, C | | Proposed |

## Contracts and compatibility

| Rule | Kind, reads | Notes | Status |
|---|---|---|---|
| HTTP contracts change only additively | Change, M→C | Contract Compatibility, a rule element on the folder or project serving them; compares the Services model at the base with now (decisions 8, 25 and 27) | Built (E) |
| Message contracts change only additively, knowing which fields each subscriber reads | Change, M→C | Contract Compatibility too: a removed field breaks only where a subscriber in the solution's own copy has it (decision 26) | Built (E) |
| gRPC and a library's public API change only additively | Change, C | | Proposed |
| An applied migration is never edited | Change, F | Protected Files, Existing files frozen, on the migrations folder | Built (D, as Protected Files) |
| Destructive DDL flagged (drop, rename, NOT NULL with no default); the EF snapshot matches the entities (no missing migration) | Policy, C/C | | Proposed |
| Every front-end call reaches a real endpoint with the same verb, route and shape, with or without a model | Policy, C/C | Proxy readings exist, through the model | Proposed |

## Dependencies and supply chain

| Rule | Kind, reads | Notes | Status |
|---|---|---|---|
| A new package needs approval, or must be on an allowlist | Change or Policy, F | New Packages. A person sees every new name, which is the practical defence against invented package names (slopsquatting) | Built (D) |
| Package versions managed centrally (`Directory.Packages.props`); a lockfile changes only when its manifest does | Policy and Change, F | | Proposed |
| The package exists and is older than N days; licence on an allowlist; no prerelease | Policy, F | Needs the network, so not deterministic or offline. Leave to supply-chain tools | Dropped |

## Escape hatches and hygiene

| Rule | Kind, reads | Notes | Status |
|---|---|---|---|
| A new suppression (`#pragma warning disable`, `[SuppressMessage]`, `eslint-disable`, `@ts-ignore`, `as any`, `!`, `<NoWarn>`) needs a reason | Policy, C | Suppressions Need a Reason. Known violations absorb the existing ones | Built (H) |
| No `TODO`, `NotImplementedException` or placeholder returns | Policy, C | No Placeholders | Built (H) |
| Hand edits to generated or protected files | Change, F | Protected Files. A pending Software Factory change never counts | Built (D, as Protected Files) |
| "Use the approved way": each concern has one approved abstraction, and the finding names it | Policy, C | Banned API's "use instead" setting | Built (C, as Banned API) |
| Size and complexity budgets (method and file length, constructor dependencies) | Policy, C | Known violations absorb what exists | Proposed |

## Keeping the maps true

| Rule | Kind, reads | Notes | Status |
|---|---|---|---|
| The AI instruction lists the active rules with where they apply, why and the alternative | Engine | The architecture guidance file (decision 29). Can't go stale, since every line is enforced. 18% of the dependency rules in agent context files were broken the day they were written | Built (F) |
| Agent context files (AGENTS.md, skills) and ADRs checked against the code: paths exist, stated dependency rules hold | Policy, C/C + F | | Proposed |
| Every path has a CODEOWNERS owner; health checks, OpenTelemetry and structured logging are configured | Policy, F and C | | Proposed |

## Dropped

| Rule | Why |
|---|---|
| Presets ("Clean architecture", "Secure by default", "Agent hygiene"): sets of configured rule elements applied in one step | Placement needs judgement a fixed set can't make, and teams edit the contents anyway; the sample applications show complete setups to copy from. User, 2026-12-06 |
| Hardcoded secrets | Found only by guessing from string content; secret scanners do it better |
| A test deleted or newly skipped | Usually legitimate (the feature went, tests merged into a theory). User, 2026-12-04 |
| Assertions weakened, snapshots updated with the code | Usually legitimate (five asserts become one `BeEquivalentTo`). User, 2026-12-04 |
| Rule versioning, so an upgraded rule's new findings can be re-frozen | A rare case the common process covers: the AI fixes them, or offers to add them to known violations. User, 2026-12-04 |
| A "since release" base (release tags or branches) | No branch or release configuration. User, 2026-12-04 |
| A tool or hook that checks code inside the agent's loop | The Software Factory already runs the checks in the agent's loop |
