# Claims and findings

The contract at the engine's centre. Vocabulary (block 1) turns the model into claims. Rules (blocks 3 and 4) take readings from the code graph (block 2). Policy (block 5) turns each claim and its reading into an outcome, and the outcomes into findings.

```mermaid
flowchart LR
  M[Intent model] -->|vocabulary| C[Claims]
  G[Code graph] -->|rules| R[Readings]
  C --> O[Outcomes]
  R --> O
  S[Scope] --> G
  O -->|policy| F[Findings]
  F --> H[Intent.Common.DriftReporting]
```

## The claim

A claim is one checkable statement the model makes about the code.

| Field            | Meaning                                                                                                                                | Example                                    |
| ---------------- | -------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------ |
| `kind`           | The claim kind, from the vocabulary                                                                                                    | `table.name`                               |
| `designer`       | The designer whose model states it                                                                                                     | `Domain`                                   |
| `element`        | The innermost model element that states it                                                                                             | the `Order` class                          |
| `path`           | The elements from the outermost owner to `element`                                                                                     | `Order` → `OrderDate`                      |
| `discriminator`  | What tells two claims of one kind on one element apart, when they can be several: an association, a marker's name, a registration kind | the `Order` → `OrderItem` association      |
| `expected`       | The value the model states (see [Values](#values))                                                                                     | `Orders`                                   |
| `stated`         | `always` (the code states it even by saying nothing) or `whenSet` (the model states it only when the code does), from the kind         | `whenSet`                                  |
| `bindings`       | The placeholders the claim's rules use, and their values                                                                               | `{ "Entity": "Order", "Table": "Orders" }` |
| `own`            | Which placeholders name the claim's own element, for the wrong-element check                                                           | `["Entity"]`                               |
| `parameterNames` | An operation's parameter names, in order, telling overloads apart                                                                      | `["orderId", "reason"]`                    |
| `source`         | The model feature that states the value, for fix messages                                                                              | the `Table` stereotype's `Name`            |
| `dependsOn`      | The claim this one is blocked by when that isn't verified, usually its owner's existence; or the claim it waits on that the code contradicts | `type.exists` on `Order`                   |
| `origin`         | The pack and vocabulary entry that produced it                                                                                         | `intent.domain@1.0.0`, entry `table.name`  |

A claim's identity is its designer, element, kind and discriminator. It is the same on every run, so a finding can be traced across runs and exceptions can never drift onto another claim.

**A claim exists only for what the model states.** An empty stereotype property is not a claim (decision 10). An unnamed index is a claim (decision 9). An element type, stereotype or association that no vocabulary covers is a `noVocabulary` finding, never silently skipped ([R6](requirements.md)).

## Values

A value has a type, and canonical text used for messages and for the `exact` comparer.

| Type       | Canonical text                                                             | Example                    |
| ---------- | -------------------------------------------------------------------------- | -------------------------- |
| `text`     | As stated, trimmed                                                         | `Orders`                   |
| `bool`     | `true` or `false`                                                          | `true`                     |
| `number`   | Invariant culture, no trailing zeros                                       | `200`                      |
| `list`     | Items joined by `, ` in order; a parameter is `name: type`                 | `CustomerId, OrderDate`, `id: guid, reason: string` |
| `set`      | Items sorted ordinally, joined by `, `                                     | `Admin, Manager`           |
| `type`     | Model type name, with `[]` for a collection and `?` for nullable           | `OrderItem[]`, `datetime?` |
| `route`    | Segments joined by `/`, parameters as `{name}`, no leading or trailing `/` | `api/orders/{id}`          |
| `presence` | `present` or `absent`                                                      | `present`                  |

A `type` value carries the model's type element, collection and nullability separately, so the `type` comparer can map each through the language profile ([rules.md](rules.md#language-profiles)). Model type names are Intent's (`guid`, `datetime`); a code type is shown as written (`Guid`, `DateTime`).

The run result and the suite's `expect` show both sides as canonical text, so `true`, `200` and `guid?` are strings there, and `null` is a side with no value.

## The reading

A rule's result for one claim.

| Field        | Meaning                                                                                                                                                                                                                         |
| ------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `value`      | The value read, typed as the claim's value. Missing when the rule found none.                                                                                                                                                   |
| `from`       | `code` (read from code the reader located), `inherited` (from an enclosing node), `default` (the code doesn't state it, so the framework's default applies) or `absent` (what the code leaves out, such as no `[Authorize]`). `default` and `absent` are **silence**. |
| `at`         | File, start and end line and column of the code read, or of the owner when the reading is silence. A node starts at its first attribute or annotation, if it has any. When a rule combines several nodes, `at` is the one it names as deciding. A reading of silence where no code is the place has none |
| `node`       | The code graph node the value came from                                                                                                                                                                                         |
| `rule`       | The extension and reader, or the engine's structure rule, that produced it                                                                                                                                                      |
| `text`       | The text read, for validation's probe                                                                                                                                                                                           |
| `failure`    | Why there is no value: `notFound`, `ambiguous`, `unreadable`, `unresolved`, `readerFailed` or `ruleFailed`, with detail                                                                                                         |
| `searched`   | For `notFound`: the files and types the rule looked in                                                                                                                                                                          |
| `candidates` | For `ambiguous`: every match, with its location                                                                                                                                                                                 |

An `outOfScope` reading also names the excluded file the find's steps matched (`shadowFile`) and the row that excludes it (`scopeRow`, as `<host element>#<row number>`). A `blocked` claim's `dependsOn` gives the identity of the claim it waits on.

## Outcomes

Every claim ends as exactly one outcome ([R1](requirements.md)). The engine decides it in this order; the first step that applies wins.

| #  | Condition                                                                                                                      | Outcome                                                            |
| -- | ------------------------------------------------------------------------------------------------------------------------------ | ------------------------------------------------------------------ |
| 1  | No active rule reads the claim's kind for this element                                                                         | can't verify, `noRule`                                             |
| 2  | The claim it `dependsOn` isn't verified, or a claim it `waitsOn` is contradicted                                               | can't verify, `blocked`                                            |
| 3  | The rule threw, or returned something malformed                                                                                | can't verify, `ruleFailed`                                         |
| 4  | A file the rule needed couldn't be read by its reader                                                                          | can't verify, `readerFailed`                                       |
| 5  | The rule needs a reader capability the reader lacks (name resolution, for example)                                             | can't verify, `unresolved`                                         |
| 6  | Nothing found in scope, but the code that would state it is in an out-of-scope file ([scope.md](scope.md#shadow-lookup))      | can't verify, `outOfScope`, naming the file and the scope row      |
| 7  | Several nodes match where one is expected                                                                                      | can't verify, `ambiguous`                                          |
| 8  | The reader recognises that the code states it in a form it can't read                                                          | can't verify, `unreadable`                                         |
| 9  | Nothing found, and the kind is an existence kind (`presence` comparer)                                                         | compare `absent`: contradicted when the model says present, as the code lacks it ([R8](requirements.md)); verified when the model says absent |
| 10 | The kind is `whenSet`, its owner was found, and the rule found nothing                                                         | contradicted: the code doesn't state it ([R4](requirements.md))    |
| 11 | The kind is `always`, and the reader reads what the code leaves out (no `[Authorize]` is `None`)                               | compare that value, marked as from silence ([R3](requirements.md)) |
| 12 | Nothing found, otherwise                                                                                                       | can't verify, `notFound`, saying what was searched                 |
| 13 | A value was read                                                                                                               | compare: verified or contradicted                                  |

Two consequences worth stating:

- **A `whenSet` kind never takes a value from silence.** A modelled table name with no `ToTable` is contradicted, even if EF Core's convention gives the same name (decision 4).
- **A missing type is one finding.** `type.exists` on `Order` is contradicted; every claim on `Order` and its members is `blocked`, with no finding of its own ([R5](requirements.md)).
- **So is a table nothing maps.** `entity.persisted` on `Order` is contradicted; its table name, key, indexes, columns and relationships wait on it (`waitsOn`), so they are `blocked` behind its one finding. A claim it waits on that can't be verified (no DbContext in scope) blocks nothing: that is no evidence the class isn't mapped, so its claims are checked on their own.

### Stated always, or only when set

Each claim kind declares which, in its vocabulary.

- **`always`**: the code states the value even by saying nothing. A class with no `abstract` modifier says it isn't abstract, so `type.abstract` with model `false` is verified from silence. Kinds: structure (types, members, nullability, modifiers), multiplicity, keys, and markers both ways.
- **`whenSet`**: the model states the value only where the code states it explicitly, so the claim exists only when the model property has a value, and the code saying nothing contradicts it. Kinds: stereotype-set values such as table name, schema, column name, column type, max length, route and verb overrides.

## Comparers

Each claim kind names its comparer ([R10](requirements.md)). Both sides are trimmed first.

| Comparer      | Verified when                                                                                                     | Example                                                      |
| ------------- | ----------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------ |
| `exact`       | The texts are equal, ordinally. The default.                                                                      | `Orders` = `Orders`, but not `orders`                        |
| `ignoreCase`  | The texts are equal ignoring case                                                                                 | SQL Server type `nvarchar` = `NVARCHAR`                      |
| `number`      | Both parse as the same number                                                                                     | `200` = `200.0`                                              |
| `list`        | The same items in the same order                                                                                  | index columns `CustomerId, OrderDate`                        |
| `subsequence` | The model's items appear in the code in the model's order; the code may have more                                 | enum literals: model `Draft, Paid`, code `Draft, Sent, Paid` |
| `set`         | The same items in any order                                                                                       | roles `Admin, Manager` = `Manager, Admin`                    |
| `subset`      | Every model item is in the code; the code may have more                                                           | a component uses at least the modelled services              |
| `within`      | Every code item is in the model; the model may allow more. A contradiction names each offending item and its line | a layer imports only from layers it may depend on            |
| `contains`    | The code's text contains the model's                                                                              | a page title within a heading                                |
| `type`        | The model type, mapped through the language profile, equals the code's type reference                             | model `Guid?` = C# `Guid?`, Java `UUID` with `@Nullable`     |
| `route`       | The routes have the same segments in order, ignoring a leading or trailing `/` and case in literal segments. A parameter matches a parameter in the same position with the same name, ignoring case and constraints; an optional `?` and a catch-all `*` must agree | `api/Orders/{id:guid}` = `/api/orders/{Id}`, not `api/orders/{id?}` |
| `version`     | The versions are equal ignoring a leading `v` and trailing `.0` parts                                             | `v1` = `1.0`                                                 |

The collection comparers (`list`, `subsequence`, `set`, `subset`, `within`) compare items exactly unless the kind names an `itemComparer`: `version` makes `1` and `v1.0` one item, `route` compares items as routes, and `type` compares a parameter's `name: type` by its name exactly and its type with the `type` comparer.
| `presence`    | Found in code exactly when the model says present                                                                 | a `[Serializable]` marker modelled and present               |

A pack's plug-in may add comparers ([rules.md](rules.md#plug-ins)).

## Findings

A finding is one row of the drift report. Claim outcomes produce most of them; scope, configuration, readers and opt-in rules produce the rest.

| Field      | Meaning                                                                                                   |
| ---------- | --------------------------------------------------------------------------------------------------------- |
| `rule`     | A stable id: `claim/<kind>`, `scope/<case>`, `optin/<rule>`, `engine/<case>` or `config/<case>`           |
| `area`     | The report Area                                                                                           |
| `severity` | From [Policy](#policy)                                                                                    |
| `message`  | One or two sentences: what disagrees, and which model property and code state it ([R14](requirements.md)) |
| `subject`  | What the finding is about: a model element, a file and line, or text                                      |
| `against`  | What it was compared with: a file and line; for a missing member, its owner's declaration                 |
| `claims`   | The claims the finding reports: one, or a blocked owner's and its dependants'                             |

### One finding per cause

A claim that isn't verified is one finding, with two exceptions, both for what the engine can't check. A codebase on a framework with no reader would otherwise get one row per element and claim, all saying the same thing.

- **`noRule`.** The `noRule` claims of one kind in one Area, with the same detail (the readers that found none of their framework's code in scope, or what a reader said its code can't say), are one `claim/<kind>` finding when they are on more than one element.
- **`engine/noVocabulary`.** The findings for one feature in one designer (an element type, an association type, a stereotype, or a stereotype property) are one finding when more than one element has it. A stereotype read on other element types is a cause of its own per element type it isn't read on.

The grouped finding's message gives the count, by element type where they differ, names the first three elements, and says what would check it. Its `subject` is text naming the cause, never the count or the elements, so it is the same finding when another element is modelled; `against` holds every element. One element with a cause keeps its own finding, on the element. Every claim keeps its own outcome in the run result, and nothing else groups: a contradicted claim, an opt-in rule's finding, `outOfScope` and `readerFailed` each need their own fix.

### Onto Intent.Common.DriftReporting

The engine reports through the hub exactly as Common.Drift does, in an Area named after the designer ([R12](requirements.md)).

| Finding                                                    | Area                        | Category                    | Subject                              | Against                                                    |
| ---------------------------------------------------------- | --------------------------- | --------------------------- | ------------------------------------ | ---------------------------------------------------------- |
| A contradicted or can't-verify claim                       | `<Designer>`                | `ModelCode`                 | `Element`, the innermost element     | `File` (path and line): where the code states it, or where a missing member belongs; none for a missing type |
| A model feature with no vocabulary (`engine/noVocabulary`) | `<Designer>`                | `ModelCode`                 | `Element`                            | none                                                       |
| A designer with content and no vocabulary                  | `<Designer>`                | `ModelCode`                 | `Text`, the designer                 | none                                                       |
| A link into a package the designer doesn't reference (`engine/unresolved`) | `<Designer>` | `ModelCode`                 | `Element`, the link's owner          | none                                                       |
| An opt-in rule's finding (`optin/*`)                       | the designer the rule names | `ModelCode`                 | `File` (path and line)               | `Element`, the nearest modelled owner, if any              |
| A reader failure for a file (`engine/readerFailed`)        | `Drift Scope`               | `Code`                      | `File`                               | none                                                       |
| Scope and configuration (`scope/*`, `config/*`)            | `Drift Scope`               | `Code`                      | `Element` (the scope host) or `Text` | none                                                       |

`Rule` on the hub's finding is the finding's `rule`. Claims `blocked` by another aren't separate rows. The hub names an element subject with the elements that own it, each a link: `Order`.`Total`.

The report holds only drift (decision 30). Info findings, the scope coverage listing (`scope/coverage`) and the `engine/notStated` note, go to the Software Factory log and never to the report. An Area is created by its first finding and declares no categories, so the report never shows an Area or category as clean.

### Messages

Messages name the element and the claim's label, never an id. Code goes in backticks, which the hub renders as code. They say what disagrees and where the model states it, nothing about the engine's own working: not what it searched, nor how many claims a missing element blocks, nor the file and line the finding already links.

| Outcome                  | Example message                                                                                                                                                           |
| ------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Contradicted, value      | Table name of `Order`: model `Orders`, code `Order`. Change the Table stereotype's Name, or the code's `ToTable`.                                                         |
| Contradicted, not stated | Table name of `Order`: model `Orders`, but the code doesn't state one. Add `ToTable` to the code, or clear the Table stereotype's Name if the convention's name is right. |
| Contradicted, missing    | `Order.OrderDate` isn't in the code.                                                                                                                                      |
| Contradicted, presence   | `GetCatalogItem` proxy request: in the code, not in the model. The model would state it in the Backend Operation stereotype on the Service Proxy's Operation.              |
| `ambiguous`              | Class `Order`: 2 types match, `src/Domain/Order.cs:5` and `src/Legacy/Order.cs:3`.                                                                                        |
| `outOfScope`             | Class `Order` isn't in scope. `src/Legacy/Order.cs`, which the Root Folder's scope row `src/Legacy/**` excludes ("being replaced by `src/Domain`"), may hold it.          |
| `unreadable`             | Max length of `Order.Name`: the code states it at `OrderConfiguration.cs:12` in a form the rule can't read.                                                               |
| `noRule`                 | Table schema of `Order`: no rule in the active packs reads it.                                                                                                            |
| `unresolved`             | Nullable of `Order.Notes`: the code's nullability is unknown, because `Order.cs` is outside a nullable context.                                                           |
| `readerFailed`           | Class `Order`: `src/Domain/Order.cs` couldn't be read by the C# reader.                                                                                                   |
| `ruleFailed`             | Table name of `Order`: rule `house/table.name` failed: the query's `ownerOf` names no Layer property.                                                                     |
| `noVocabulary`           | `Order`'s `Audited` stereotype: no pack says what it states in code. Add vocabulary for it, or declare it non-checkable with a reason.                                    |
| `noRule`, several        | Component kind can't be verified for 140 Components (noRule). Its readers (intent.react) found none of their framework's code in scope to read it from. First: `Home`, `Orders`, `Basket`. A custom drift rule can read it. |
| `noVocabulary`, several  | `Column` Collation is set on 52 elements and isn't checked: no pack says what it states in code. First: `Email`, `Notes`, `Name`. Add vocabulary for it, or declare it non-checkable with a reason. |

## Policy

### Default severities

| Finding                                                                          | Severity               |
| -------------------------------------------------------------------------------- | ---------------------- |
| Contradicted claim                                                               | Error                  |
| Can't-verify claim, every reason except the next two rows                        | Error                  |
| `engine/notStated`: nullability claims whose code is outside a nullable context, and type claims whose code leaves the type out, listed once per language and per which; no finding per claim | Info |
| `engine/notChecked`: claims a reader says the code has no place of its own to state (`notChecked`), such as a Domain constraint its entity's own code doesn't validate, listed once per reason with their counts by label and designer; no finding per claim | Info |
| `engine/noVocabulary`, and a designer with no vocabulary                         | Error                  |
| `engine/readerFailed` (the file)                                                 | Error                  |
| `engine/unresolved`: a link whose element Intent can't load, being in a package the designer has no package reference to; the link isn't read, and the run carries on | Error |
| `scope/missing` (no Drift Scope anywhere)                                        | Error                  |
| `scope/reason` (an Out row with no reason)                                       | Error                  |
| `scope/stale` (a row that decides nothing)                                       | Warning                |
| `optin/*` finding                                                                | Error                  |
| `optin/staleException` (an exception that matches nothing)                       | Warning                |
| `config/*` (an unknown pack or version, conflicting vocabulary, an invalid rule) | Error                  |
| `scope/coverage` (the listing)                                                   | Info                   |

Info is logged, never reported. Every can't-verify is an error because the model makes a claim the run couldn't check (principle 2). Open question 2 asks to confirm this.

The exception is a fact the code can't state at all. Outside a nullable context a C# reference type says nothing about nullability, so neither the model nor the code can be wrong about it, and it isn't drift. Each such claim is still can't verify, `unresolved`, in the run result, but it has no finding of its own: one `engine/notStated` note gives the count per designer and the files per top folder, and says that turning nullable reference types on makes them checkable. ClientA's first Software Factory run showed why: a codebase the recipe check reports clean came back with 753 errors, every one a `string` in a project with nullable off.

A type the code leaves out is the same. JavaScript declares no types, TypeScript infers the ones a declaration leaves out, and Python states one only in an annotation, so a JavaScript component's props, a TypeScript `useState(1)` and an unannotated Python attribute say nothing about the type the model states. Where the language profile has `untyped` ([rules.md](rules.md), Language profiles), each such `member.type`, `operation.returns`, `parameter.type` and `operation.parameters` claim, and the nullability claims on the same declarations, is can't verify, `unresolved`, with no finding of its own, and a second `engine/notStated` note per language lists them with the profile's `untyped.notStated`.

### No overrides

Nothing in the model changes a finding's severity (guardrails plan, decision 4). A rule is phased into existing code by its exceptions, not by lowering it to a warning, which a run with warnings alone wouldn't show anyway.

### Exceptions

Exceptions apply to opt-in rules only: a rule's Rule Exception children ([rules.md](rules.md#opt-in-must-be-modelled-rules)). They describe code the model deliberately doesn't describe. A claim can't be excepted: the model states it, so the model, the code or the rule must change.

## The run result

What a run produces, and what the acceptance suite asserts on. Its schema is [`schemas/run-result.schema.json`](schemas/run-result.schema.json).

- **claims**: every claim with its reading and outcome.
- **findings**: every finding, as reported to the hub.
- **coverage**: per scope row, the files and types it decides, plus the files the built-in exclusions skipped.
- **packs**: the packs used, with their versions.
- **files**: every file read, with its reader. The suite checks no out-of-scope file is in it ([R22](requirements.md)).
