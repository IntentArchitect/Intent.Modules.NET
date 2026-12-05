using Intent.Modules.DriftEngine.Guardrails.Tests.Harness;
using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// New Packages: a package a project takes on since the default branch needs approval, and so does a major upgrade when the
/// rule asks; an allowlist instead reports any package not on it, with no git needed.
/// </summary>
public class NewPackagesTests
{
    private const string Rule = "guardrails/newPackages";

    private const string Versions = """
        <Project>
          <ItemGroup>
            <PackageVersion Include="MediatR" Version="12.2.0" />
            <PackageVersion Include="Serilog" Version="4.0.0" />
            <PackageVersion Include="Polly" Version="8.4.0" />
          </ItemGroup>
        </Project>
        """;

    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="MediatR" />
          </ItemGroup>
        </Project>
        """;

    [Fact]
    public void A_package_added_since_the_default_branch_needs_approval()
    {
        using var repository = new GitRepository(("Directory.Packages.props", Versions), ("src/Domain/Shop.Domain.csproj", Project));
        repository.Write("src/Domain/Shop.Domain.csproj", Project.Replace("<PackageReference Include=\"MediatR\" />", "<PackageReference Include=\"MediatR\" />\n    <PackageReference Include=\"Serilog\" />"));
        var finding = repository.Run(OnDomain(new() { ["Reason"] = "A person checks every package" })).Of(Rule).ShouldHaveSingleItem();
        finding.Subject.File.ShouldBe("src/Domain/Shop.Domain.csproj");
        finding.Subject.Line.ShouldBe(4);
        finding.Message.ShouldStartWith(
            "`src/Domain/Shop.Domain.csproj` adds the package `Serilog` 4.0.0 since `origin/main`, and a new package needs a person's approval: remove it, or have it approved. Rule: `Packages` on `src/Domain` (A person checks every package).");
        finding.Message.ShouldContain("\"key\": \"Serilog\"");
    }

    [Fact]
    public void A_major_upgrade_needs_approval_only_when_the_rule_asks()
    {
        using var repository = new GitRepository(("Directory.Packages.props", Versions), ("src/Domain/Shop.Domain.csproj", Project));
        repository.Write("Directory.Packages.props", Versions.Replace("12.2.0", "13.0.1"));
        repository.Run(OnDomain(new())).Of(Rule).ShouldBeEmpty();
        var finding = repository.Run(OnDomain(new() { ["Major Upgrades"] = "true" })).Of(Rule).ShouldHaveSingleItem();
        finding.Message.ShouldStartWith(
            "`src/Domain/Shop.Domain.csproj` upgrades the package `MediatR` from 12.2.0 to 13.0.1 since `origin/main`, a new major version, which needs a person's approval: keep version 12, or have the upgrade approved.");

        // A minor upgrade needs nothing.
        repository.Write("Directory.Packages.props", Versions.Replace("12.2.0", "12.4.0"));
        repository.Run(OnDomain(new() { ["Major Upgrades"] = "true" })).Of(Rule).ShouldBeEmpty();
    }

    [Fact]
    public void An_approved_package_is_a_known_violation_and_needs_nothing_more()
    {
        using var repository = new GitRepository(("Directory.Packages.props", Versions), ("src/Domain/Shop.Domain.csproj", Project));
        repository.Write("src/Domain/Shop.Domain.csproj", Project.Replace("<PackageReference Include=\"MediatR\" />", "<PackageReference Include=\"MediatR\" />\n    <PackageReference Include=\"Serilog\" />"));
        var result = Common.DriftEngine.DriftEngine.Run(Input(repository.Root, OnDomain(new()), new Dictionary<string, string>
        {
            ["Packages__packages.json"] = """
                { "violations": [ { "rule": "guardrails/newPackages", "file": "src/Domain/Shop.Domain.csproj", "member": "", "key": "Serilog" } ] }
                """
        }));
        result.Of(Rule).ShouldBeEmpty();
    }

    [Fact]
    public void An_allowlist_reports_any_package_not_on_it_with_no_git()
    {
        var result = Run(OnDomain(new() { ["Mode"] = "Allowlist", ["Allowed"] = "Microsoft.Extensions.*\nMediatR" }),
            ("Directory.Packages.props", Versions),
            ("src/Domain/Shop.Domain.csproj", Project.Replace("<PackageReference Include=\"MediatR\" />", "<PackageReference Include=\"MediatR\" />\n    <PackageReference Include=\"Polly\" />")));
        result.Of(Rule).Select(x => x.Message).ShouldHaveSingleItem().ShouldStartWith(
            "`src/Domain/Shop.Domain.csproj` references the package `Polly`, which isn't on the rule's allowlist: use an allowed package, or have this one added to the list.");
        result.Findings.ShouldNotContain(x => x.Rule == "scope/changeRulesNotRun");
    }

    [Fact]
    public void Needing_approval_with_no_git_it_doesnt_run()
    {
        var result = Run(OnDomain(new()), ("src/Domain/Shop.Domain.csproj", Project));
        result.Of(Rule).ShouldBeEmpty();
        result.Findings.Single(x => x.Rule == "scope/changeRulesNotRun").Message.ShouldStartWith("Change rules not run: no git repository.");
    }

    private static string OnDomain(Dictionary<string, string> settings) =>
        Folder("src/Domain", GuardrailsRun.Rule("packages", "New Packages", "Packages", settings));

    private static Common.DriftEngine.DriftInput Input(string root, string elements, IReadOnlyDictionary<string, string> known)
    {
        var model = System.Text.Json.Nodes.JsonNode.Parse("""
            { "designers": { "Codebase Structure": { "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
              "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }] } } }
            """)!;
        model["designers"]!["Codebase Structure"]!["packages"]![0]!["elements"] = System.Text.Json.Nodes.JsonNode.Parse($"[ {elements} ]");
        var packs = new[] { "intent.core" }.Select(Common.DriftEngine.Packs.Pack.Stock).OfType<Common.DriftEngine.Packs.Pack>().ToList();
        var extensions = Common.DriftEngine.Stacks.StockExtensions.All.Where(x => !x.ClaimReaders.Any()).Append(new FactoryExtensions.GuardrailsDriftExtension()).ToList();
        return new Common.DriftEngine.DriftInput(Common.DriftEngine.Tests.Harness.FixtureModel.Build(model), root, packs, extensions) { KnownViolations = known };
    }
}
