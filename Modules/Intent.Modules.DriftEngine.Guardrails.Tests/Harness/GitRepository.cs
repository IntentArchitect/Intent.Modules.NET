using System.Diagnostics;
using Intent.Modules.Common.DriftEngine;

namespace Intent.Modules.DriftEngine.Guardrails.Tests.Harness;

/// <summary>
/// A git repository in a temporary folder whose first commit is <c>origin/main</c>, as a clone's default branch is, with
/// <c>origin/HEAD</c> naming it: the base change rules compare the workspace against.
/// </summary>
internal sealed class GitRepository : IDisposable
{
    public GitRepository(params (string Path, string Text)[] files)
    {
        Root = Directory.CreateTempSubdirectory("guardrails-git-").FullName;
        Git("init", "-q", "-b", "main");
        Git("config", "user.email", "test@example.com");
        Git("config", "user.name", "Test");
        Git("config", "core.autocrlf", "false");
        foreach (var (path, text) in files)
        {
            Write(path, text);
        }

        Git("add", ".");
        Git("commit", "-q", "-m", "base");
        Git("update-ref", "refs/remotes/origin/main", "HEAD");
        Git("symbolic-ref", "refs/remotes/origin/HEAD", "refs/remotes/origin/main");
    }

    public string Root { get; }

    public void Write(string path, string text)
    {
        var file = Path.Combine(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    public void Delete(string path) => File.Delete(Path.Combine(Root, path));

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

    /// <summary>The engine run over the repository's workspace, with these rule elements.</summary>
    public RunResult Run(string elements) => GuardrailsRun.RunIn(Root, elements);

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
