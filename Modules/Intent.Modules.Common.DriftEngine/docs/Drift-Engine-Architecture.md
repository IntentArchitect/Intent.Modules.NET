# Drift engine architecture

The drift engine (Intent.Common.DriftEngine) checks that hand-written code still matches the Intent model. It runs on every Software Factory run and reports where the two disagree. It only reads code; it never writes it.

```mermaid
flowchart LR
    subgraph Inputs["Inputs"]
        direction LR
        Model["Designers<br/>Domain · Services · User Interface · …"]
        Config["Codebase Structure<br/>Drift Scope · Guardrails rules"]
        Lists["Committed lists<br/>known violations<br/>architecture decisions"]
        Code[("Code on disk<br/>C# · Java · TS/JS · Python · Protobuf · XAML")]
    end

    Host["<b>Intent.Common.DriftEngine</b><br/>DriftEngineReporter runs the engine<br/>after template execution"]

    subgraph Ext["Extensions (IDriftExtension)"]
        direction LR
        Stock["Stock Stacks<br/>languages · model concepts · framework readers"]
        Guard["Intent.DriftEngine.Guardrails<br/>policy rule types"]
        Custom["Custom Guardrails Module<br/>anything the Stock Stacks add,<br/>for the codebase's own needs"]
    end

    subgraph Core["Engine core (DriftEngine.Core): knows no technology"]
        direction TB
        S1["Read code<br/>each language fills one CodeGraph"]
        S2["Build claims<br/>each modelled fact becomes a claim"]
        S3["Check claims<br/>verified · contradicted · can't verify"]
        S4["Run rules<br/>policy rules · Must Be Modelled"]
        S5["Link elements to the code they verified"]
        S1 --> S2 --> S3 --> S4 --> S5
    end

    subgraph Out["Outputs"]
        direction LR
        Report["Drift report<br/>via Intent.Common.DriftReporting"]
        Links[".intent/model-links.json<br/>View Code · Open in IDE · Changes Review"]
        Known["Updated known violations lists<br/>staged when a violation is fixed or moves"]
        Guidance["AI agent instructions<br/>architecture-guidance-{application}.md<br/>written by the module from the Guardrails rules"]
    end

    Inputs --> Host
    Host --> Core
    Ext -.->|"plug in"| Core
    Core --> Out
```

