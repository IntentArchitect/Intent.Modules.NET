# Intent.DriftEngine.Guardrails

Rule types for the drift engine (Intent.Common.DriftEngine): conventions and architecture a team wants enforced in its code, beyond what the model states, checked on every Software Factory run and reported in the drift report like any drift. An agent running the Software Factory in its loop sees each finding, with the rule's reason and what to do instead, and fixes it.

Each rule type is an element in the Codebase Structure designer, in the one **Guardrails** element that holds a place's rules: right-click the Root Folder, a Folder or a project, choose New Guardrails, then on the Guardrails element New and the rule type. A rule covers the folder or project holding its Guardrails element. Layer and Slices are offered in a Folder's or project's Guardrails only.

Every active rule is also listed, with where it applies, why and what to do instead, in the architecture guidance file the drift engine writes for AI agents (`.agents/instructions/architecture-guidance-<application>.md`), so an agent follows the rules as it writes code.

- **Where it sits is its scope.** A rule covers its folder or project and everything below it. A rule about code looks at the code the Drift Scope puts In; New Packages and Protected Files are about files, so they look at every file under their folder whatever the Drift Scope says, since project files, migrations and CI files are often left out of it. Every rule of a type applies where it is placed; where two report the same violation, the deeper one names it.
- **Filter**: optional globs relative to the rule's folder that narrow it, a `!` line leaving code out.
- **Reason**: why the rule exists, shown with the rule on the Drift tab and with each finding in the drift report.
- **Exceptions**: its Rule Exception children are code it mustn't report, by file glob, type name or `Type.Member`, each with a reason.
- **Known violations**: to turn a rule on over code that already breaks it, accept its findings as known violations in its Suppression File (`intent/<Application>/Suppressions/`), as the drift engine documents.

Each finding is an error. Its message says what is wrong and how to resolve it; the drift report an agent reads adds the rule, its reason and the Suppression File entry that would accept it.

## Banned API

The types and members code under the rule may not use, and what to use instead.

| Setting     | Meaning                                                                                                                                                                             |
| ----------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| APIs        | The types and members it bans, one per line, qualified as the code's language qualifies them: `System.DateTime.Now`, `java.util.Date`, `datetime.datetime.now`, `@angular/common/http.HttpClient`; a global or builtin as written: `console.log`, `eval`. A type bans its members too. |
| Use Instead | What the code uses instead, named in each finding: `TimeProvider`.                                                                                                                  |

The code uses an API where it names it, in C#, Java, Python, TypeScript or JavaScript: a type in a declaration, creation, cast, annotation or type argument, a member reached through a name (`DateTime.Now`, `System.out.println`, `os.system`, `console.log`), a function called by its bare name (`eval(code)`), or a call whose receiver's type is known (`task.Wait()`). What a name stands for comes from the file's imports and what its language or build imports without writing (C#'s implicit usings and `<Using>` items, Java's `java.lang`, Python's builtins), and the code's own type of a name hides a library's. A finding reads:

> `DateTime.Now` uses `System.DateTime.Now`, which is banned here: use `TimeProvider` instead.

## Dependency Restriction

The namespaces, packages and projects code under the rule may not use, which keeps a library in its layer (no EF Core in the domain) and one layer off another.

| Setting    | Meaning                                                                                                                                                                                                                                         |
| ---------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Namespaces | Namespaces it may not use, one per line, each with those inside it: a C# or Java namespace (`Microsoft.EntityFrameworkCore`, `javax.persistence`), a Python module (`sqlalchemy`), a TypeScript module (`@angular/common` takes `@angular/common/http`). Code uses one where it imports it, or writes a name qualified by it. |
| Packages   | Packages a project here may not reference, one per line, `*` matching any run of characters: `Microsoft.EntityFrameworkCore*`, `@angular/*`, `org.hibernate:*`. Read from the package files the rule covers (see New Packages), so put it on the project.                                           |
| Projects   | Projects it may not use, by name: a .NET project file's (`Ordering.Infrastructure`), another project's folder (`core` for `libs/core/package.json`). Code uses one where its package file references it, or where it imports or qualifies a name by a namespace only that project declares. The project's own code is never held to it. |

