# Intent.Common.Drift

The recipe-based drift check that compares a designer's model with hand-written code, shared by every module that contributes a designer to it. Intent.Domain.Guardrails.Contracts, Intent.Services.Guardrails.Contracts and Intent.UI.Guardrails.Contracts contribute the Domain, Services and User Interface designers, and install this module with them.

Intent.Common.DriftEngine replaces this check. Updating this module to 2.0 moves an application onto it (below). The rest of this page describes the recipe-based check, which still runs wherever a Guardrails Contracts module is installed.

## Moving to the drift engine

Update Intent.Common.Drift to 2.0 in the Module Manager. The update installs Intent.Common.DriftEngine, and then its migration:

- **Releases the contract files.** It removes the Intent attributes (`[assembly: DefaultIntentManaged]`, `[assembly: IntentTemplate]`, `[IntentManaged]`, `[IntentIgnore]` and the rest, and their `using`) from every file a Guardrails contract template generated. It also removes those files from the application's output records (`.intent/output-log.xml`, the committed `<application>.application.output.log` and `<application>.application.output.config.xml`), so the Software Factory no longer owns them and doesn't delete them. Nothing else in the files changes.
- **Converts the recipe files** in `guardrails/` into rows on the first Codebase Structure package's Root Folder. It skips this when that application already has a Drift Scope or Drift Check.
  - **Drift Scope:** one In row for `**`, since v1 checked code wherever its recipes found it, and a Context row for each file-pattern exception, with its reason. A v1 exception only stopped the file's own code being reported as unmodelled, and a Context row does the same: the model's claims about code in the file are still checked. Last comes one Out row for the projects v1 never read: a folder with a `.csproj` where no file is one a recipe's `files` reach (a recipe without `files` reaches every C# file) or a contract file. A legacy copy of a project, or a test project, then stays out as it was under v1. Inside the projects v1 did read, the code it never read that declares another type of a modelled type's name (a `Data/Models` folder of legacy copies of the entities) gets an Out row too: the highest such folder holding no file v1 read, else the file. A file those rows take out that declares a modelled type no file in scope declares (a command from a shared library project) is read back in with a Context row, so the type is still located.
  - **Drift Check Opt-in Rules:** an `optin/unmodelled.type` row for each `own` entry, over the entry's `files` (else its recipe file's), with the entry's `kind` as its Description. There is also one `optin/unmodelled.member` row over `**/*.cs`, because v1 always reported unmodelled public members of modelled types.
  - **Drift Check Exceptions:** a row for each type exception (`optin/unmodelled.type`) and each `Type.Member` exception (`optin/unmodelled.member`), one row per reason.
  - An exception naming a convention's finding (`CatalogApi: MapGet [catalogtypes]`) means that convention gets no row. Notes and comments aren't kept; they stay in git history.
  - **What v1 didn't report stays unreported.** An opt-in row is a glob, so it would report every unmodelled type in its files, where v1's convention reported only what its find matched; and the member row would report public fields, which v1 never did. So the migration runs each convention's find on the C# code and writes Exceptions rows for the rest: an unmodelled type no find matched, a type that shares a file v1 generated a modelled type into, and a modelled type's unmodelled public field. v1 compared a modelled type's members only in the contract file it generated for it, so the unmodelled public members of a type it generated none for are excepted, and where it did compare them, a constructor the model states none of. A type a find matched that v1 reported is still reported, and a type added later is reported as its row's glob says.
