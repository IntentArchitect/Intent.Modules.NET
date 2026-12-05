# Intent.DriftEngine.Guardrails

Policy rule types for the drift engine (Intent.Common.DriftEngine): conventions a team wants enforced in its code, beyond what the model states, checked on every Software Factory run and reported in the drift report like any drift. An agent running the Software Factory in its loop sees each finding, with the rule's reason and what to do instead, and fixes it.

Each rule type is an element in the Codebase Structure designer: right-click the Root Folder, a Folder or a project and choose New Banned API, New Dependency Restriction, New Packages or New Protected Files.

- **Where it sits is its scope.** A rule covers its folder or project and everything below it. Banned API and Dependency Restriction look at the code the Drift Scope puts In; New Packages and Protected Files are about files, so they look at every file under their folder whatever the Drift Scope says, since project files, migrations and CI files are often left out of it. Every rule of a type applies where it is placed; where two report the same violation, the deeper one names it.
- **Filter**: optional globs relative to the rule's folder that narrow it, a `!` line leaving code out.
- **Reason**: why the rule exists, shown with each finding.
- **Exceptions**: its Rule Exception children are code it mustn't report, by file glob, type name or `Type.Member`, each with a reason.
- **Known violations**: to turn a rule on over code that already breaks it, accept its findings onto its known violations list (`intent/<Application>/known-violations/`), as the drift engine documents.

Each finding is an error.

## Banned API

The types and members code under the rule may not use, and what to use instead.

| Setting     | Meaning                                                                                                                                                                             |
| ----------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| APIs        | The types and members it bans, fully qualified, one per line: `System.DateTime.Now`, `System.Runtime.Serialization.Formatters.Binary.BinaryFormatter`. A type bans its members too. |
| Use Instead | What the code uses instead, named in each finding: `TimeProvider`.                                                                                                                  |

The code uses an API where it names it: a type in a declaration, creation, cast or type argument, a member reached through a name (`DateTime.Now`, `Console.WriteLine`), or a call whose receiver's type is known (`task.Wait()`). What a name stands for comes from the file's usings and its project's implicit usings and `<Using>` items, and the code's own type of a name hides a library's. A finding reads:

> `DateTime.Now` uses `System.DateTime.Now`, which is banned here: use `TimeProvider` instead. Rule: `No DateTime.Now` on `src/Ordering.Domain` (The clock is injected).

## Dependency Restriction

The namespaces, packages and projects code under the rule may not use, which keeps a library in its layer (no EF Core in the domain) and one layer off another.

| Setting    | Meaning                                                                                                                                                                                                                                         |
| ---------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Namespaces | Namespaces it may not use, one per line, each with the namespaces inside it: `Microsoft.EntityFrameworkCore`. Code uses one where it imports it, or writes a name qualified by it.                                                              |
| Packages   | Packages a project here may not reference, one per line, `*` matching any run of characters: `Microsoft.EntityFrameworkCore*`. Read from the project files the rule covers, so put it on the project.                                           |
| Projects   | Projects it may not use, by name: `Ordering.Infrastructure`. Code uses one where its project file references it, or where it imports or qualifies a name by a namespace only that project declares. The project's own code is never held to it. |

A name the code uses unqualified through an import is the import's finding, not one per use. A rule that lists packages but covers no project file is a configuration error.

## Changes since the default branch

New Packages and Protected Files compare the workspace, uncommitted and untracked changes included, with where the branch left the default branch: the merge-base of HEAD and the branch `origin/HEAD` names, with no setting. Without git, without `origin/HEAD` (`git remote set-head origin --auto` sets it), or without that history (a shallow clone in CI), they don't run at all: no finding, and one line in the Software Factory log says why. A change the Software Factory has staged isn't on disk yet, so it never counts.

To accept a one-off change, such as an approved package, accept its finding as a known violation. Once the branch is merged the change is no longer one, so the next run takes it off the list.

## New Packages

A person sees every package a project takes on: the practical defence against a package an agent invented the name of.

| Setting | Meaning |
| --- | --- |
| Mode | **Needs approval**: each package a project file under the rule references now and didn't on the default branch is a finding until approved. **Allowlist**: only the Allowed packages may be referenced, and no git is needed. |
| Allowed | For an Allowlist: the packages a project here may reference, one per line, `*` matching any run of characters: `Microsoft.Extensions.*`. |
| Major Upgrades | For Needs approval: a package whose major version rose since the default branch needs approval too. A version central package management sets in Directory.Packages.props counts. |

> `src/Ordering.Domain/Ordering.Domain.csproj` adds the package `Newtonsoft.Json` 13.0.3 since `origin/main`, and a new package needs a person's approval: remove it, or have it approved.

## Protected Files

Files under the rule, narrowed by its Filter, that may change since the default branch only as its Protection allows.

| Protection | The files may |
| --- | --- |
| Unchanged | not change at all: no edit, new file, deletion or rename |
| Existing files frozen | gain new files, but no file that existed may be edited, deleted or renamed: an applied migration is never edited, a new one is added |
| No delete | change in any way but losing a file, by deleting it or moving it out of the folder |

For migrations, put an Existing files frozen rule on the project with the Filter `Migrations/**` and `!Migrations/*ModelSnapshot.cs`, as EF Core rewrites the snapshot with every migration.

## Languages

The rules read what the drift engine's language readers record. C# records every name its code refers to and every package and project a `.csproj` declares, with Directory.Packages.props' central versions; the other languages don't yet, so Banned API and Dependency Restriction find nothing in their code, and New Packages nothing in `package.json`, `pom.xml` or `requirements.txt`. Protected Files needs no reader.

## Related Modules

- Intent.Common.DriftEngine: runs the rules, and documents scope, exceptions and known violations.
