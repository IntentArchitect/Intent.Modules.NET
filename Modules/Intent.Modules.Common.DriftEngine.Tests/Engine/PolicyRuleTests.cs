using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>
/// A module's policy rule type (<see cref="IPolicyRule"/>) runs once per element of its type with that element's settings, and
/// the engine does the rest: it drops what is outside the element's folder or in Context code, applies the exceptions of every
/// covering rule of the type, keeps known violations out, names the rule, and of several rules reporting one violation keeps
/// the deepest's (guardrails plan, decision 18).
/// </summary>
public class PolicyRuleTests
{
    private const string Order = """
        using System;

        namespace Shop.Domain;

        public class Order
        {
            public DateTime Placed { get; private set; }

            public void Place()
            {
                Placed = DateTime.Now;
                Console.WriteLine("Placed");
            }
        }
        """;

    private const string LegacyClock = """
        using System;

        namespace Shop.Domain.Legacy;

        public class LegacyClock
        {
            public DateTime Read() => DateTime.Now;
        }
        """;

    private const string ApiClock = """
        using System;

        namespace Shop.Api;

        public class ApiClock
        {
            public DateTime Read() => DateTime.Now;
        }
        """;

    [Fact]
    public void A_policy_rule_is_off_until_an_element_of_its_type_is_placed()
    {
        Run(rules: null).Findings.ShouldNotContain(x => x.Rule == "house/bannedName");
    }

    [Fact]
    public void Each_rule_reports_what_its_own_settings_ban_in_the_checked_code_it_covers()
    {
        var result = Run($"{Banned("banned-now", "No Now", "System.DateTime.Now", "Use TimeProvider")}, {Banned("console", "No Console", "System.Console", null)}");
        var findings = result.Findings.Where(x => x.Rule == "house/bannedName").ToList();
        // The rule looked everywhere; the Context row's src/Api code is read, not checked.
        findings.Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe(
            [("src/Domain/Legacy/LegacyClock.cs", 7), ("src/Domain/Order.cs", 11), ("src/Domain/Order.cs", 12)], ignoreOrder: true);
        findings.ShouldAllBe(x => x.Severity == "error" && x.Area == "Drift Scope");
        var now = findings.Single(x => x.Subject.File == "src/Domain/Order.cs" && x.Subject.Line == 11);
        now.Message.ShouldStartWith("`DateTime.Now` is `System.DateTime.Now`, which is banned. Rule: `No Now` (Use TimeProvider). Only when asked to accept it as a known violation, add ");
        now.Message.ShouldEndWith(
            "add `{ \"kind\": \"knownViolation\", \"rule\": \"house/bannedName\", \"file\": \"src/Domain/Order.cs\", \"member\": \"Order.Place\", \"key\": \"System.DateTime.Now\" }` to `Suppressions/No Now__bannedno.json`.");
        now.Against!.ShouldContain(x => x.Element == "banned-now");
        findings.Single(x => x.Subject.Line == 12).Against!.ShouldContain(x => x.Element == "console");
    }

    [Fact]
    public void Where_two_rules_report_the_same_violation_the_deepest_names_it_and_each_still_reports_its_own()
    {
        var result = Run($$"""
            {{Banned("banned-now", "No Now", "System.DateTime.Now\\nSystem.Console", "Use TimeProvider")}},
            { "id": "src", "type": "Folder", "name": "src", "children": [
              { "id": "domain-folder", "type": "Folder", "name": "Domain", "children": [ {{Banned("domain-now", "Domain Now", "System.DateTime.Now", "The domain is given the time")}} ] } ] }
            """);
        var findings = result.Findings.Where(x => x.Rule == "house/bannedName").ToList();
        findings.Count.ShouldBe(3);
        findings.Where(x => x.Message.Contains("`System.DateTime.Now`")).ShouldAllBe(x => x.Message.Contains("Rule: `Domain Now` on `src/Domain` (The domain is given the time)."));
        // The deeper rule bans nothing else, so the Root Folder's rule still reports Console there.
        findings.Single(x => x.Subject.Line == 12).Message.ShouldContain("Rule: `No Now` (Use TimeProvider).");
    }

