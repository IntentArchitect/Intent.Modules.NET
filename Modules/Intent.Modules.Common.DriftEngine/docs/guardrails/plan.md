# Drift guardrails: plan

Agreed with the user on 2026-12-04. Branch `feature/drift-guardrails`, from `development`. Every rule considered, with its status, is in [catalog.md](catalog.md).

## Objective

The drift engine checks that the code says what the model says. Guardrails add the rules an architect wants enforced beyond that: design rules (the model states a constraint) and policy rules (a team convention). The agent's loop stays as it is: run the Software Factory, fix every finding until the report is clean, compile, test. The checks are deterministic, so an agent can't argue with them, and every finding names its rule, why it exists and what to do instead.

## Three kinds of rule

| Kind | Turned on by | Configuration | Seen |
|---|---|---|---|
| Model claims (today's) | Modelling the fact | None: the model is the rule | In the model |
| Design rules | Modelling a constraint | The model's own properties | On the diagrams |
| Policy rules | Adding the rule | Typed settings, scope, reason | As rule elements in the Codebase Structure designer |

If an architect would want it on a diagram as part of the system's shape, it is a design rule (layers and May Depend On, a published-contract package, a tenant-scoped entity). If it is a coding convention, it is a policy rule (banned APIs, new packages, protected files). A policy rule may read the model to find its targets (the aggregate boundaries for "aggregates refer to each other by Id").

## Decisions

Settled with the user on 2026-12-04. Don't reopen them; record a change of mind here with its date.

1. **Policy rules are model elements in the Codebase Structure designer.** The Add menu is the catalog: each rule type is offered by the module that knows its stack, with a description. Each rule has typed settings and a Reason, and its exceptions are its children, each with its entries and a reason.
2. **Placement is scope.** A rule covers the folder it is in and everything below. The deepest rule of a type wins. A rule may narrow itself within its folder with a filter, whose `!` lines leave code out. A rule has no Enabled flag: a disabled "Must Be Modelled" reads as the opposite of what it does (user, 2026-12-04, removing the Enabled flag first agreed).
3. **Drift Scope stays separate.** A rule that reads code sees only in-scope code: Out isn't read, Context is read and never reported. A rule about files (Protected Files, New Packages) looks at files by its own globs whatever the scope says, because those files are often deliberately Out (generated migrations, `.github`, project files).
4. **Drift Check's three lists go.** Opt-in Rules, Exceptions and Severity Overrides are replaced by rule elements. There are no severity overrides: known violations are how a rule is phased in, and a warning is invisible anyway, since a run with warnings alone reports nothing.
5. **The nine `unmodelled.*` rules become one rule type, Must Be Modelled**, with a multi-select What (Files, Types, Members, Interactions, Exposed types, Values, Indexes, Endpoints, Regions). A module's own opt-in rule is another choice in What.
6. **Known violations.** There is a committed list per rule. A violation is recognised by rule, file, member and a key the rule gives, never by line number. The Software Factory stages the list shrinking as violations are fixed. It grows only when the user asks the AI to add to it. The list is how a rule is turned on in existing code without flooding the report, and how a rule that gets smarter is absorbed: the AI fixes the new findings, or offers to add them to the list. There is no rule versioning.
7. **Change rules compare against a base.** The base is the workspace (uncommitted changes included) compared with the merge-base of HEAD and the remote's default branch, read from `origin/HEAD` with no setting. With no git, no `origin/HEAD`, or a CI run without a base, change rules don't run at all: no finding, no "can't verify". Running them on developers' machines alone is fine. An exception for a rule that didn't run isn't stale.
8. **Contracts change only additively.** The rule lets preview API versions (`2.0-preview`) change freely, and allows removing what the base marked deprecated (`[Obsolete]`, OpenAPI `deprecated`, protobuf `deprecated = true`, Java `@Deprecated`). Whether a change breaks a contract depends on the direction: a request may gain optional fields, a response may gain any. Names are compared as they go over the wire.
9. **Only rules worth enforcing deterministically are offered.** A change that is usually legitimate (a deleted test, simplified assertions) is not a rule. A guardrail beats sending something to human review.
10. **The engine holds the mechanism and the policies it needs itself. The optional rule types are a new module, `Intent.DriftEngine.Guardrails`, built on the engine's public API only**, as a customer's house module is.
11. **Each module migrates only its own shape.** Replacing Drift Check is a breaking change, so DriftEngine goes to `2.0.0-pre.0`, and its Version Migration at that version converts every Drift Check into rule elements, whether it was set up by hand on 1.x or written by Common.Drift 2.0's move onto the engine. Common.Drift is left as published: its move keeps writing the 1.x shape, and the engine's update converts it. A migration never takes the next pre-release of a published line: a fix on the release branch takes that number, and the migration would never run (user, 2026-12-04, replacing "Drift 2.0's conversion writes rule elements" and a migration at `1.0.0-pre.6`).
12. **Every installed pack keeps running** wherever its framework is in the code. Packs are vocabulary, not rules, so rule elements don't choose them, and the unmodelled Packs list goes with Drift Check's other lists.
13. **Stop for the user's review after each phase.**
14. **One element type per rule type.** Right-clicking a folder offers New ▸ Banned API, Protected Files, Must Be Modelled and so on, each with its own settings form, so the menu is the catalog and a house module's rule type appears the same way. Each rule type carries Filter and Reason, which the engine reads by name, and offers the engine's Rule Exception element as its child. Rejected: one Rule element type with a kind picker, which is less discoverable and puts every module's settings on one type.
15. **Rules can be placed on project nodes too, with no dependency on Intent.VisualStudio.Projects.** The engine's Module Builder references Visual Studio Projects at design time only and extends its C# Project, JavaScript Project and Azure Functions Project types with an Element Creation Option per rule type, Type Order 1, so a project accepts the rule as a child and lists it after its Dependencies; the Guardrails module does the same for its own rule types. Module Builder generates a model class for such an extension that derives from Visual Studio Projects' model, so each module ignores those files in its Software Factory and needs no Visual Studio package (user, 2026-12-04, replacing a Run Script option, which left the designer warning that a project doesn't accept the rule). Where Visual Studio Projects isn't installed (a Java application), the extension has nothing to extend. A rule's folder is the one Intent resolves for its element (`DriftInput.FolderPaths`, from the output targets), so a project's Relative Location and a solution that is no folder are right. Rejected: folders only; a bridge module per module; and a metadata-only `.imodspec` dependency, since Visual Studio Projects depends on Intent.Common.CSharp and RoslynWeaver, which a Java application must not get (user, 2026-12-04, choosing "no dependency" over the metadata-only dependency first asked for).
16. **The known violations list is a committed file per rule beside the application's `.application.config`**, in `known-violations/`, named for the rule as Intent names an element's own file (`Ordering.Domain__1a2b3c4d.json`). The Software Factory stages it shrinking and never adds to it; each finding gives the line that would hold it (user, 2026-12-05, accepting open question 1's recommendation). Rejected: under `intent/.intent/`, which is git-ignored, and rows in the model, which a run can't shrink.
17. **A violation is recognised in passes**: an exact match on rule, file, member and key; then by rule and key in the same file; then in any file, so a moved violation isn't new, and the list is rewritten where it moved. Accepted gap: fixing one and adding an identical one in the same place nets out (user, 2026-12-05, accepting open question 2's recommendation). Rejected: exact member-level matching only.
18. **Every rule of a type applies; the deepest wins only where two report the same violation.** Decision 2 read per violation, as Must Be Modelled reads it per What choice: root's "No DateTime.Now" and "No BinaryFormatter" and `src/Domain`'s "No HttpClient" all apply in `src/Domain`, and where two ban the same API the finding names the deeper rule (the later in model order in one folder). A deeper rule's Filter narrows only itself; code a shallower rule should leave alone is a Rule Exception (user, 2026-12-05). Rejected: one rule of a type deciding each file, which would make two Banned API rules in one folder cancel out.
19. **Phase D follows phase C without a review between them** (user, 2026-12-05, away: "continue with phase D when you done no questions ... go with your recommendations"), replacing decision 13 for these two phases only. Phase D's open questions take their recommendations: decisions 20 and 21.
20. **An accepted one-off break goes in the rule's known violations list too.** A change finding stops occurring once the change is merged, so its entry is pruned like a fixed violation. Exceptions stay for permanent "never check this here" cases (user, 2026-12-05, accepting open question 1's recommendation).
21. **A run that skips change rules says so in one Software Factory log line, never the report** (`Change rules not run: no git repository`) (user, 2026-12-05, accepting open question 2's recommendation).
22. **Every rule works in every language and ecosystem the engine reads, never C# first** (user, 2026-12-05: "this engine is not just for C#"). The names code refers to are recorded by every language reader, and package files are an engine extension point of their own (`IPackageFiles`: NuGet, npm, Maven, Gradle, PyPI), read whatever the Drift Scope says but where git ignores them, so New Packages on the Root Folder covers every project. Only packages someone writes count: no tools or build plugins, no lock file's indirect packages (user, 2026-12-05, answering both). Phases C and D had both facts for C# alone; that was the gap this replaces.
23. **A change rule checks what changed since the base, not who changed it** (user, 2026-12-05). The guardrails stop an AI doing what it shouldn't, and an AI never changes files through the Software Factory; a rare, expected Software Factory change to a protected file or a project's packages is accepted as a known violation (decision 20). Rejected: telling the Software Factory's changes apart.

## Where each part lives

| Part | Module |
|---|---|
| The rule element's shape (Filter, Reason, exceptions as children), the extension point that adds a rule type to the Add menu, scope by placement | Intent.Common.DriftEngine |
| Known violations: the list, recognising a violation across runs, staging the shrink | Intent.Common.DriftEngine |
| The base: git, `origin/HEAD`, reading files at the base through the language readers, a rule's access to it | Intent.Common.DriftEngine |
| Each finding naming its rule and linking back to the rule element | Intent.Common.DriftEngine |
| The AI instruction generated from the active rules | Intent.Common.DriftEngine |
| Must Be Modelled, the messaging checks that are on by default, `scope/unread` | Intent.Common.DriftEngine |
| Rows-to-elements version migration | Intent.Common.DriftEngine |
| Policy rule types, design rules and contract compatibility | Intent.DriftEngine.Guardrails |

Every reading the Guardrails module needs and can't reach through the engine's public API (for example the security an endpoint has, which the ASP.NET Core stack reads internally) is an engine gap to fix in the engine, never a reading to copy.

## Phases

Each phase is proven lean, end to end on eShopCustom, with planted breaks: clean before, the planted break found, the fix clean again.

| # | Delivers | Done when | Status |
|---|---|---|---|
| A | Engine: rule elements in Codebase Structure, scope by placement, exceptions as children, Must Be Modelled replacing Drift Check's lists, findings linking to their rule. Rules placeable on C# project nodes (decision 15). The rows-to-elements version migration at `2.0.0-pre.0` | eShopCustom's opt-in setup is rule elements with the same findings as before, and a migrated copy holding Drift Check rows gives the same findings | Built; awaiting review. Proven on an eShop copy's Ordering application instead, as eShopCustom has no drift engine (2026-12-04): its 1.x Drift Check migrated to rules on its projects and folders, clean on unchanged code, planted breaks found under the rule that covers them, clean after. Also checks the Codebase Structure's C# projects against the project files |
| B | Engine: known violations | Turning a rule on over existing violations, then adding them to the list, gives a clean report. A planted new violation is an error. Fixing a known one stages the list's shrink. Extracting a method that holds one is recognised as moved | Built; awaiting review. Proven by the acceptance cases in `optin/knownViolations.cases.md`, and end to end on the eShop copy's Ordering application (2026-12-05): Files turned on for `Ordering.Domain` gave two findings, which on its list left the report clean; a planted type was an error; a planted endpoint extracted into a helper was recognised as moved, its list's rewrite staged; removing the planted type staged its list's shrink. All reverted after |
| C | Guardrails module, created; first rule types that need no git: Banned API, Dependency Restriction | Both found on planted breaks in eShopCustom, using the engine's public API only | Built. The engine gained `IPolicyRule` (a rule type run per element with its settings), the names code refers to and what each package file declares (for C# only at first; every language since, decision 22). Proven by the Guardrails module's tests and end to end on the eShop copy's Ordering application (2026-12-05): with a Banned API (`System.Console`) and a Dependency Restriction (EF Core namespaces and packages, the Infrastructure and API projects) on `Ordering.Domain`, clean; a planted console write, EF Core and Infrastructure usings, an EF Core package and an Infrastructure project reference were five findings; clean once reverted. The proof's rules were removed after |
| D | Engine: the base. Guardrails: New Packages, Protected Files | Planted package and file changes found on a branch; nothing runs without git | Built. The engine's `ChangeBase` (git's merge-base with `origin/HEAD`, the workspace's changes, files read at the base), rules about files whatever the scope, and central package versions. Proven by the engine's and Guardrails' tests (temporary repositories, and a folder with no git, where change rules don't run and say so once in the log), and end to end on the eShop copy's Ordering application against `origin/main` (2026-12-05): with New Packages (Needs approval, Major Upgrades) on `Ordering.Domain` and Protected Files (Existing files frozen, `Migrations/**` but the model snapshot) on `Ordering.Infrastructure`, clean despite another's uncommitted new migration; a planted package, a planted major MediatR upgrade in Directory.Packages.props and a planted edit to an applied migration were three findings; clean once reverted. The proof's rules and the Guardrails install were removed after. Then made to work in every language (decision 22): references from the Java, Python and TypeScript readers too, and every ecosystem's package files, proven by the engine's and Guardrails' tests (New Packages on the Root Folder over C#, npm, Maven, Gradle and PyPI projects, a git-ignored `dist/package.json` left out; Banned API and Dependency Restriction in Java, Python and TypeScript) |
| E | Guardrails: design rules. Layers and May Depend On (the engine's existing `layer.*` cases), published contracts and contract compatibility (HTTP endpoints, then messages with the fields each subscriber reads) | Planted breaking changes found; additive changes, preview versions and removals of deprecated items pass | Not started |
| F | Engine: the AI instruction generated from the active rules | The instruction lists every active rule with where it applies, its reason and the alternative to use | Not started |
| G | Presets: sets of configured rule elements ("Clean architecture", "Secure by default", "Agent hygiene") | Applying one adds its rules | Not started |

## Versions

Checked on 2026-12-04 against intentarchitect.com, with pre-releases included.

| Module | Published | On this branch | Why |
|---|---|---|---|
| Intent.Common.DriftEngine | 1.0.0-pre.5 | 2.0.0-pre.0 | Drift Check is replaced, a breaking change, and the migration needs a version the release branch never takes (decision 11) |
| Intent.Common.Drift | 2.0.0-pre.0 | unchanged | Not changed: the engine's migration converts what its move writes |
| Intent.DriftEngine.Guardrails | none (checked 2026-12-05) | 1.0.0-pre.0 | A new module (phase C), created 2026-12-05 |
| Intent.Common.DriftReporting | 1.0.2-pre.2 | unchanged | Not expected to change. It lives in the Intent.Modules repository |

## Recorded decisions this supersedes

These are in DriftEngine's `CONTEXT.md`. Each is updated there when its phase lands.

- **D3, "overrides set any finding's severity".** Severity Overrides go (decision 4). They could also lower a claim's or a messaging rule's finding. Known violations take over phasing a policy rule in. A claim's finding has no replacement by design, since drift in a model drawn from unchanged code is a bug, not a decision.
- **"An Opt-in Rules row carries a Description"**, which rejected "one row per layer with a multi-select of rules" because it needed a migration. Rule elements with a What multi-select are that design, and the migration is phase A.
- **"One exception row per reason"** carries over: an exception child keeps its Match entries, one per line, and one reason.
- **"Every stock pack and extension runs until the Drift Check stereotype chooses them (not built yet)"**: the Packs list was never modelled, and now never will be (decision 12).

## Open questions

Each has a recommendation, and is asked when its phase starts.

None are open. Phase B's two, where the list lives and how a violation is recognised, were answered on 2026-12-05 (decisions 16 and 17), and phase D's two, accepted one-off breaks and a run that skips change rules, the same day (decisions 20 and 21).