A name the code uses unqualified through an import is the import's finding, not one per use. A rule that lists packages but covers no package file is a configuration error.

## Layer

The application's layers and which may use which. Put a Layer on the folder or project holding a layer's code (`Ordering.Domain`, `Ordering.Infrastructure`, an API project's `Application` folder), and from each Layer right-click New May Depend On to each Layer its code may use. The Layers and their arrows show in the Codebase Structure tree.

A Layer's code may use its own Layer's code, the Layers it May Depend On, and code under no Layer: a library's, or code no Layer covers. It uses another Layer:

- where an import reaches that Layer's code: the file a TypeScript or Python import resolves to, the type a type import names (`using static`, an alias, Java's single-type import), or the files that declare an imported namespace. A namespace its own Layer also declares is its own;
- where a name is written qualified by a namespace another Layer declares, unless an import of that namespace already answers for it;
- where its project's package file references a project in another Layer (`ProjectReference`, `workspace:`, a sibling Maven module).

A file belongs to the deepest Layer covering it, so a Layer inside another owns its own files. A Layer whose folder holds no code the Drift Scope reads is a configuration error, as it checks nothing. A finding reads:

> `using eShop.Ordering.Infrastructure;` uses the `Infrastructure` Layer's code, and the `Domain` Layer may not depend on `Infrastructure`: move the code that needs it into a Layer that may, or depend on an abstraction in a Layer this one may use. A May Depend On from `Domain` to `Infrastructure` changes the architecture, so ask before adding one.

## Changes since the default branch

New Packages, Protected Files and Contract Compatibility compare the workspace, uncommitted and untracked changes included, with where the branch left the default branch: the merge-base of HEAD and the branch `origin/HEAD` names, with no setting. Without git, without `origin/HEAD` (`git remote set-head origin --auto` sets it), or without that history (a shallow clone in CI), they don't run at all: no finding, and one line in the Software Factory log says why. A change the Software Factory has staged isn't on disk yet, so it never counts.

When the user accepts what one of these rules reports (a package, a contract change, a change to a protected file), it goes in the rule's Suppression File as an approval and isn't reported again. A run never removes an approval, and the Software Factory's Decision Log records who added it and when. A package not on an allowlist is accepted the same way. See the drift engine's Approvals.

## New Packages

A person sees every package a project takes on: the practical defence against a package an agent invented the name of. On the Root Folder it covers every project, whatever its language.

| Setting | Meaning |
| --- | --- |
| Mode | **Needs approval**: each package a package file under the rule declares now and didn't on the default branch is a finding until approved. **Allowlist**: only the Allowed packages may be referenced, and no git is needed. |
| Allowed | For an Allowlist: the packages a project here may reference, one per line, `*` matching any run of characters: `Microsoft.Extensions.*`. |
| Major Upgrades | For Needs approval: a package whose major version rose since the default branch needs approval too. A version set elsewhere counts: Directory.Packages.props, a Maven property or parent, a Gradle version catalog. |

The package files it reads:

| Ecosystem | Files |
| --- | --- |
| NuGet | `.csproj`, `.fsproj`, `.vbproj`; `Directory.Build.props` and `.targets`; `Directory.Packages.props`' `GlobalPackageReference`; `packages.config` |
| npm | `package.json`: `dependencies`, `devDependencies`, `peerDependencies`, `optionalDependencies` |
| Maven, Gradle | `pom.xml` (profiles and BOM imports included); `build.gradle`, `build.gradle.kts`, with `gradle/libs.versions.toml` |
| PyPI | `requirements*.txt` and the files they `-r` include; `pyproject.toml` (`[project]`, `[dependency-groups]`, Poetry, uv, PDM); `Pipfile`; `setup.cfg` |