    [Fact]
    public void A_deeper_rules_exception_excepts_a_shallower_rules_violation_and_one_matching_nothing_is_stale()
    {
        var result = Run($$"""
            {{Banned("banned-now", "No Now", "System.DateTime.Now", "Use TimeProvider", """
                { "id": "gone", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "OldClock", "Reason": "Removed" } } }
                """)}},
            { "id": "src", "type": "Folder", "name": "src", "children": [
              { "id": "domain-folder", "type": "Folder", "name": "Domain", "children": [ {{Banned("domain-console", "Domain Console", "System.Console", null, """
                { "id": "legacy", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "LegacyClock.Read", "Reason": "Being replaced" } } }
                """)}} ] } ] }
            """);
        result.Findings.Where(x => x.Rule == "house/bannedName").Select(x => (x.Subject.File, x.Subject.Line))
            .ShouldBe([("src/Domain/Order.cs", 11), ("src/Domain/Order.cs", 12)], ignoreOrder: true);
        result.Findings.Single(x => x.Rule == "optin/staleException").Subject.Element.ShouldBe("gone");
    }

    [Fact]
    public void Settings_a_rule_cant_use_are_a_configuration_error_on_its_element()
    {
        var result = Run(Banned("empty", "Nothing", "", null));
        var invalid = result.Findings.Single(x => x.Rule == "config/ruleInvalid");
        invalid.Subject.Element.ShouldBe("empty");
        invalid.Message.ShouldBe("The `Nothing` rule can't run: it bans nothing. List the names it bans in its Names, one per line.");
    }

    [Fact]
    public void A_known_violation_isnt_reported_and_one_fixed_leaves_its_list()
    {
        // A second entry keyed System.DateTime.Now anywhere would be LegacyClock's, moved: the list's third pass matches by key in
        // any file. Gone.cs used another banned name, which nothing uses now.
        var result = Run(Banned("banned-now", "No Now", "System.DateTime.Now\\nSystem.DateTime.UtcNow", null), new Dictionary<string, string>
        {
            ["No Now__bannedno.json"] = """
                {
                  "suppressions": [
                    { "kind": "knownViolation", "rule": "house/bannedName", "file": "src/Domain/Order.cs", "member": "Order.Place", "key": "System.DateTime.Now" },
                    { "kind": "knownViolation", "rule": "house/bannedName", "file": "src/Domain/Gone.cs", "member": "Gone.Read", "key": "System.DateTime.UtcNow" }
                  ]
                }
                """
        });
        result.Findings.Where(x => x.Rule == "house/bannedName").Select(x => x.Subject.File).ShouldBe(["src/Domain/Legacy/LegacyClock.cs"]);
        result.Suppressions["No Now__bannedno.json"].Select(x => x.File).ShouldBe(["src/Domain/Order.cs"]);
    }

    /// <summary>A Banned Names rule on the Root Folder, or wherever it is put, with its exceptions as children.</summary>
    private static string Banned(string id, string name, string names, string? reason, string exceptions = "") => $$"""
        { "id": "{{id}}", "type": "Banned Names", "name": "{{name}}",
          "stereotypes": { "Banned Names": { "Names": "{{names}}"{{(reason is null ? "" : $", \"Reason\": \"{reason}\"")}} } },
          "children": [ {{exceptions}} ] }
        """;

    /// <param name="rules">The Root Folder's child elements, as JSON array items: rule elements and folders holding them.</param>
    /// <param name="known">The Suppression Files' text, by file name.</param>
    private static RunResult Run(string? rules, IReadOnlyDictionary<string, string>? known = null)
    {
        var model = JsonNode.Parse("""
            {
              "designers": {
                "Codebase Structure": {
                  "packages": [{
                    "id": "root", "name": "Shop", "type": "Root Folder",
                    "stereotypes": { "Drift Scope": { "Entries": [
                      { "Glob": "src/**", "Scope": "In" },
                      { "Glob": "src/Api/**", "Scope": "Context", "Reason": "The composition root, read for what it registers" }
                    ] } }
                  }]
                }
              }
            }
            """)!;
        if (rules is not null)
        {
            model["designers"]!["Codebase Structure"]!["packages"]![0]!["elements"] = JsonNode.Parse($"[ {rules} ]");
        }

        var root = Directory.CreateTempSubdirectory("driftengine-policy-").FullName;
        try
        {
            Write(root, "src/Domain/Order.cs", Order);
            Write(root, "src/Domain/Legacy/LegacyClock.cs", LegacyClock);
            Write(root, "src/Api/ApiClock.cs", ApiClock);
            var packs = new[] { "intent.core" }.Select(Pack.Stock).OfType<Pack>().ToList();
            var extensions = StockExtensions.All.Where(x => !x.ClaimReaders.Any()).Append(new HouseExtension()).ToList();
            return DriftEngine.Run(new DriftInput(FixtureModel.Build(model), root, packs, extensions) { Suppressions = SuppressionText.Files(known) });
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

        public IEnumerable<IPolicyRule> PolicyRules => [new BannedNames()];
    }

    /// <summary>
    /// Every name the code refers to that may stand for a banned one, in every file, so the engine is what narrows it to the
    /// element's checked code.
    /// </summary>
    private sealed class BannedNames : IPolicyRule
    {
        public string Id => "house/bannedName";

        public string RuleType => "Banned Names";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var names = rule.Lines("Names");
            if (names.Count == 0)
            {
                throw new ArgumentException("it bans nothing. List the names it bans in its Names, one per line");
            }

            foreach (var file in context.Code.Files)
            {
                foreach (var reference in file.References)
                {
                    var qualified = context.Code.QualifiedNames(file, reference);
                    if (names.FirstOrDefault(n => qualified.Any(q => q == n || q.StartsWith(n + ".", StringComparison.Ordinal))) is { } banned)
                    {
                        yield return new RuleViolation(reference.At, banned, $"`{reference.Text}` is `{banned}`, which is banned.");
                    }
                }
            }
        }
    }
}