The Extensions box is expanded in [Extensions](#extensions) below, which shows what each kind adds and how they're kept apart.

## How a run works

1. **Start.** `DriftEngineReporter` is a reporter of Intent.Common.DriftReporting, so it runs after the Software Factory has executed its templates. It adds the Stock Stacks to the extensions that other modules registered, and hands the model, the scope and the lists to the engine.
2. **Read the code.** The engine reads only the files the **Drift Scope** puts In or Context. Each language reader turns its files into one shared, language-neutral **CodeGraph**: files, types, members, calls, creations, literals and markup.
3. **Build claims.** Every fact the model states becomes a **claim**, for example "class `Order` has a member `Total`" or "operation `GetOrder` is `GET orders/{id}`".
4. **Check claims.** Claim readers answer each claim with one of three outcomes:
   - **Verified:** the code says the same thing.
   - **Contradicted:** the code says something else. This is drift.
   - **Can't verify:** the code doesn't say, so the engine gives the reason instead of guessing.

   A claim can wait on another claim, such as a column on its table mapping, so one fault in the code gives one finding, not a cascade.
5. **Run rules.** These checks go beyond a single claim:
   - **Policy rules**, such as Banned API and Layers.
   - **Must Be Modelled** rules, which report code the model doesn't describe. They are opt-in, placed on a folder or project in Codebase Structure.
   - **Exceptions**, **known violations** and **architecture decisions** take out findings that a team has accepted.
6. **Report and link.** Findings go into the drift report, grouped by designer (`Domain`, `Services`, `User Interface`), with scope and configuration problems under `Drift Scope`. The report holds only drift. Each element is linked to the code that verified it.

## Example

The Domain has a class `Order` with an attribute `Total : decimal`. That gives these claims:

| Claim                      | Code                                | Outcome                                                  |
| -------------------------- | ----------------------------------- | -------------------------------------------------------- |
| type `Order` exists        | `public class Order`                | verified                                                 |
| `Order` has member `Total` | `public double Total { get; set; }` | verified                                                 |
| `Total` is `decimal`       | `double`                            | **contradicted**: "type: model `decimal`, code `double`" |

The C# reader read the class. If `Order` also states a table name, the EF Core reader checks its `ToTable(...)`, and a Java app's JPA reader would check its `@Table` against the same claim.

## Extensions

The core knows no language and no framework. Everything it checks comes from extensions, and all of them implement the same contract, `IDriftExtension`. There are three kinds:

| Kind                              | Where it comes from                                                      | What it adds                                                                                                                                                                                                                                                                                       |
| --------------------------------- | ------------------------------------------------------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Stock Stacks**                  | Ships inside Intent.Common.DriftEngine (`DriftEngine.Stacks`)            | The languages, model concepts and framework readers every application gets.                                                                                                                                                                                                                        |
| **Intent.DriftEngine.Guardrails** | A separate module a team installs                                        | Policy rule types placed on the Codebase Structure designer, such as Banned API, Layers, Dependency Restriction, Contract Compatibility, New Packages and Protected Files.                                                                                                                         |
| **Custom Guardrails Module**      | A solution's own module, built with the `create-custom-guardrails` skill | Anything the Stock Stacks can add (languages, package ecosystems, model concepts, framework readers) and any rule type, for the frameworks, patterns and conventions the stock extensions don't cover. It can also replace a stock part, and adds the designer constructs its model concepts need. |

The Stock Stacks fall into four groups. A Custom Guardrails Module has the same reach: it can add to any of those groups, and it can add rules too. Each extension only talks to the core:

```mermaid
flowchart TB
    subgraph Stock["Stock Stacks (DriftEngine.Stacks)"]
        direction TB
        Lang["<b>Languages</b><br/>C# · Java · TypeScript/JS<br/>Python · Protobuf · XAML<br/><i>write the CodeGraph</i>"]
        Eco["<b>Package ecosystems</b><br/>NuGet · npm · Maven · Gradle · PyPI<br/><i>write the CodeGraph</i>"]
        Concepts["<b>Model concepts</b><br/>Relational · HTTP · Constraints · CQRS<br/><i>state claims, read no code</i>"]
        Frameworks["<b>Framework readers</b><br/>EF Core · JPA · SQLAlchemy<br/>ASP.NET Core · Spring MVC · FastAPI · Nitro<br/>DataAnnotations · Bean Validation · FluentValidation<br/>Blazor · MVC · MAUI · Vue · Nuxt · React · Angular<br/><i>read the CodeGraph, answer claims</i>"]
        Lang ~~~ Eco ~~~ Concepts ~~~ Frameworks
    end

    subgraph Guard["Intent.DriftEngine.Guardrails"]
        Policy["<b>Policy rule types</b><br/>Banned API · Layers<br/>Dependency Restriction<br/>Contract Compatibility<br/>New Packages · Protected Files · …<br/><i>read the CodeGraph, report findings</i>"]
    end

    subgraph Custom["Custom Guardrails Module: same reach as the Stock Stacks"]
        direction TB
        CLang["<b>Languages and package ecosystems</b><br/>ones the stock don't read, or replacements<br/><i>write the CodeGraph</i>"]
        CConcepts["<b>Model concepts</b><br/>its own designers and stereotypes<br/><i>state claims</i>"]
        CReaders["<b>Framework readers and refiners</b><br/>its own frameworks and helpers<br/><i>read the CodeGraph, answer claims</i>"]
        CRules["<b>Rules</b><br/>policy and Must Be Modelled rule types<br/><i>read the CodeGraph, report findings</i>"]
        CLang ~~~ CConcepts ~~~ CReaders ~~~ CRules
    end

    subgraph Core["Engine core: the only thing extensions talk to"]
        direction LR
        Graph[("CodeGraph<br/>what the code says")]
        Claims[("Claims<br/>what the model says")]
        Findings[("Findings")]
        Graph ~~~ Claims ~~~ Findings
    end

    Stock --> Core
    Guard --> Core
    Custom --> Core
```

### How extensions are isolated

Each claim goes through a chain of readers. The extension registered last is asked first, so a Custom Guardrails Module comes before the Stock Stacks. Only extensions that read the claim's kind are asked, and each one either answers or passes the claim on:

```mermaid
sequenceDiagram
    participant Core as Engine core
    participant Custom as Custom Guardrails Module
    participant JPA as JPA reader (Stock)
    participant EF as EF Core reader (Stock)
    Note over Core,Custom: Claim from the Relational concept:<br/>Order is mapped to the table Orders
    Core->>Custom: read this claim
    Custom-->>Core: pass (not its pattern)
    Core->>JPA: read this claim
    JPA-->>Core: pass (no JPA in this code)
    Core->>EF: read this claim
    EF-->>Core: ToTable("Order"), so contradicted
    Note over Core,EF: If a reader throws, the core catches it. The claim becomes "can't verify",<br/>one config/pluginFailed finding names the extension, and the run carries on.
```

What keeps extensions apart:

- **They share data, not calls.** Languages write the CodeGraph, model concepts state claims, and everything else reads those through the core. A framework reader depends only on its language and its model concept, never on another framework. EF Core, JPA and SQLAlchemy all answer the Relational concept's claims without knowing the others exist.
- **A framework only answers for its own code.** The EF Core reader answers only when the code uses EF Core. Otherwise it passes the claim on, so a Java application never gets an EF Core answer.
- **A failure stays inside its extension.** An exception in a reader, rule or claim source is caught. Only the claims it was reading become "can't verify", and one `config/pluginFailed` finding names the extension, the part that threw and where.
- **Override, never edit.** A Custom Guardrails Module changes stock behaviour by replacing it: a rule with a stock rule's id, a language with a stock language's name, or a claim for the same element and kind. It can also refine what a stock reader sees, such as the codebase's own helper that parses a string into an enum, without repeating the stock comparison. The stock code itself never changes.
- **Separate modules.** Intent.DriftEngine.Guardrails and Custom Guardrails Modules compile against the engine's assemblies, ship none of them, and register themselves at the start of each run by deriving from `DriftEngineExtensionBase`.

## Where things live

| Project                                    | What it holds                                                                                                                                                                                                                                                                                             |
| ------------------------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Intent.Modules.Common.DriftEngine`        | The module: the host (`FactoryExtensions/DriftEngineReporter`, `Reporting/DriftEngineReport`), the extension base for other modules (`Api/DriftEngineExtensionBase`), the Codebase Structure settings (Drift Scope, Guardrails, Must Be Modelled, Rule Exception) and the architecture guidance template. |
| `Intent.Modules.Common.DriftEngine.Core`   | The engine: scope, packs, claims, `CodeGraph`, the extension API (`IDriftExtension`, `IPolicyRule`), rules, known violations, architecture decisions and code links. It references no parser and no framework.                                                                                            |
| `Intent.Modules.Common.DriftEngine.Stacks` | The Stock Stacks, one folder each, registered in `StockExtensions.cs`.                                                                                                                                                                                                                                    |
| `Intent.Modules.Common.DriftEngine.Tests`  | The acceptance suite: it runs the core on fixture data, with no Software Factory.                                                                                                                                                                                                                         |
| `Intent.Modules.DriftEngine.Guardrails`    | The Intent.DriftEngine.Guardrails module: its policy rule types are in `Rules/`, registered by `FactoryExtensions/GuardrailsDriftExtension`.                                                                                                                                                              |

## Further reading

- [README](README.md): what it checks, how to set the scope, rules and lists.
- [CONTEXT.md](../CONTEXT.md): every design decision and why it was made.
- [spec/](spec/README.md): the specification, including the claim catalog, packs and the code reader.
