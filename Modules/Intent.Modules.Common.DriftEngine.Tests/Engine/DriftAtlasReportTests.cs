using System.Text.Json.Nodes;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Reporting;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Tests.Harness;
using Intent.Modules.Common.DriftReporting.Api;
using Intent.Utils;
using NSubstitute;
using Sdk = Intent.Engine.Drift;

namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>
/// What a run reports to the Drift tab besides its findings: the engine gives each rule element, Layer, known
/// violation, Rule Exception, approval and Out row, and <see cref="DriftEngineReport"/> declares them through the run's
/// <see cref="IDriftContext"/>, as the module's reporter does.
/// </summary>
public class DriftAtlasReportTests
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

    private const string Rules = """
        { "id": "banned-now", "type": "Banned Names", "name": "No Now",
          "stereotypes": { "Banned Names": { "Names": "System.DateTime.Now\nSystem.DateTime.UtcNow", "Reason": "Use TimeProvider" } },
          "children": [
            { "id": "legacy-exception", "type": "Rule Exception", "name": "Exception",
              "stereotypes": { "Rule Exception": { "Match": "LegacyClock\nOldClock.Read", "Reason": "Being replaced" } } }
          ] },
        { "id": "app-layer", "type": "House Layer", "name": "Application",
          "stereotypes": { "House Layer": { "May Use": "domain-layer" } } },
        { "id": "src", "type": "Folder", "name": "src", "children": [
          { "id": "domain-folder", "type": "Folder", "name": "Domain", "children": [
            { "id": "domain-layer", "type": "House Layer", "name": "Domain",
              "stereotypes": { "House Layer": { "Breaks To": "app-layer" } } }
          ] } ] }
        """;

    /// <summary>The file holds the violation the code still has, at its line 3, and one fixed since, at line 4.</summary>
    private const string KnownList = """
        {
          "suppressions": [
            { "kind": "knownViolation", "rule": "house/bannedName", "file": "src/Domain/Order.cs", "member": "Order.Place", "key": "System.DateTime.Now" },
            { "kind": "knownViolation", "rule": "house/bannedName", "file": "src/Domain/Gone.cs", "member": "Gone.Read", "key": "System.DateTime.UtcNow" }
          ]
        }
        """;

    private const string ApprovalList = """
        {
          "suppressions": [
            { "kind": "approval", "rule": "house/bannedName", "file": "src/Domain/Order.cs", "key": "System.Console", "description": "Kept the console write for the demo.", "reason": "The demo needs it", "reviewBy": "2027-01-31" }
          ]
        }
        """;

    /// <summary>Both kinds in the rule's one file: the known violations at lines 3 and 4, the approval at line 5.</summary>
    private static readonly string BothLists = KnownList.Replace("\"System.DateTime.UtcNow\" }", "\"System.DateTime.UtcNow\" },\n" +
        "    { \"kind\": \"approval\", \"rule\": \"house/bannedName\", \"file\": \"src/Domain/Order.cs\", \"key\": \"System.Console\", \"description\": \"Kept the console write for the demo.\", \"reason\": \"The demo needs it\", \"reviewBy\": \"2027-01-31\" }");

    [Fact(DisplayName = "Each known violation says whether it still matches a break, the fixed one too, before its file drops it")]
    public void Each_known_violation_says_whether_it_still_matches_a_break()
    {
        var run = Run(suppressions: KnownList);

        var entries = run.Result.KnownViolationEntries;
        entries.Select(x => (x.Violation.File, x.MatchesViolation)).ShouldBe([("src/Domain/Order.cs", (bool?)true), ("src/Domain/Gone.cs", (bool?)false)]);
        // The fixed one still leaves its file.
        run.Result.Suppressions["No Now__bannedno.json"].Select(x => x.File).ShouldBe(["src/Domain/Order.cs"]);

        var suppressed = Report(run).Suppressions.Where(x => x.Kind == DriftSuppressionKind.KnownViolation).ToList();
        suppressed.Select(x => x.MatchesViolation).ShouldBe([true, false]);
    }

    [Fact(DisplayName = "A known violation covers the subject its break would have, its code is that file and line, and it is recorded at its line of the file")]
    public void A_known_violation_covers_the_subject_its_break_would_have()
    {
        // The break as the run reports it with no file to hold it.
        var unlisted = Run();
        var broken = Report(unlisted).Findings.Single(x => x.Rule == "house/bannedName" && x.Subject.Line == 11);

        var listed = Run(suppressions: KnownList);
        var report = Report(listed);
        report.Findings.ShouldNotContain(x => x.Rule == "house/bannedName" && x.Subject.Line == 11);
        var entry = report.Suppressions.Single(x => x.Kind == DriftSuppressionKind.KnownViolation && x.MatchesViolation == true);
        entry.RuleId.ShouldBe("banned-now");
        entry.Covers.Kind.ShouldBe(DriftAnchorKind.File);
        Relative(listed, entry.Covers.FilePath).ShouldBe(Relative(unlisted, broken.Subject.FilePath));
        entry.Covers.Line.ShouldBe(broken.Subject.Line);
        entry.Code.Kind.ShouldBe(DriftAnchorKind.File);
        entry.Code.FilePath.ShouldBe(entry.Covers.FilePath);
        entry.Code.Line.ShouldBe(11);
        entry.CodeLine.ShouldBe("Placed = DateTime.Now;");
        entry.Message.ShouldBe(broken.Message);
        entry.RecordedIn.Kind.ShouldBe(DriftAnchorKind.File);
        entry.RecordedIn.FilePath.ShouldEndWith("/Suppressions/No Now__bannedno.json");
        entry.RecordedIn.Line.ShouldBe(3);

        // One nothing matched any more covers its file, and is recorded at its own line.
        var gone = report.Suppressions.Single(x => x.Kind == DriftSuppressionKind.KnownViolation && x.MatchesViolation == false);
        Relative(listed, gone.Covers.FilePath).ShouldBe("src/Domain/Gone.cs");
        gone.Code.ShouldBeNull();
        gone.RecordedIn.Line.ShouldBe(4);
    }

    [Fact(DisplayName = "No set-aside entry gives who or when, which the host fills from its Decision Log; each gives the reason and Review Date it records")]
    public void No_set_aside_entry_gives_who_or_when()
    {
        var report = Report(Run(suppressions: BothLists));

        report.Suppressions.ShouldAllBe(x => x.RecordedBy == null && x.RecordedAt == null);
        report.Suppressions.Where(x => x.Kind == DriftSuppressionKind.KnownViolation).ShouldAllBe(x => x.Reason == null && x.ReviewBy == null);

        var approval = report.Suppressions.Single(x => x.Kind == DriftSuppressionKind.Approval);
        approval.Reason.ShouldBe("The demo needs it");
        approval.ReviewBy.ShouldBe(new DateTimeOffset(2027, 1, 31, 0, 0, 0, TimeSpan.Zero));
        approval.RecordedIn.Line.ShouldBe(5);

        report.Suppressions.Single(x => x.Kind == DriftSuppressionKind.RuleException).Reason.ShouldBe("Being replaced");
    }

    [Fact(DisplayName = "A file's entries reach the engine as the host read them, and a rewrite goes back in the engine's order without lines")]
    public void A_files_entries_reach_the_engine_as_the_host_read_them()
    {
        var read = new Sdk.DriftSuppressionEntry(Sdk.DriftSuppressionKind.Approval, "guardrails/newPackages", "src/A.csproj", "MediatR")
        {
            Description = "Added MediatR.", Reason = "Team standard", ReviewBy = new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero), Line = 3
        };
        var known = new Sdk.DriftSuppressionEntry(Sdk.DriftSuppressionKind.KnownViolation, "optin/unmodelled.type", "src/B.cs", "B") { Member = "B", Line = 4 };

        var file = DriftEngineReport.SuppressionFiles([new Sdk.DriftSuppressionFile("Packages__packages.json", "Suppressions/Packages__packages.json", [read, known], null)])
            .ShouldHaveSingleItem();
        file.Entries.ShouldBe([
            new SuppressionEntry(SuppressionKind.Approval, "guardrails/newPackages", "src/A.csproj", "MediatR")
                { Description = "Added MediatR.", Reason = "Team standard", ReviewBy = read.ReviewBy, Line = 3 },
            new SuppressionEntry(SuppressionKind.KnownViolation, "optin/unmodelled.type", "src/B.cs", "B") { Member = "B", Line = 4 }
        ]);

        var saved = DriftEngineReport.SdkEntries(file.Entries.Reverse());
        saved.Select(x => (x.Kind, x.Key, x.Member, x.Line)).ShouldBe([
            (Sdk.DriftSuppressionKind.KnownViolation, "B", (string?)"B", (int?)null),
            (Sdk.DriftSuppressionKind.Approval, "MediatR", null, null)
        ]);
        saved[1].Reason.ShouldBe("Team standard");
        DriftEngineReport.SuppressionFiles([new Sdk.DriftSuppressionFile("Bad__badbadba.json", "Suppressions/Bad__badbadba.json", [], "it isn't JSON")])
            .Single().Error.ShouldBe("it isn't JSON");
    }

    [Fact(DisplayName = "Rule Exceptions and approvals are set aside with their rule, what they cover and what records them")]
    public void Rule_exceptions_and_approvals_are_set_aside_with_their_rule_what_they_cover_and_what_records_them()
    {
        var run = Run(suppressions: ApprovalList);
        var report = Report(run);

        var exception = report.Suppressions.Single(x => x.Kind == DriftSuppressionKind.RuleException);
        exception.RuleId.ShouldBe("banned-now");
        exception.Covers.Value.ShouldBe("LegacyClock, OldClock.Read");
        exception.RecordedIn.Kind.ShouldBe(DriftAnchorKind.Element);
        exception.RecordedIn.ModelElement.Id.ShouldBe("legacy-exception");

        var approval = report.Suppressions.Single(x => x.Kind == DriftSuppressionKind.Approval);
        approval.RuleId.ShouldBe("banned-now");
        Relative(run, approval.Covers.FilePath).ShouldBe("src/Domain/Order.cs");
        approval.Message.ShouldBe("Kept the console write for the demo.");
        approval.RecordedIn.FilePath.ShouldEndWith("/Suppressions/No Now__bannedno.json");
        approval.RecordedIn.Line.ShouldBe(3);
        // A run never removes an approval.
        run.Result.Suppressions.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Every rule is declared with its Theme and Reason, defined by its element, and a module rule with a Theme by its id")]
    public void Every_rule_is_declared_with_its_theme_and_reason_defined_by_its_element()
    {
        var run = Run(extraRules: """, { "id": "must-types", "type": "Must Be Modelled", "name": "Model the types", "stereotypes": { "Must Be Modelled": { "What": "Types" } } }""");
        var report = Report(run);

        var noNow = report.Rules.Single(x => x.Id == "banned-now");
        (noNow.Name, noNow.RuleType, noNow.Theme, noNow.Reason).ShouldBe(("No Now", "Banned Names", "Code hygiene", "Use TimeProvider"));
        noNow.DefinedBy.Kind.ShouldBe(DriftAnchorKind.Element);
        noNow.DefinedBy.ModelElement.Id.ShouldBe("banned-now");
        report.Rules.Single(x => x.Id == "domain-layer").Theme.ShouldBe("Boundaries");
        // The engine's own rule type asks that the code match the model.
        report.Rules.Single(x => x.Id == "must-types").Theme.ShouldBe("Model fidelity");

        var check = report.Rules.Single(x => x.Id == "house/todo");
        (check.Name, check.RuleType, check.Theme).ShouldBe(("house/todo", "house/todo", "Code hygiene"));
        check.DefinedBy.ShouldBeNull();
        report.Findings.Single(x => x.Rule == "house/todo").RuleId.ShouldBe("house/todo");
    }

    [Fact(DisplayName = "Each Layer is declared as an area of the code with its role, inside the Layer whose folder holds its own, with the Layers it may use")]
    public void Each_layer_is_declared_as_an_area_of_the_code()
    {
        var run = Run();
        var report = Report(run);

        report.Areas.Select(x => (x.Id, x.Name, x.Role, x.ParentId, Relative(run, x.Path))).ShouldBe(
            [("app-layer", "Application", "House Layer", (string?)null, ""), ("domain-layer", "Domain", "House Layer", "app-layer", "src/Domain")]);
        report.Areas.Single(x => x.Id == "app-layer").MayUse.ShouldBe(["domain-layer"]);
        report.Areas.Single(x => x.Id == "domain-layer").MayUse.ShouldBeEmpty();
        report.Rules.Single(x => x.Id == "domain-layer").AreaId.ShouldBe("domain-layer");
        report.Rules.Single(x => x.Id == "banned-now").AreaId.ShouldBeNull();
    }

    [Fact(DisplayName = "A break names the rule element that found it, its line of code, the Layers it runs from and to, and the entry that would accept it")]
    public void A_break_names_its_rule_its_line_of_code_and_its_layers()
    {
        var report = Report(Run());

        var now = report.Findings.Single(x => x.Rule == "house/bannedName" && x.Subject.Line == 11);
        now.RuleId.ShouldBe("banned-now");
        now.CodeLine.ShouldBe("Placed = DateTime.Now;");
        now.FromArea.ShouldBeNull();
        now.ToArea.ShouldBeNull();
        // The entry that would accept it reaches the Drift tab as an SDK entry, with the file it goes in.
        (now.AcceptWith.Kind, now.AcceptWith.Rule, now.AcceptWith.File, now.AcceptWith.Member, now.AcceptWith.Key)
            .ShouldBe((Intent.Engine.Drift.DriftSuppressionKind.KnownViolation, "house/bannedName", "src/Domain/Order.cs", "Order.Place", "System.DateTime.Now"));
        now.SuppressionFile.ShouldBe("No Now__bannedno.json");

        var crossing = report.Findings.Single(x => x.Rule == "house/layer");
        crossing.RuleId.ShouldBe("domain-layer");
        crossing.CodeLine.ShouldBe("Console.WriteLine(\"Placed\");");
        (crossing.FromArea, crossing.ToArea).ShouldBe(("domain-layer", "app-layer"));
    }

    [Fact(DisplayName = "Out rows' code is left out with its reason, and the stack and style are described")]
    public void Out_rows_code_is_left_out_with_its_reason_and_the_stack_and_style_are_described()
    {
        var run = Run();
        var report = Report(run);

        report.LeftOut.Select(x => (Relative(run, x.Path), x.Reason)).ShouldBe([("src/Generated/**", "Written by the code generator")]);
        report.Described.ShouldBe([("C#", "House style")]);
        report.Themes.ShouldBe(["Boundaries", "Code hygiene"]);
    }

    private sealed record Ran(RunResult Result, IReadOnlyDictionary<string, IReadOnlyList<IPackage>> Designers, string Root);

    private static Ran Run(string? suppressions = null, string extraRules = "")
    {
        var model = JsonNode.Parse("""
            {
              "designers": {
                "Codebase Structure": {
                  "packages": [{
                    "id": "root", "name": "Shop", "type": "Root Folder",
                    "stereotypes": { "Drift Scope": { "Entries": [
                      { "Glob": "src/**", "Scope": "In" },
                      { "Glob": "src/Generated/**", "Scope": "Out", "Reason": "Written by the code generator" }
                    ] } }
                  }]
                }
              }
            }
            """)!;
        model["designers"]!["Codebase Structure"]!["packages"]![0]!["elements"] = JsonNode.Parse($"[ {Rules}{extraRules} ]");
        var designers = FixtureModel.Build(model);

        var root = Directory.CreateTempSubdirectory("driftengine-atlas-").FullName;
        try
        {
            Write(root, "src/Domain/Order.cs", Order);
            Write(root, "src/Generated/Mapper.cs", "namespace Shop.Generated; public class Mapper { }");
            var packs = new[] { "intent.core" }.Select(Pack.Stock).OfType<Pack>().ToList();
            var extensions = StockExtensions.All.Where(x => !x.ClaimReaders.Any()).Append(new HouseExtension()).ToList();
            var result = DriftEngine.Run(new DriftInput(designers, root, packs, extensions)
            {
                Suppressions = suppressions is null ? [] : [SuppressionText.Read("No Now__bannedno.json", suppressions)]
            });
            return new Ran(result, designers, root);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>What <see cref="DriftEngineReport"/> tells the run's context of a run's result.</summary>
    private static RecordingContext Report(Ran run)
    {
        // An info finding goes to the Software Factory's log, which a test has none of.
        if (Logging.Log is null)
        {
            Logging.SetTracing(Substitute.For<ITracing>());
        }

        var context = new RecordingContext();
        var elements = DriftEngineReport.Elements(run.Designers);
        DriftEngineReport.Log(context, run.Result, elements, run.Root);
        DriftEngineReport.Declare(context, run.Result, elements, run.Root, Path.Combine(run.Root, "Suppressions"));
        return context;
    }

    /// <summary>A path the report gives, relative to the run's output folder with <c>/</c>.</summary>
    private static string Relative(Ran run, string path) => Path.GetRelativePath(run.Root, path).Replace('\\', '/') is var relative && relative == "." ? "" : relative;

    private static void Write(string root, string path, string content)
    {
        var file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }

    /// <summary>Everything a reporter tells the run's context, as it told it.</summary>
    private sealed class RecordingContext : IDriftContext, IDriftArea
    {
        public List<DriftFinding> Findings { get; } = [];
        public List<DriftRule> Rules { get; } = [];
        public List<DriftCodeArea> Areas { get; } = [];
        public List<DriftSuppression> Suppressions { get; } = [];
        public List<(string Path, string? Reason)> LeftOut { get; } = [];
        public List<(string? Stack, string? Style)> Described { get; } = [];
        public List<string> Themes { get; } = [];

        public IApplication Application => null!;

        public IDriftArea Area(string name, params DriftCategory[] checks) => this;

        public void Log(DriftFinding finding) => Findings.Add(finding);

        public void DeclareRule(DriftRule rule) => Rules.Add(rule);

        public void DeclareCodeArea(DriftCodeArea area) => Areas.Add(area);

        void IDriftContext.Suppress(DriftSuppression suppression) => Suppressions.Add(suppression);

        public IReadOnlyList<Sdk.DriftSuppressionFile> GetSuppressionFiles() => [];

        public void SaveSuppressionFile(string name, IReadOnlyList<Sdk.DriftSuppressionEntry> entries)
        {
        }

        public void LeaveOut(string path, string? reason = null) => LeftOut.Add((path, reason));

        public void Describe(string? stack, string? style) => Described.Add((stack, style));

        public void ThemeOrder(params string[] themes) => Themes.AddRange(themes);
    }

    private sealed class HouseExtension : IDriftExtension
    {
        public string Id => "house";

        public IEnumerable<IPolicyRule> PolicyRules => [new BannedNames(), new HouseLayer()];

        public IEnumerable<IDriftRule> Rules => [new TodoCheck()];

        public IEnumerable<string> ThemeOrder => ["Boundaries", "Code hygiene"];

        public string? ArchitectureStyle(IReadOnlySet<string> ruleTypes) => ruleTypes.Contains("House Layer") ? "House style" : null;
    }

    /// <summary>Every name the code refers to that may stand for a banned one.</summary>
    private sealed class BannedNames : IPolicyRule
    {
        public string Id => "house/bannedName";

        public string RuleType => "Banned Names";

        public string? Theme => "Code hygiene";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var names = rule.Lines("Names");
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

    /// <summary>
    /// A Layer whose code may not write to the console: each use is a crossing into the Layer its Breaks To names. Its May Use
    /// lists the Layers it may use, by id.
    /// </summary>
    private sealed class HouseLayer : IPolicyRule
    {
        public string Id => "house/layer";

        public string RuleType => "House Layer";

        public string? Theme => "Boundaries";

        public bool IsLayer => true;

        public IEnumerable<string> MayUse(PolicyRuleElement rule) => rule.Lines("May Use");

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            if (rule.Setting("Breaks To") is not { } to)
            {
                yield break;
            }

            foreach (var file in context.Code.Files.Where(x => rule.Files.Contains(x.Path)))
            {
                foreach (var reference in file.References.Where(x => context.Code.QualifiedNames(file, x).Any(q => q.StartsWith("System.Console", StringComparison.Ordinal))))
                {
                    yield return new RuleViolation(reference.At, "System.Console", $"`{reference.Text}` uses the {to} Layer.") { FromLayer = rule.Id, ToLayer = to };
                }
            }
        }
    }

    /// <summary>A module's own rule with a Theme: it finds the console write.</summary>
    private sealed class TodoCheck : IDriftRule
    {
        public string Id => "house/todo";

        public string? Theme => "Code hygiene";

        public IEnumerable<Finding> Check(RuleContext context) =>
            [new Finding(Id, "House", "Code", "error", "The console write is left over.", new Anchor(File: "src/Domain/Order.cs", Line: 12))];
    }
}
