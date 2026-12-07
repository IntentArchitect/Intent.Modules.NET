using Intent.Modules.DriftEngine.Guardrails.Tests.Harness;
using static Intent.Modules.DriftEngine.Guardrails.Tests.Harness.GuardrailsRun;

namespace Intent.Modules.DriftEngine.Guardrails.Tests;

/// <summary>
/// Protected Files: the files a rule covers may change since the default branch only as its Protection allows, whatever the
/// Drift Scope says of them.
/// </summary>
public class ProtectedFilesTests
{
    private const string Rule = "guardrails/protectedFiles";

    private static GitRepository Repository() => new(
        ("src/Infrastructure/Migrations/20240101_Initial.cs", "class Initial { }"),
        ("src/Infrastructure/Migrations/20240201_Orders.cs", "class Orders { }"),
        ("src/Infrastructure/Migrations/ContextModelSnapshot.cs", "class Snapshot { }"),
        ("tools/ci.yml", "steps: []"));

    [Fact]
    public void Existing_files_frozen_lets_new_files_in_and_reports_an_edit_or_a_deletion()
    {
        using var repository = Repository();
        repository.Write("src/Infrastructure/Migrations/20240101_Initial.cs", "class Initial { int Changed; }");
        repository.Delete("src/Infrastructure/Migrations/20240201_Orders.cs");
        repository.Write("src/Infrastructure/Migrations/20240301_Comments.cs", "class Comments { }");
        repository.Write("src/Infrastructure/Migrations/ContextModelSnapshot.cs", "class Snapshot { int Comments; }");
        var findings = repository.Run(Migrations(ProtectedFiles("Existing files frozen", "**\\n!*ModelSnapshot.cs"))).Of(Rule);
        findings.Select(x => x.Subject.File).ShouldBe(["src/Infrastructure/Migrations/20240101_Initial.cs", "src/Infrastructure/Migrations/20240201_Orders.cs"]);
        findings[0].Message.ShouldStartWith(
            "`src/Infrastructure/Migrations/20240101_Initial.cs` existed at `origin/main` and is frozen, but it was modified: revert it, and make the change in a new file instead. Rule: `Applied migrations` on `src/Infrastructure/Migrations` (An applied migration is never edited).");
        findings[1].Message.ShouldStartWith("`src/Infrastructure/Migrations/20240201_Orders.cs` existed at `origin/main` and is frozen, but it was deleted: restore it.");
    }

    [Fact]
    public void Unchanged_reports_any_change_even_to_a_file_out_of_the_Drift_Scope()
    {
        using var repository = Repository();
        repository.Write("tools/ci.yml", "steps: [build]");
        repository.Write("tools/release.yml", "steps: []");
        var findings = repository.Run(GuardrailsRun.Rule("ci", "Protected Files", "CI", new Dictionary<string, string> { ["Protection"] = "Unchanged", ["Filter"] = "tools/**" })).Of(Rule);
        findings.Select(x => x.Message[..x.Message.IndexOf(" Rule:", StringComparison.Ordinal)]).ShouldBe(
        [
            "`tools/ci.yml` is protected and must stay as it is at `origin/main`, but it was modified: revert the change.",
            "`tools/release.yml` was added since `origin/main`, and the files here are protected and must stay as they are: remove it."
        ]);
        // Accepting a change is a decision, which reads as a decision log's entry of what the person did, with no branch.
        findings[0].Message.ShouldContain("\"description\": \"Changed the protected file `tools/ci.yml`.\"");
        findings[1].Message.ShouldContain("\"description\": \"Added `tools/release.yml` where files are protected.\"");
    }

    [Fact]
    public void No_delete_reports_only_a_deletion_or_a_move_out_of_the_folder()
    {
        using var repository = Repository();
        repository.Write("src/Infrastructure/Migrations/20240101_Initial.cs", "class Initial { int Changed; }");
        repository.Git("mv", "src/Infrastructure/Migrations/20240201_Orders.cs", "src/Infrastructure/Orders.cs");
        var finding = repository.Run(Migrations(ProtectedFiles("No delete", null))).Of(Rule).ShouldHaveSingleItem();
        // Reported where the protected file was, as that is inside the rule's folder.
        finding.Subject.File.ShouldBe("src/Infrastructure/Migrations/20240201_Orders.cs");
        finding.Message.ShouldStartWith(
            "`src/Infrastructure/Migrations/20240201_Orders.cs` was moved out to `src/Infrastructure/Orders.cs` since `origin/main`, and files here may not be deleted: move it back.");
    }

    [Fact]
    public void With_no_changes_since_the_default_branch_it_reports_nothing()
    {
        using var repository = Repository();
        var result = repository.Run(Migrations(ProtectedFiles("Unchanged", null)));
        result.Of(Rule).ShouldBeEmpty();
        result.Findings.ShouldNotContain(x => x.Rule == "scope/changeRulesNotRun" || x.Rule == "config/ruleInvalid");
    }

    private static string ProtectedFiles(string protection, string? filter)
    {
        var settings = new Dictionary<string, string> { ["Protection"] = protection, ["Reason"] = "An applied migration is never edited" };
        if (filter is not null)
        {
            settings["Filter"] = filter.Replace("\\n", "\n");
        }

        return GuardrailsRun.Rule("migrations", "Protected Files", "Applied migrations", settings);
    }

    private static string Migrations(string rule) => Folder("src/Infrastructure/Migrations", rule);
}