- **Clears Table Names v1 read from EF Core's convention.** The engine reads a Table Name only from a `ToTable` or `[Table]`, so a Class whose Table Name is its `DbSet` property's or class's name, with neither in the code, has it cleared. Any other Table Name stays.
- **Removes the Guardrails Contracts modules.** That takes their module entries, designer packages, settings and Template Outputs, and their stereotypes on every element. The Integration Event and Integration Command Subscription links between a subscriber's copy of a message and the published one stay: Intent.Modelers.Eventing 6.1.0, which the update installs, defines them now.
- **Brings the model into line with the code.** v1's recipes could pass a model statement the code doesn't bear out, and never looked for sends the diagram leaves out. The migration runs the drift engine on the moved model, then corrects the model where the code settles the answer:
  - It adds a Send Integration Command, Publish Integration Event or Domain Event Origin link the code makes and the diagram doesn't show. This covers only a link from a modelled operation, command or subscription to a modelled message.
  - It removes a link the code never bears out, such as a message the code creates but never sends.
  - It removes an attribute of a persisted class for a property EF doesn't map (`[NotMapped]`, `Ignore`), which no attribute of a persisted class can describe, unless something else in the model refers to it.
  - It gives an action the model leaves without Http Settings the verb and route the code states, and sets the Route of an unrouted Web API 2 action to the conventional route it is served on.
  - It makes an attribute, property or parameter nullable or not as the code has it, such as an entity's reference-typed property that nothing makes required outside a nullable context, which EF maps as a nullable column.
  - It removes the converted exceptions that match nothing on the engine.

  Each correction is one line in the install's output, with the engine finding behind it. Links it adds aren't drawn on any diagram. A finding it can't correct is listed in the install's output as a warning, so the drift the first run reports on the unchanged code is known to be the move's. If the engine can't run, the move still completes, and the first run reports what it would have corrected.
- **Deletes** the recipe files and the old per-machine baselines in `.cache/guardrails/<application>/`.

Every file it rewrites and every row it writes is listed in the install's output. The migration changes code outside Change Review, so review it with `git diff` before committing.

### The first Software Factory run

- No contract file is proposed for deletion.
- The old AI files are proposed for deletion: the `guardrails-model-sync` rule, the sync-model, configure-drift-check, validate-drift-recipes and reverse-engineer skills, and the recipe guides. Apply those deletions.
- Findings appear in the drift report under each designer's Area (`Domain`, `Services`, …). A model that was clean under v1 is clean under the engine too. One difference shows itself: a model element the code lacks was a pending change v1's contract templates would write, and is now drift, because nothing generates it any more. Add it to the code, or remove it from the model.
- If the run finds drift, its errors untick every staged change, the old AI file deletions included. Resolve the findings, or delete those files by hand.

If the application had a Guardrails Contracts module but no recipe files, v1's check was off, so no rows are written. Set up a Drift Scope as the engine's README describes.

### Teammates

Commit the move. A teammate's own `.intent/output-log.xml` still lists the contract files after they pull it, but their Software Factory runs don't propose deleting them. Intent.Common.Drift counts each of those files as generated, without writing it, and removes it from that log during the run. A run whose changes are applied through an AI agent writes the entries back, and lists the contract files in `<application>.application.managed-files.xml` until the next run removes them again. CI and fresh clones aren't affected.

### If the move fails

A failed move logs an error naming its cause, such as a contract file that is read-only, and leaves the v1 check in place: the next Software Factory run puts back any Intent attributes it had removed and deletes nothing. Fix the cause, then run the module task **Migrate to Drift Engine** (`Intent.Common.Drift.MigrateToDriftEngine`) with `{ "applicationId": "<the application's id>" }`. It returns everything it changed. Then close and reopen the solution, so Intent loads the application without the Guardrails Contracts modules. Running the task again changes nothing.

### Afterwards

Intent.Common.Drift stays installed: it keeps the output records right on teammates' machines, and carries the recovery task. Once every machine has run the Software Factory after the move, uninstall it. Going back to 1.x doesn't restore the v1 check: reinstall the Guardrails Contracts modules and restore the recipe files from git.

## The recipe-based check

The module knows no designer. A contributing module supplies, for its designer, the facts the model states and how to read them from the model, the templates whose generated types are compared with the code, and the designer's text in the files below. This module supplies everything else:

- **The recipe engine.** Each designer's recipe file, `guardrails/<designer>.drift.json` beside the application's `.application.config`, says where each fact is in the code and how to read its value. It is read against a C# index of the code (without comments, layout or disabled code) and, for other files such as `.razor`, `.ts` or `.html`, their text. The files of one component in one folder (`Checkout.razor` and `Checkout.razor.cs`, or `customer-list.component.ts` and `.html`) are read as one place, and the `kebab` and `replace` placeholder filters name such files and the routes in them.
- **The structure comparison.** Each type a contributing template generates is compared with its file on disk, on what its element can state.
- **The drift check.** After every Software Factory run's templates have run, each designer's check adds what it finds to its Area of the application's drift report, which Intent.Common.DriftReporting logs and writes to `.cache/drift/<application>/DriftReport.mdx`, in the folder that holds the solution's `.isln`, when there is something to act on. Every drift is an error that fails the run: on its innermost model element when the designer knows it, against the code's file and line. Problems with the recipe file are the Area's Code findings. The check remembers, per machine, what the model and the code looked like when they last agreed (`<Designer>.model.json`), so a change made in the model first is left to the Software Factory.
- **Recipe validation, on demand.** Each contributing module's ValidateDriftRecipes module task returns, as JSON, what every recipe reads from the code.

Each contributing module's README describes its designer's facts, what is compared, and its technology guides.

## Files for AI agents

The module writes four files, each covering every designer contributed in the application:

- `guardrails-model-sync.md` into the application's rules folder (the `AI.Context.Instructions` output): an always-on rule to update the model in the same change as the code, run the Software Factory and resolve the drift it reports.
- `skills/sync-model/SKILL.md` (the `AI.Context.Skills` output): the `/sync-model` skill, which resolves each drift row by updating the model, the code, a recipe or the exceptions. Beside it, `skills/sync-model/references/intent-drift.md` says how to resolve a row about a modelled interaction.
- `skills/configure-drift-check/SKILL.md`: the `/configure-drift-check` skill, which documents the recipe file format and every fact each designer states, and writes and extends the recipe files for whatever technology the code uses. Each contributing module writes its technology guides beside it.
- `skills/validate-drift-recipes/SKILL.md`: the `/validate-drift-recipes` skill, which runs each designer's ValidateDriftRecipes module task and checks what each recipe reads against the code.

None of them is written until a module contributes a designer.

## Contributing a designer

A module contributes one designer with a `DriftDesigner`: the designer's name (which names its recipe file and its Area of the drift report), its id, its order in the files above, its kinds of fact, a function reading the facts and one reading the elements by id, the id of its ValidateDriftRecipes task, and its text in the files above (`DriftGuidance`). Each `FactKind` names its recipe key, its report label, its placeholders with what each names, which of them name the fact's own element, and the model's vocabulary for its value.

- The module's drift reporter, a factory extension deriving from `DesignerDriftReporter`, returns its `DriftDesigner` and takes its `Order`. The base class reports the designer's drift with `DriftCheckRunner` and records the designer at the start of the run, which is how the files above find it. Mark the reporter `[IntentManaged(Mode.Merge)]`: the Module Builder's default would put back `FactoryExtensionBase` as its base class.
- The module's ValidateDriftRecipes module task delegates `Execute` to `RecipeValidationTask.Execute`, passing its `DriftDesigner`.
- Each template whose generated C# file is compared with the code implements `IDriftStructureSource`, naming the designer, and records what its element can state on each type it builds, with `Modellable` under `Modellable.MetadataKey`.
- `DriftReports.RelativePath` (Intent.Common.DriftReporting) gives the drift report's path as guidance names it.

The contributing module compiles against this module without shipping it: a project reference that isn't copied to output, and a `<dependency>` on Intent.Common.Drift in its `.imodspec`. It references Intent.Common.DriftReporting the same way, as the `Intent.Modules.Common.DriftReporting` NuGet package and a `<dependency>` on the module, whose installed copy is the only one loaded. Two copies of this module's assembly would leave the contribution implementing interfaces the loaded copy doesn't know.

One module contributes each designer. The code index reads C#; other files are read as text. A designer with no generated types to compare, such as the User Interface designer, contributes only its facts.