Only packages someone writes count: a lock file's indirect packages, tools and build plugins aren't read. A dependency on another project in the folder (`ProjectReference`, `workspace:`, a sibling Maven module, `project(':core')`, an editable path) is a project, not a package. A package file git ignores, such as a `dist/` copy of a `package.json`, is build output and isn't read.

> `src/Ordering.Domain/Ordering.Domain.csproj` adds the package `Newtonsoft.Json` 13.0.3 since `origin/main`, and a new package needs a person to accept it: ask the user, or remove it.

## Protected Files

Files under the rule, narrowed by its Filter, that may change since the default branch only as its Protection allows.

| Protection | The files may |
| --- | --- |
| Unchanged | not change at all: no edit, new file, deletion or rename |
| Existing files frozen | gain new files, but no file that existed may be edited, deleted or renamed: an applied migration is never edited, a new one is added |
| No delete | change in any way but losing a file, by deleting it or moving it out of the folder |

For migrations, put an Existing files frozen rule on the project with the Filter `Migrations/**` and `!Migrations/*ModelSnapshot.cs`, as EF Core rewrites the snapshot with every migration.

## Contract Compatibility

The HTTP endpoints and messages whose code is under the rule change only additively since the default branch, so a client or subscriber built against them keeps working. Put it on the project that serves the API (`Ordering.API`), or on the Root Folder for all of them.

It covers the Services designer's endpoints (an operation, command or query with HTTP Settings) and messages whose code is under its folder: the code their drift claims read, or, for one gone from the model, the code it had there on the default branch. It compares them as modelled, the application's Intent metadata on the default branch against the model now. A change made in the code alone is already drift, so between them every HTTP framework the drift engine reads is covered.

