using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>
/// A module's own "must be modelled" rule finds code and nothing else: the engine turns it on where an element of the rule's
/// type is placed on the Codebase Structure designer, narrows it by the element's folder and Filter, keeps what a Context row
/// decides and what the element's exceptions match out of the report, and flags an exception that matches nothing, as it
/// does for its own rules. A module's <see cref="IDriftRule"/> finding about a Context file is dropped too: that code is read,
/// not checked. A later module's rule of the same id replaces an earlier one.
/// </summary>
public class OptInRuleTests
{
    private const string Order = """
        namespace Shop.Domain;

        public class Order
        {
            public Guid Id { get; set; }
        }
        """;

    private const string PlaceOrderHandler = """
        namespace Shop.Domain;

        public class PlaceOrderHandler
        {
        }
        """;

    private const string LegacyHandler = """
        namespace Shop.Domain;

        public class LegacyHandler
        {
        }
        """;

    private const string ApiHandler = """
        namespace Shop.Api;

        public class ApiHandler
        {
        }
        """;

    [Fact]
    public void A_modules_opt_in_rule_is_off_until_an_element_of_its_type_turns_it_on()
    {
        var result = Run(rules: null);
        result.Findings.ShouldNotContain(x => x.Rule == "optin/house.handler");
    }

    [Fact]
    public void A_run_tells_its_host_each_step_as_it_starts_each_opt_in_rule_by_name_and_times_the_rule()
    {
        var steps = new List<string>();
        var result = Run(HandlerRule(), new Dictionary<string, string>(), steps.Add, []);
        steps.ShouldBe([
            "reading the code", $"reading {result.Claims.Count} claims", "running the rules", "running opt-in rule `optin/house.handler`", "finding unread code",
            "linking elements to their code"
        ]);
        // Its count is what the rule found, before Context code and exceptions are left out: the Api handler too.
        result.Timings.ShouldContain(x => x.What == "optin/house.handler" && x.Count == 3);
    }

    [Fact]
    public void Turned_on_it_reports_checked_code_and_not_Context_code()
    {
        var result = Run(HandlerRule());
        var findings = result.Findings.Where(x => x.Rule == "optin/house.handler").ToList();
        findings.Select(x => x.Subject.File).ShouldBe(["src/Domain/LegacyHandler.cs", "src/Domain/PlaceOrderHandler.cs"]);
        findings.ShouldAllBe(x => x.Severity == "error" && x.Area == "Domain" && x.Subject.Line == 3);
        // Each finding names the rule that turned it on, with its reason, and links to it, then gives the line its rule's known
        // violations list would hold it on.
        findings.ShouldAllBe(x => x.Message.Contains("Rule: `Handlers` (Every handler is designed). Only when asked to accept it as a known violation, add "));
        findings[0].Message.ShouldEndWith(
            "add `{ \"kind\": \"knownViolation\", \"rule\": \"optin/house.handler\", \"file\": \"src/Domain/LegacyHandler.cs\", \"member\": \"LegacyHandler\", \"key\": \"LegacyHandler\" }` to `Suppressions/Handlers__handlers.json`.");
        findings.ShouldAllBe(x => x.Against!.Any(a => a.Element == "handlers"));
    }

    [Fact]
    public void An_exception_keeps_its_code_out_and_one_matching_nothing_is_stale()
    {
        var result = Run(HandlerRule(exceptions: """
            { "id": "legacy", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "LegacyHandler", "Reason": "Being replaced" } } },
            { "id": "gone", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "src/Domain/Gone/**", "Reason": "Removed last release" } } }
            """));
        result.Findings.Where(x => x.Rule == "optin/house.handler").Select(x => x.Subject.File).ShouldBe(["src/Domain/PlaceOrderHandler.cs"]);
        var stale = result.Findings.Single(x => x.Rule == "optin/staleException");
        stale.Message.ShouldContain("src/Domain/Gone/**");
        stale.Subject.Element.ShouldBe("gone");
        // Its correction is the entry's removal from its exception, for a tool that tidies the exceptions it wrote.
        stale.Corrections.ShouldBe([new ModelCorrection(ModelCorrection.RemoveException, "gone") { Entry = "src/Domain/Gone/**" }]);
    }

