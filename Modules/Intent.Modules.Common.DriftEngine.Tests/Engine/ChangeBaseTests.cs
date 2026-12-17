using System.Diagnostics;
using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Stacks.CSharp;
using Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>
/// The base change rules compare against (guardrails plan, decision 7): the merge-base of HEAD and <c>origin/HEAD</c>, against
/// the workspace with its uncommitted and untracked changes. Without git, <c>origin/HEAD</c> or a merge-base there is none,
/// and a rule that needs it doesn't run: one log line, no finding, its exceptions not stale and its known violations kept.
/// </summary>
public class ChangeBaseTests
{
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="MediatR" />
          </ItemGroup>
        </Project>
        """;

    private const string CentralVersions = """
        <Project>
          <ItemGroup>
            <PackageVersion Include="MediatR" Version="12.2.0" />
            <PackageVersion Include="Serilog" Version="4.0.0" />
          </ItemGroup>
        </Project>
        """;

    [Fact]
    public void The_base_is_the_merge_base_with_origin_HEAD_against_the_workspace_uncommitted_and_untracked_included()
    {
        using var repository = Repository();
        // Committed on the branch, staged, unstaged and untracked: every change since the base counts.
        repository.Write("src/App/Committed.cs", "class Committed { }");
        repository.Git("add", ".");
        repository.Git("commit", "-m", "branch work");
        repository.Write("src/App/Staged.cs", "class Staged { }");
        repository.Git("add", "src/App/Staged.cs");
        repository.Write("src/App/Order.cs", "class Order { int Id; }");
        repository.Git("rm", "-q", "src/App/Gone.cs");
        repository.Git("mv", "src/App/Old.cs", "src/App/Renamed.cs");
        repository.Write("src/App/Untracked.cs", "class Untracked { }");

        var (found, missing) = Find(repository.Root);
        missing.ShouldBeNull();
        using var changeBase = found.ShouldNotBeNull();
        changeBase.Ref.ShouldBe("origin/main");
        changeBase.Changes.ShouldBe(
        [
            new FileChange("src/App/Committed.cs", "added"),
            new FileChange("src/App/Gone.cs", "deleted"),
            new FileChange("src/App/Order.cs", "modified"),
            new FileChange("src/App/Renamed.cs", "renamed", "src/App/Old.cs"),
            new FileChange("src/App/Staged.cs", "added"),
            new FileChange("src/App/Untracked.cs", "added")
        ]);
        changeBase.Text("src/App/Order.cs").ShouldBe("class Order { }");
        changeBase.Text("src/App/Untracked.cs").ShouldBeNull();
    }

    [Fact]
    public void Files_at_the_base_are_read_by_the_languages_central_package_versions_included()
    {
        using var repository = Repository();
        repository.Write("Directory.Packages.props", CentralVersions.Replace("12.2.0", "13.0.0"));
        repository.Write("src/App/App.csproj", Project.Replace("<PackageReference Include=\"MediatR\" />", "<PackageReference Include=\"MediatR\" />\n    <PackageReference Include=\"Serilog\" />"));

        var (found, _) = Find(repository.Root);
        using var changeBase = found.ShouldNotBeNull();
        var then = changeBase.Read(["src/App/App.csproj"]).Dependencies["src/App/App.csproj"];
        then.Select(x => (x.Name, x.Version)).ShouldBe([("MediatR", "12.2.0")]);
        var now = Read(repository.Root, ["src/App/App.csproj"]).Dependencies["src/App/App.csproj"];
        now.Select(x => (x.Name, x.Version)).ShouldBe([("MediatR", "13.0.0"), ("Serilog", "4.0.0")]);
    }

    [Fact]
    public void An_output_folder_added_since_the_base_held_no_files_there()
    {
        using var repository = Repository();
        // An application added on the branch: its output folder doesn't exist at the base.
        repository.Write("apps/Shop/src/App/App.csproj", Project);
        repository.Write("apps/Shop/src/App/Order.cs", "class Order { }");

        var (found, missing) = Find(Path.Combine(repository.Root, "apps", "Shop"));
        missing.ShouldBeNull();
        using var changeBase = found.ShouldNotBeNull();
        changeBase.Changes.ShouldBe(
        [
            new FileChange("src/App/App.csproj", "added"),
            new FileChange("src/App/Order.cs", "added")
        ]);
        changeBase.Text("src/App/Order.cs").ShouldBeNull();
        changeBase.Read(["src/App/App.csproj"]).Dependencies.ShouldBeEmpty();
    }

    [Fact]
    public void Without_origin_HEAD_there_is_no_base()
    {
        using var repository = Repository(remote: false);
        var (found, missing) = Find(repository.Root);
        found.ShouldBeNull();
        missing.ShouldBe("the repository has no `origin/HEAD` to name its default branch (`git remote set-head origin --auto` sets it)");
    }

    [Fact]
    public void Without_git_a_change_rule_doesnt_run_and_says_so_once_in_the_log()
    {
        var root = Directory.CreateTempSubdirectory("driftengine-nogit-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(root, "Order.cs"), "class Order { }");
            var result = Run(root, new Dictionary<string, string>
            {
                ["Changed__changedf.json"] = """
                    {
                      "suppressions": [
                        { "kind": "knownViolation", "rule": "house/changed", "file": "Order.cs", "key": "modified Order.cs" }
                      ]
                    }
                    """
            });
            result.Findings.ShouldNotContain(x => x.Rule == "house/changed");
            result.Findings.ShouldNotContain(x => x.Rule == "optin/staleException");
            var skipped = result.Findings.Single(x => x.Rule == "scope/changeRulesNotRun");
            skipped.Severity.ShouldBe("info");
            skipped.Message.ShouldBe("Change rules not run: no git repository. The `Changed` rule compares the code with the default branch, so it said nothing.");
            // The rule said nothing, so its list isn't shrunk.
            result.Suppressions.ShouldBeEmpty();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void With_a_base_a_change_rule_reports_the_files_changed_since_it_whatever_the_scope_says()
    {
        using var repository = Repository();
        repository.Write("src/App/Order.cs", "class Order { int Id; }");
        repository.Write("tools/Generated.cs", "class Generated { }");
        var result = Run(repository.Root, new Dictionary<string, string>());
        // tools/ is out of the Drift Scope, but a rule about files looks at it.
        result.Findings.Where(x => x.Rule == "house/changed").Select(x => x.Subject.File).ShouldBe(["src/App/Order.cs", "tools/Generated.cs"], ignoreOrder: true);
        result.Findings.ShouldNotContain(x => x.Rule == "scope/changeRulesNotRun");
    }

    private static (ChangeBase? Base, string? Missing) Find(string root) => ChangeBase.Find(root, Read, TestContext.Current.CancellationToken);

    private static CodeGraph Read(string root, IReadOnlyList<string> paths)
    {
        var graph = new CodeGraph();
        new CSharpExtension().Languages.Single().Read(root, paths, graph, TestContext.Current.CancellationToken);
        var packages = new NuGetPackages();
        packages.Read(root, paths.Where(packages.Reads).ToList(), graph);
        return graph;
    }

    /// <summary>A Changed rule on the Root Folder, with an exception that matches nothing, over the folder's code.</summary>
    private static RunResult Run(string root, IReadOnlyDictionary<string, string> known)
    {
        var model = JsonNode.Parse("""
            {
              "designers": {
                "Codebase Structure": {
                  "packages": [{
                    "id": "root", "name": "Shop", "type": "Root Folder",
                    "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" }, { "Glob": "*.cs", "Scope": "In" } ] } },
                    "elements": [
                      { "id": "changed-files", "type": "Changed", "name": "Changed", "stereotypes": { "Changed": {} }, "children": [
                        { "id": "nothing", "type": "Rule Exception", "name": "Exception", "stereotypes": { "Rule Exception": { "Match": "Nothing.cs", "Reason": "None" } } } ] }
                    ]
                  }]
                }
              }
            }
            """)!;
        var packs = new[] { "intent.core" }.Select(Pack.Stock).OfType<Pack>().ToList();
        var extensions = StockExtensions.All.Where(x => !x.ClaimReaders.Any()).Append(new ChangedExtension()).ToList();
        return DriftEngine.Run(new DriftInput(FixtureModel.Build(model), root, packs, extensions) { Suppressions = SuppressionText.Files(known) });
    }

    private sealed class ChangedExtension : IDriftExtension
    {
        public string Id => "house";

        public IEnumerable<IPolicyRule> PolicyRules => [new Changed()];
    }

    /// <summary>Every file changed since the base that its element covers.</summary>
    private sealed class Changed : IPolicyRule
    {
        public string Id => "house/changed";

        public string RuleType => "Changed";

        public bool IsFileRule => true;

        public bool NeedsBase(PolicyRuleElement rule) => true;

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule) =>
            context.Base!.Changes.Where(x => rule.Covers(x.Path))
                .Select(x => new RuleViolation(new Span(x.Path, 1), $"{x.Kind} {x.Path}", $"`{x.Path}` was {x.Kind}."));
    }

    /// <summary>
    /// A git repository in a temporary folder whose first commit is <c>origin/main</c>, as a clone's default branch is, with
    /// <c>origin/HEAD</c> naming it unless <paramref name="remote"/> is false.
    /// </summary>
    private static TempRepository Repository(bool remote = true)
    {
        var repository = new TempRepository(Directory.CreateTempSubdirectory("driftengine-git-").FullName);
        repository.Git("init", "-q", "-b", "main");
        repository.Git("config", "user.email", "test@example.com");
        repository.Git("config", "user.name", "Test");
        repository.Git("config", "core.autocrlf", "false");
        repository.Write("Directory.Packages.props", CentralVersions);
        repository.Write("src/App/App.csproj", Project);
        repository.Write("src/App/Order.cs", "class Order { }");
        repository.Write("src/App/Gone.cs", "class Gone { }");
        repository.Write("src/App/Old.cs", "class Old { }");
        repository.Git("add", ".");
        repository.Git("commit", "-q", "-m", "base");
        if (remote)
        {
            repository.Git("update-ref", "refs/remotes/origin/main", "HEAD");
            repository.Git("symbolic-ref", "refs/remotes/origin/HEAD", "refs/remotes/origin/main");
        }

        return repository;
    }

    private sealed class TempRepository(string root) : IDisposable
    {
        public string Root { get; } = root;

        public void Write(string path, string text)
        {
            var file = Path.Combine(Root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }

        public void Git(params string[] arguments)
        {
            var start = new ProcessStartInfo("git") { WorkingDirectory = Root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start)!;
            var error = process.StandardError.ReadToEnd();
            process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            process.ExitCode.ShouldBe(0, $"git {string.Join(" ", arguments)}: {error}");
        }

        public void Dispose()
        {
            // git marks its objects read-only, which Directory.Delete won't remove.
            foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(Root, recursive: true);
        }
    }
}
