using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// The architecture guidance file (guardrails plan, decision 29): every rule element under the folder it covers, each in one
/// line saying what it asks of the code, why, where its Filter narrows it and what its exceptions leave out.
/// </summary>
public class ArchitectureGuidanceTests
{
    [Fact]
    public void Every_rule_is_stated_under_its_folder_with_its_reason_filter_and_exceptions()
    {
        var elements = string.Join(", ",
            Rule("clock", "Banned API", "No DateTime.Now", new Dictionary<string, string>
            {
                ["APIs"] = "System.DateTime.Now\nSystem.DateTime.UtcNow",
                ["Use Instead"] = "TimeProvider",
                ["Reason"] = "Time must be testable"
            }, """{ "id": "legacy", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "src/Legacy/**", "Reason": "Being replaced" } } }"""),
            Rule("packages", "New Packages", "Approve new packages", new Dictionary<string, string>
            {
                ["Mode"] = "Needs approval",
                ["Major Upgrades"] = "true",
                ["Reason"] = "A person sees every new package"
            }),
            Folder("src", string.Join(", ",
                Folder("Shop.Domain", string.Join(", ",
                    Rule("domain", "Layer", "Domain", new Dictionary<string, string>()),
                    Rule("no-ef", "Dependency Restriction", "No EF Core in the domain", new Dictionary<string, string>
                    {
                        ["Namespaces"] = "Microsoft.EntityFrameworkCore",
                        ["Packages"] = "Microsoft.EntityFrameworkCore*",
                        ["Reason"] = "Persistence belongs in Infrastructure"
                    }),
                    Rule("modelled", "Must Be Modelled", "Model the domain", new Dictionary<string, string> { ["What"] = "Types\nMembers" }))),
                Folder("Shop.Infrastructure", string.Join(", ",
                    Rule("infrastructure", "Layer", "Infrastructure", new Dictionary<string, string>()),
                    Rule("migrations", "Protected Files", "Applied migrations", new Dictionary<string, string>
                    {
                        ["Protection"] = "Existing files frozen",
                        ["Filter"] = "Migrations/**\n!Migrations/*ModelSnapshot.cs",
                        ["Reason"] = "An applied migration has run on databases"
                    }))),
                Folder("Shop.Api", Rule("contracts", "Contract Compatibility", "Public API", new Dictionary<string, string> { ["Reason"] = "Clients upgrade on their own schedule" })))));
        var associations = """{ "id": "infrastructure-on-domain", "type": "May Depend On", "source": { "element": "infrastructure" }, "target": { "element": "domain" } }""";

        Guidance(elements, associations).ShouldBe("""
            ---
            description: The architecture rules of the Shop application's code, where each applies and why. Every Software Factory run enforces them; read them before writing or changing its code.
            alwaysApply: true
            ---

            # Architecture guidance: Shop

            Every Software Factory run checks these rules and fails on a break, naming the rule. Follow them as you write code. Each heading is a folder, and a rule covers it and everything in it.

            If a rule stops a change you need, ask the user; never add a rule exception, a known violation or a decision, or change a rule, yourself. Each rule's known violations and decisions are JSON lists in `KnownViolations/` (`{ "violations": [ … ] }`) and `Decisions/` (`{ "decisions": [ … ] }`), one file per rule. When the user accepts a finding, run the Software Factory and read it in the drift report: it ends with the entry to add and its file. Add just that entry, creating the file if it's missing; any JSON layout is fine.

            ## Everywhere

            - **No DateTime.Now** (Banned API): Don't use `System.DateTime.Now` or `System.DateTime.UtcNow`; use `TimeProvider` instead. Why: Time must be testable.
              - Except `src/Legacy/**`: Being replaced.
            - **Approve new packages** (New Packages): Ask the user before adding a package or moving one to a new major version. Why: A person sees every new package.

            ## `src/Shop.Api`

            - **Public API** (Contract Compatibility): The endpoints and messages defined here change only additively: a request may gain optional fields, a response or message any field. To change or remove one, add a new API version, or deprecate it first; preview versions may change freely. Why: Clients upgrade on their own schedule.

            ## `src/Shop.Domain`

            - **Domain** (Layer): Code here may use only code in this Layer or in no Layer.
            - **No EF Core in the domain** (Dependency Restriction): Code here may not use the `Microsoft.EntityFrameworkCore` namespace or the `Microsoft.EntityFrameworkCore*` package: depend on an abstraction defined here instead. Why: Persistence belongs in Infrastructure.
            - **Model the domain** (Must Be Modelled): Model all types and members (indexes, endpoints and regions included) here as you write them: code the model doesn't describe fails the run.

            ## `src/Shop.Infrastructure`

            - **Infrastructure** (Layer): Code here may use only code in this Layer, in the `Domain` Layer or in no Layer.
            - **Applied migrations** (Protected Files): Don't change, rename or delete files that exist on the default branch; add new files instead. Why: An applied migration has run on databases.
              - Only in `Migrations/**`, not in `Migrations/*ModelSnapshot.cs`.

            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void The_design_and_hygiene_rules_state_what_they_ask_in_a_sentence()
    {
        var none = new Dictionary<string, string>();
        var elements = string.Join(", ",
            Rule("naming", "Naming and Placement", "Handlers", new Dictionary<string, string> { ["Types Deriving From"] = "IRequestHandler", ["Must Be Named"] = "*Handler", ["Must Live Under"] = "Features/*/**" }),
            Rule("shape", "Required Shape", "Entities", new Dictionary<string, string> { ["Types Named"] = "*", ["Must Derive From"] = "Entity", ["Must Carry"] = "Table" }),
            Rule("security", "Endpoint Security", "Endpoint Security", none),
            Rule("queries", "Read-Only Queries", "Read-Only Queries", none),
            Rule("aggregates", "Aggregate Boundaries", "Aggregate Boundaries", none),
            Rule("suppressions", "Suppressions Need a Reason", "Suppressions Need a Reason", none),
            Rule("placeholders", "No Placeholders", "No Placeholders", none),
            Rule("catches", "No Swallowed Exceptions", "No Swallowed Exceptions", none),
            Folder("src/Features", Rule("slices", "Slices", "Slices", none)));

        var guidance = Guidance(elements)!;
        guidance.ShouldContain("- **Handlers** (Naming and Placement): Types deriving from `IRequestHandler` are named like `*Handler` and live under `Features/*/**`.\n");
        guidance.ShouldContain("- **Entities** (Required Shape): All types derive from `Entity` and carry `Table`.\n");
        guidance.ShouldContain("- **Endpoint Security**: Mark every endpoint served from here Secured or Unsecured in the Services model, on itself or a folder or service above it. Ask the user before marking one Unsecured.\n");
        guidance.ShouldContain("- **Read-Only Queries**: Queries only read: a query's handler never creates, changes or deletes an entity; do that in a command.\n");
        guidance.ShouldContain("- **Aggregate Boundaries**: Aggregates refer to each other by id: an entity here holds no other aggregate's entity, and only an aggregate's root has a repository.\n");
        guidance.ShouldContain("- **Suppressions Need a Reason**: Give every suppression a reason: a comment after it or on the line above, or its own justification.\n");
        guidance.ShouldContain("- **No Placeholders**: Leave no TODO or FIXME comments and no not-implemented throws: finish the work before you stop.\n");
        guidance.ShouldContain("- **No Swallowed Exceptions**: No empty catch blocks: handle, rethrow or log the exception, or say in the block why dropping it is right.\n");
        guidance.ShouldContain("## `src/Features`\n\n- **Slices**: Each folder here is a slice, whose code may use only its own code and code in no slice: put what slices share outside them.\n");
    }

    [Fact]
    public void An_application_with_no_rules_has_no_guidance_file()
    {
        Guidance(Folder("src", """{ "id": "domain", "type": "Folder", "name": "Shop.Domain", "children": [] }""")).ShouldBeNull();
    }
}