    [Fact]
    public void An_exceptions_name_takes_a_wildcard_and_a_file_glob_still_stays_in_its_folder()
    {
        var result = Run(HandlerRule(exceptions: """
            { "id": "wrapper", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "*OrderHandler", "Reason": "Order handlers are the idempotency wrapper" } } },
            { "id": "root-files", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "src/*.cs", "Reason": "Root files only" } } }
            """));
        result.Findings.Where(x => x.Rule == "optin/house.handler").Select(x => x.Subject.File).ShouldBe(["src/Domain/LegacyHandler.cs"]);
        // `src/*.cs` is a file glob, whose `*` stays within `src`: it matches neither handler, so it is stale.
        result.Findings.Single(x => x.Rule == "optin/staleException").Message.ShouldContain("src/*.cs");
    }

    [Fact]
    public void A_rules_filter_narrows_it_within_its_folder()
    {
        var result = Run(HandlerRule(filter: "src/Domain/Place*"));
        result.Findings.Where(x => x.Rule == "optin/house.handler").Select(x => x.Subject.File).ShouldBe(["src/Domain/PlaceOrderHandler.cs"]);
    }

    [Fact]
    public void A_folder_a_rule_leaves_out_is_a_bang_line_in_its_Filter()
    {
        // A rule has no off switch: the Root Folder's rule leaves src/Domain out with `!`, so its handlers aren't reported.
        var result = Run(HandlerRule(filter: @"**\n!src/Domain/**"));
        result.Findings.ShouldNotContain(x => x.Rule == "optin/house.handler");
    }

    [Fact]
    public void A_rule_on_a_project_covers_the_folder_Intent_resolves_for_it_not_its_name()
    {
        // The project is named Shop.Domain, and its Relative Location puts it in src/Domain, as the host's output targets say.
        const string project = """
            { "id": "domain-project", "type": "C# Project (.NET)", "name": "Shop.Domain", "children": [
              { "id": "project-handlers", "type": "Handlers Modelled", "name": "Handlers", "stereotypes": { "Handlers Modelled": {} } } ] }
            """;
        var placed = Run(project, new Dictionary<string, string> { ["domain-project"] = "src/Domain" });
        placed.Findings.Where(x => x.Rule == "optin/house.handler").Select(x => x.Subject.File)
            .ShouldBe(["src/Domain/LegacyHandler.cs", "src/Domain/PlaceOrderHandler.cs"]);

        // Read by its name, the project would be the folder Shop.Domain, which holds nothing.
        var byName = Run(project, new Dictionary<string, string>());
        byName.Findings.ShouldNotContain(x => x.Rule == "optin/house.handler");
    }

    [Fact]
    public void An_exception_with_no_reason_is_a_configuration_error_on_the_exception()
    {
        var result = Run(HandlerRule(exceptions: """
            { "id": "unexplained", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "LegacyHandler" } } }
            """));
        result.Findings.Single(x => x.Rule == "config/exceptionReason").Subject.Element.ShouldBe("unexplained");
    }

    [Fact]
    public void A_modules_rule_finding_about_a_Context_file_is_dropped()
    {
        var result = Run(rules: null);
        result.Findings.Where(x => x.Rule == "house/handlerSuffix").Select(x => x.Subject.File)
            .ShouldBe(["src/Domain/LegacyHandler.cs", "src/Domain/PlaceOrderHandler.cs"], ignoreOrder: true);
    }

    [Fact]
    public void A_later_modules_rule_of_the_same_id_replaces_the_earlier_one()
    {
        var result = Run(rules: null, new OverrideExtension());
        result.Findings.ShouldNotContain(x => x.Rule == "house/handlerSuffix");
        var replaced = result.Findings.Where(x => x.Rule == "scope/replacedRule").ShouldHaveSingleItem();
        replaced.Severity.ShouldBe("info");
        replaced.Message.ShouldBe("The house.override extension's rule `house/handlerSuffix` replaces the house extension's, which doesn't run.");
    }

    /// <summary>The house's handler rule placed on the Root Folder, with its exceptions as children.</summary>
    private static string HandlerRule(string exceptions = "", string? filter = null) => $$"""
        { "id": "handlers", "type": "Handlers Modelled", "name": "Handlers",
          "stereotypes": { "Handlers Modelled": { "Reason": "Every handler is designed"{{(filter is null ? "" : $", \"Filter\": \"{filter}\"")}} } },
          "children": [ {{exceptions}} ] }
        """;

    private static RunResult Run(string? rules, params IDriftExtension[] later) => Run(rules, new Dictionary<string, string>(), later);

