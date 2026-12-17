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
            "`src/Domain/Shop.Domain.csproj` adds the package `Serilog` 4.0.0 since `origin/main`, and a new package needs a person to accept it: ask the user, or remove it. Rule: `Packages` on `src/Domain` (A person checks every package).");
        // Accepting it is the user's approval, never a known violation; the host's Decision Log records who and when.
        // The approval says what the person did, as a decision log reads, with no branch: the base only says how the run found it.
        // Its description quotes code, so the line is one code span fenced by two backticks, which the description's own don't end.
        finding.Message.ShouldContain(
            "Only when the user accepts it, add `` { \"kind\": \"approval\", \"rule\": \"guardrails/newPackages\", \"file\": \"src/Domain/Shop.Domain.csproj\", \"key\": \"Serilog\", " +
            "\"description\": \"Added the NuGet package `Serilog` 4.0.0 to `src/Domain/Shop.Domain.csproj`.\" } `` to `Suppressions/Packages__packages.json`.");
        finding.Message.ShouldNotContain("known violation");
    }

    [Fact]
    public void A_major_upgrade_needs_approval_only_when_the_rule_asks()
    {
        using var repository = new GitRepository(("Directory.Packages.props", Versions), ("src/Domain/Shop.Domain.csproj", Project));
        repository.Write("Directory.Packages.props", Versions.Replace("12.2.0", "13.0.1"));
        repository.Run(OnDomain(new())).Of(Rule).ShouldBeEmpty();
        var finding = repository.Run(OnDomain(new() { ["Major Upgrades"] = "true" })).Of(Rule).ShouldHaveSingleItem();
        finding.Message.ShouldStartWith(
            "`src/Domain/Shop.Domain.csproj` upgrades the package `MediatR` from 12.2.0 to 13.0.1 since `origin/main`, a new major version, which needs a person to accept it: ask the user, or keep version 12.");

        // A minor upgrade needs nothing.
        repository.Write("Directory.Packages.props", Versions.Replace("12.2.0", "12.4.0"));
        repository.Run(OnDomain(new() { ["Major Upgrades"] = "true" })).Of(Rule).ShouldBeEmpty();
    }

    [Fact]
    public void A_package_the_user_accepted_is_an_approval_the_run_never_removes()
    {
        using var repository = new GitRepository(("Directory.Packages.props", Versions), ("src/Domain/Shop.Domain.csproj", Project));
        repository.Write("src/Domain/Shop.Domain.csproj", Project.Replace("<PackageReference Include=\"MediatR\" />", "<PackageReference Include=\"MediatR\" />\n    <PackageReference Include=\"Serilog\" />\n    <PackageReference Include=\"Polly\" />"));
        var approvals = new Dictionary<string, string>
        {
            ["Packages__packages.json"] = """
                { "suppressions": [ { "kind": "approval", "rule": "guardrails/newPackages", "file": "src/Domain/Shop.Domain.csproj", "key": "Serilog", "description": "Added the NuGet package `Serilog` 4.0.0 to `src/Domain/Shop.Domain.csproj`." } ] }
                """
        };
        var result = Common.DriftEngine.DriftEngine.Run(Input(repository.Root, OnDomain(new()), approvals));
        result.Of(Rule).Select(x => x.Message).ShouldHaveSingleItem().ShouldStartWith("`src/Domain/Shop.Domain.csproj` adds the package `Polly` 8.4.0");
        result.Approvals.ShouldHaveSingleItem().Accepts.ShouldBeTrue();

        // The approval stays: once the package is on the default branch nothing finds it, and the run still changes nothing.
        repository.Git("add", ".");
        repository.Git("commit", "-q", "-m", "packages");
        repository.Git("update-ref", "refs/remotes/origin/main", "HEAD");
        var merged = Common.DriftEngine.DriftEngine.Run(Input(repository.Root, OnDomain(new()), approvals));
        merged.Of(Rule).ShouldBeEmpty();
        merged.Approvals.ShouldHaveSingleItem().Accepts.ShouldBeFalse();
        merged.Suppressions.ShouldBeEmpty();
    }

    [Fact]
    public void A_package_not_on_the_allowlist_the_user_accepted_isnt_reported()
    {
        var result = Run(OnDomain(new() { ["Mode"] = "Allowlist", ["Allowed"] = "MediatR" }),
            ("src/Domain/Shop.Domain.csproj", Project.Replace("<PackageReference Include=\"MediatR\" />", "<PackageReference Include=\"MediatR\" />\n    <PackageReference Include=\"Polly\" Version=\"8.4.0\" />")));
        var line = result.Of(Rule).ShouldHaveSingleItem().Message;
        line.ShouldContain("use an allowed package, or ask the user whether to add this one to the list or accept it here.");
        line.ShouldContain("Only when the user accepts it, add `` { \"kind\": \"approval\", \"rule\": \"guardrails/newPackages\", \"file\": \"src/Domain/Shop.Domain.csproj\", \"key\": \"Polly\"");
    }

    [Fact]
    public void An_allowlist_reports_any_package_not_on_it_with_no_git()
    {
        var result = Run(OnDomain(new() { ["Mode"] = "Allowlist", ["Allowed"] = "Microsoft.Extensions.*\nMediatR" }),
            ("Directory.Packages.props", Versions),
            ("src/Domain/Shop.Domain.csproj", Project.Replace("<PackageReference Include=\"MediatR\" />", "<PackageReference Include=\"MediatR\" />\n    <PackageReference Include=\"Polly\" />")));
        result.Of(Rule).Select(x => x.Message).ShouldHaveSingleItem().ShouldStartWith(
            "`src/Domain/Shop.Domain.csproj` references the package `Polly`, which isn't on the rule's allowlist: use an allowed package, or ask the user whether to add this one to the list or accept it here.");
        result.Findings.ShouldNotContain(x => x.Rule == "scope/changeRulesNotRun");
    }

    [Fact]
    public void On_the_Root_Folder_it_covers_every_project_of_every_ecosystem_but_not_what_git_ignores()
    {
        const string Pom = """
            <project xmlns="http://maven.apache.org/POM/4.0.0">
              <groupId>com.shop</groupId><artifactId>orders</artifactId><version>1.0.0</version>
              <dependencies>
                <dependency><groupId>org.slf4j</groupId><artifactId>slf4j-api</artifactId><version>2.0.12</version></dependency>
              </dependencies>
            </project>
            """;
        const string Csproj = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <ItemGroup>\n    <PackageReference Include=\"MediatR\" Version=\"12.2.0\" />\n  </ItemGroup>\n</Project>\n";
        using var repository = new GitRepository(
            (".gitignore", "dist/\n"),
            ("src/Api/Shop.Api.csproj", Csproj),
            ("src/web/package.json", "{\n  \"dependencies\": {\n    \"@angular/core\": \"^17.3.0\"\n  }\n}\n"),
            ("src/orders/pom.xml", Pom),
            ("src/billing/build.gradle", "dependencies {\n    implementation 'org.apache.commons:commons-lang3:3.14.0'\n}\n"),
            ("src/reports/requirements.txt", "pandas==2.2.1\n"));
        repository.Write("src/Api/Shop.Api.csproj", Csproj.Replace("<PackageReference Include=\"MediatR\" Version=\"12.2.0\" />", "<PackageReference Include=\"MediatR\" Version=\"12.2.0\" />\n    <PackageReference Include=\"Serilog\" Version=\"4.0.0\" />"));
        repository.Write("src/web/package.json", "{\n  \"dependencies\": {\n    \"@angular/core\": \"^17.3.0\",\n    \"lodash\": \"^4.17.21\"\n  }\n}\n");
        repository.Write("src/orders/pom.xml", Pom.Replace("</dependencies>", "  <dependency><groupId>com.fasterxml.jackson.core</groupId><artifactId>jackson-databind</artifactId><version>2.17.0</version></dependency>\n  </dependencies>"));
        repository.Write("src/billing/build.gradle", "dependencies {\n    implementation 'org.apache.commons:commons-lang3:3.14.0'\n    implementation 'com.google.guava:guava:33.1.0-jre'\n}\n");
        repository.Write("src/reports/requirements.txt", "pandas==2.2.1\nrequests==2.31.0\n");
        // An Angular library's build output, which git ignores, copies its package.json: no project's own.
        repository.Write("src/web/dist/ui/package.json", "{ \"dependencies\": { \"left-pad\": \"1.3.0\" } }");

        var findings = repository.Run(GuardrailsRun.Rule("packages", "New Packages", "Packages", new Dictionary<string, string>())).Of(Rule);
        findings.Select(x => (x.Subject.File, x.Subject.Line)).ShouldBe(
        [
            ("src/Api/Shop.Api.csproj", 4),
            ("src/billing/build.gradle", 3),
            ("src/orders/pom.xml", 5),
            ("src/reports/requirements.txt", 2),
            ("src/web/package.json", 4)
        ]);
        findings.Select(x => x.Message).ToList().ShouldSatisfyAllConditions(
            x => x[0].ShouldStartWith("`src/Api/Shop.Api.csproj` adds the package `Serilog` 4.0.0"),
            x => x[1].ShouldStartWith("`src/billing/build.gradle` adds the package `com.google.guava:guava` 33.1.0-jre"),
            x => x[2].ShouldStartWith("`src/orders/pom.xml` adds the package `com.fasterxml.jackson.core:jackson-databind` 2.17.0"),
            x => x[3].ShouldStartWith("`src/reports/requirements.txt` adds the package `requests` ==2.31.0"),
            x => x[4].ShouldStartWith("`src/web/package.json` adds the package `lodash` ^4.17.21"));
    }

    [Fact]
    public void A_renamed_package_file_is_compared_with_its_old_path()
    {
        using var repository = new GitRepository(("src/Domain/Shop.Domain.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <ItemGroup>\n    <PackageReference Include=\"MediatR\" Version=\"12.2.0\" />\n  </ItemGroup>\n</Project>\n"));
        repository.Git("mv", "src/Domain/Shop.Domain.csproj", "src/Domain/Shop.Core.csproj");
        repository.Run(GuardrailsRun.Rule("packages", "New Packages", "Packages", new Dictionary<string, string>())).Of(Rule).ShouldBeEmpty();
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
        return new Common.DriftEngine.DriftInput(Common.DriftEngine.Tests.Harness.FixtureModel.Build(model), root, packs, extensions)
        {
            Suppressions = Common.DriftEngine.Tests.Harness.SuppressionText.Files(known)
        };
    }
}