| Change | Breaks the contract |
| --- | --- |
| An endpoint removed, or its verb or route changed (parameter names and constraints aside) | Yes, unless every version it is removed from was marked deprecated (Version Settings' Is Deprecated) on the default branch |
| A version dropped from an endpoint's Applicable Versions | Yes, unless that version was deprecated |
| A request gains an optional (nullable) field, or a field becomes optional | No |
| A request loses a field, gains a required one, or a field becomes required, changes type, or moves (route, query, header, body) | Yes |
| A response gains a field, or a field becomes required | No |
| A response loses a field, or a field changes type or becomes nullable | Yes |
| Anything about an endpoint whose every version was a preview (`2.0-preview`, `3.0-beta`) | No |
| A message gains a field | No |
| A message loses a field, a field changes type or becomes nullable, or the message is removed | Only where a subscriber in the solution reads it |

A field is compared by its name on the wire: its Serialization Settings' custom name, its query string or header name, or its name in its naming convention, without case. A message's subscribers are the solution's applications whose Services designer subscribes to it, and a subscriber reads the fields its own copy of the message has; one whose copy isn't found reads them all. A subscriber outside the solution isn't known. A finding names the endpoint or message, in the Services designer:

> `POST api/orders` (CreateOrderCommand) no longer takes `CardNumber` (body), which it took at `origin/main`, so a client sending it breaks. Put it back.

To make a deliberate breaking change, accept its finding as a known violation; once merged, it leaves the list.

## Slices

For a vertical slice architecture: put it on the folder of the features (`Features`), and each folder directly under it is a slice. A slice's code may use only its own code and code in no slice: shared code outside the slices, and libraries. One slice using another's types, its commands and queries included, is a finding, read as a Layer's uses are (imports, qualified names and project references). A feature folder added later is a slice with nothing to set up. Code a slice deliberately shares is a Rule Exception with its reason.

## Naming and Placement

The types it picks are named like a pattern, live under given folders, or both. It picks types by **Types Named** (patterns such as `*Handler`), **Types Deriving From** (a base type or interface, directly or through their bases: `IRequestHandler`) and **Types Carrying** (an attribute, annotation or decorator: `RestController`); a type must match every one given. **Must Be Named** is the pattern its name must match, and **Must Live Under** globs, relative to the rule's folder, one of which its file must match.

Put the rule in the Guardrails of the folder or project holding the code it is about, so a reader finds it where it applies. It checks only the code below it: to keep controllers out of the application project, give that project its own rule, such as a Dependency Restriction on `Microsoft.AspNetCore.Mvc`.

| Rule | In the Guardrails of | Settings |
| --- | --- | --- |
| Every request handler is a `*Handler` | `Shop.Application` | Types Deriving From `IRequestHandler`, Must Be Named `*Handler` |
| Controllers live in the API's Controllers folder | `Shop.Api` | Types Deriving From `ControllerBase`, Must Live Under `Controllers/**` |
| A slice's handlers inside its feature | `Shop.Web` | Types Deriving From `IRequestHandler`, Must Live Under `Features/*/**` |

## Required Shape

The types it picks (as Naming and Placement picks them, Types Named `*` picking every type under it) derive from every type in **Must Derive From**, directly or through their bases, and carry every attribute, annotation or decorator in **Must Carry**: every entity derives from `Entity`, every controller carries `ApiController`.

## Endpoint Security

Every endpoint served from the rule's folder states its security in the Services model: marked Secured, with its roles or policy, or Unsecured, on itself or a folder, service or package above it. The drift engine already holds each endpoint's security in the code to the model, an unmarked endpoint's included, so `[AllowAnonymous]` on an endpoint the model leaves unmarked is drift. What it can't catch is an endpoint marked nowhere whose code says nothing either: the two agree, though nobody decided who may call it. This rule asks for the decision. An endpoint is served from the folder its code is in.

## Read-Only Queries

A Query of the Services model never creates, changes or deletes an entity of the Domain model, in its handler or the code that handler calls, as the drift engine reads what code does to an entity for the Entity Action links: a `new` or an add, a delete or remove, an update or save, or a load then a change. A save alone isn't a write.

## Aggregate Boundaries

Aggregates refer to each other by id. The Domain model gives the aggregates: a class owned through a composite association is part of its owner's aggregate, and a class nothing owns is an aggregate's root. An entity whose code holds another aggregate's entity (a property or field of its type, or a collection of it) is a finding, whether the model draws the association or not, and so is a Domain Repository of a part rather than a root.

## Suppressions Need a Reason

Code that turns a check off says why: C#'s `#pragma warning disable` and `[SuppressMessage]`, Java's `@SuppressWarnings`, and the comments a tool reads as one (`eslint-disable`, `@ts-ignore`, `@ts-expect-error`, `noqa`, `type: ignore`, `pylint: disable`, `NOSONAR`, `ReSharper disable`). A reason is the suppression's own justification (`Justification = "..."`, eslint's `-- ...`, the words after `@ts-expect-error` or a `noqa`'s codes), a comment after it on its line, or a comment on the line above. A `[SuppressMessage]` whose justification is `<Pending>` has none. Accept the suppressions already in the code as known violations to turn it on.

## No Placeholders

No unfinished work: a `TODO` or `FIXME` comment, a C# `NotImplementedException`, Apache Commons Lang's `NotImplementedException` in Java, or a Python `NotImplementedError` outside an `@abstractmethod`. Java's `UnsupportedOperationException` isn't one: a read-only collection throws it by design. Text in a string is not a comment.

## No Swallowed Exceptions

No empty `catch` or `except`: one with no statement and no comment, so an exception is dropped without a word of why. Python's `pass` and `...` are no statement. A comment in the block, or after its closing brace on that line, says why dropping it is right. A catch-all that logs is not one.

## Languages

The rules read what the drift engine's readers record, the same for every language it reads: C# (with Razor), Java, Python, and TypeScript and JavaScript (with Vue). A module that adds a language or an ecosystem's package files to the engine is covered by these rules once its reader records the same. Protected Files needs no reader, and Contract Compatibility and Endpoint Security compare the model, so they cover every HTTP framework whose code the engine checks against the model.

## Related Modules

- Intent.Common.DriftEngine: runs the rules, and documents scope, exceptions and known violations.