    /// <param name="rules">The Root Folder's child elements, as JSON array items: rule elements and folders holding them.</param>
    /// <param name="folderPaths">Each element's folder as the host resolves it, by id (<see cref="DriftInput.FolderPaths"/>).</param>
    private static RunResult Run(string? rules, IReadOnlyDictionary<string, string> folderPaths, params IDriftExtension[] later) => Run(rules, folderPaths, null, later);

    /// <param name="progress">Told each step of the run as it starts (<see cref="DriftInput.Progress"/>).</param>
    private static RunResult Run(string? rules, IReadOnlyDictionary<string, string> folderPaths, Action<string>? progress, IDriftExtension[] later)
    {
        var stereotypes = new JsonObject
        {
            ["Drift Scope"] = JsonNode.Parse("""
                { "Entries": [
                  { "Glob": "src/**", "Scope": "In" },
                  { "Glob": "src/Api/**", "Scope": "Context", "Reason": "The composition root, read for what it registers" }
                ] }
                """)
        };

        var model = JsonNode.Parse("""
            {
              "designers": {
                "Domain": {
                  "packages": [{
                    "id": "domain", "name": "Shop.Domain",
                    "elements": [
                      { "id": "order", "type": "Class", "name": "Order",
                        "children": [ { "id": "order-id", "type": "Attribute", "name": "Id", "typeRef": { "type": "guid" } } ] }
                    ]
                  }]
                },
                "Codebase Structure": {
                  "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder" }]
                }
              }
            }
            """)!;
        model["designers"]!["Codebase Structure"]!["packages"]![0]!["stereotypes"] = stereotypes;
        if (rules is not null)
        {
            model["designers"]!["Codebase Structure"]!["packages"]![0]!["elements"] = JsonNode.Parse($"[ {rules} ]");
        }

        var root = Directory.CreateTempSubdirectory("driftengine-optin-").FullName;
        try
        {
            Write(root, "src/Domain/Order.cs", Order);
            Write(root, "src/Domain/PlaceOrderHandler.cs", PlaceOrderHandler);
            Write(root, "src/Domain/LegacyHandler.cs", LegacyHandler);
            Write(root, "src/Api/ApiHandler.cs", ApiHandler);
            string[] stock = ["intent.core", "intent.domain"];
            var packs = stock.Select(Pack.Stock).OfType<Pack>().ToList();
            var extensions = StockExtensions.All.Where(x => !x.ClaimReaders.Any()).Append(new HouseExtension()).Concat(later).ToList();
            return DriftEngine.Run(new DriftInput(FixtureModel.Build(model), root, packs, extensions) { FolderPaths = folderPaths, Progress = progress });
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void Write(string root, string path, string content)
    {
        var file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }

    private sealed class HouseExtension : IDriftExtension
    {
        public string Id => "house";

        public IEnumerable<IOptInRule> OptInRules => [new Handlers()];

        public IEnumerable<IDriftRule> Rules => [new HandlerSuffix()];
    }

    /// <summary>Every handler the model doesn't describe, wherever it is: the engine narrows it to checked code.</summary>
    private sealed class Handlers : IOptInRule
    {
        public string Id => "house.handler";

        public string RuleType => "Handlers Modelled";

        public IEnumerable<UnmodelledCode> Find(RuleContext context) => context.Code.Types
            .Where(x => x.Name.EndsWith("Handler", StringComparison.Ordinal) && !context.IsLocated(x))
            .Select(x => new UnmodelledCode("Domain", x.At, x.Name, $"`{x.Name}` is a handler the model doesn't describe.", Type: x.Name));
    }

    /// <summary>A finding about every handler's file, Context or not: the engine drops the Context one.</summary>
    private sealed class HandlerSuffix : IDriftRule
    {
        public string Id => "house/handlerSuffix";

        public IEnumerable<Finding> Check(RuleContext context) => context.Code.Types
            .Where(x => x.Name.EndsWith("Handler", StringComparison.Ordinal))
            .Select(x => new Finding("house/handlerSuffix", "Handlers", "Code", "warning", $"`{x.Name}` is a handler.", new Anchor(File: x.At.File, Line: x.At.Line)));
    }

    /// <summary>A module registered after the house's, turning its handler rule off with one of the same id that reports nothing.</summary>
    private sealed class OverrideExtension : IDriftExtension
    {
        public string Id => "house.override";

        public IEnumerable<IDriftRule> Rules => [new Off()];

        private sealed class Off : IDriftRule
        {
            public string Id => "house/handlerSuffix";

            public IEnumerable<Finding> Check(RuleContext context) => [];
        }
    }
}
