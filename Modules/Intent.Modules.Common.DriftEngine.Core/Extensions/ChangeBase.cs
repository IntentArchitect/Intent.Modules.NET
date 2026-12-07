using System.ComponentModel;
using System.Diagnostics;
using System.Formats.Tar;
using System.Text;
using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Extensions;

/// <summary>A file that differs between the base and the workspace, relative to the output folder with <c>/</c>.</summary>
/// <param name="Path">The file now; for a deleted file, where it was.</param>
/// <param name="Kind"><c>added</c>, <c>modified</c>, <c>deleted</c> or <c>renamed</c>.</param>
/// <param name="From">Where a renamed file was at the base; null for any other change, and for one renamed from outside the output folder.</param>
public sealed record FileChange(string Path, string Kind, string? From = null);

/// <summary>
/// What change rules compare against (guardrails plan, decision 7): the merge-base of HEAD and the remote's default branch,
/// read from <c>origin/HEAD</c> with no setting, against the workspace, uncommitted and untracked changes included. There is
/// none without git, without <c>origin/HEAD</c>, or without a merge-base (a shallow clone in CI), and then change rules don't
/// run at all (<see cref="IPolicyRule.NeedsBase"/>). It reads only what git says; it never writes to the repository.
/// </summary>
public sealed class ChangeBase : IDisposable
{
    private readonly string _repository;
    private readonly string _prefix;
    private readonly Func<string, IReadOnlyList<string>, CodeGraph> _read;
    private readonly CancellationToken _cancellationToken;
    private readonly Dictionary<string, FileChange> _changes;
    private readonly string? _metadata;
    private readonly Dictionary<string, DesignerModel> _models = new(StringComparer.Ordinal);
    private string? _tree;

    private ChangeBase(string repository, string prefix, string reference, string commit, IReadOnlyList<FileChange> changes,
        Func<string, IReadOnlyList<string>, CodeGraph> read, CancellationToken cancellationToken, string? metadata)
    {
        _repository = repository;
        _prefix = prefix;
        _metadata = metadata;
        Ref = reference;
        Commit = commit;
        Changes = changes;
        _read = read;
        _cancellationToken = cancellationToken;
        _changes = changes.GroupBy(x => x.Path, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
    }

    /// <summary>The default branch the base is on, as a finding names it: <c>origin/main</c>.</summary>
    public string Ref { get; }

    /// <summary>The merge-base commit.</summary>
    public string Commit { get; }

    /// <summary>Every file under the output folder that differs between the base and the workspace, in path order.</summary>
    public IReadOnlyList<FileChange> Changes { get; }

    /// <summary>How a file differs from the base; null when it doesn't.</summary>
    public FileChange? ChangeOf(string path) => _changes.GetValueOrDefault(path);

    /// <summary>A file's text at the base; null when it wasn't there.</summary>
    public string? Text(string path)
    {
        var (ok, output, _) = Git.Run(_repository, _cancellationToken, "show", $"{Commit}:{RepositoryPath(path)}");
        return ok ? Encoding.UTF8.GetString(output) : null;
    }

    /// <summary>
    /// Files as they were at the base, read by the languages as the run reads the code now, whatever the Drift Scope says: a
    /// project file's packages at the base, an endpoint's shape at the base. A file that wasn't there isn't read.
    /// </summary>
    public CodeGraph Read(IEnumerable<string> paths)
    {
        var tree = Tree();
        return _read(tree, paths.Distinct(StringComparer.Ordinal).Where(x => File.Exists(Path.Combine(tree, x))).OrderBy(x => x, StringComparer.Ordinal).ToList());
    }

    /// <summary>
    /// A designer's model as the application's Intent metadata had it at the base (guardrails plan, decision 25): the
    /// designer's folder under <c>Intent.Metadata</c>, read from the merge-base, so a design rule compares the model now with
    /// the model there, as it compares the code. Empty when the repository held no metadata for the designer at the base, or
    /// the run wasn't told where the application's metadata is (<see cref="DriftInput.MetadataFolder"/>).
    /// </summary>
    public DesignerModel ModelOf(string designer)
    {
        if (_models.TryGetValue(designer, out var known))
        {
            return known;
        }

        if (_metadata is null)
        {
            return _models[designer] = DesignerModel.Empty;
        }

        var folder = _metadata.Length == 0 ? designer : $"{_metadata}/{designer}";
        var (ok, output, _) = Git.Run(_repository, _cancellationToken, "archive", "--format=tar", $"{Commit}:{folder}");
        if (!ok)
        {
            return _models[designer] = DesignerModel.Empty;
        }

        var files = new List<(string, string)>();
        using var archive = new MemoryStream(output);
        using var reader = new TarReader(archive);
        while (reader.GetNextEntry() is { } entry)
        {
            if (entry.EntryType is TarEntryType.RegularFile or TarEntryType.V7RegularFile && entry.DataStream is { } data)
            {
                using var text = new StreamReader(data, Encoding.UTF8);
                files.Add((entry.Name, text.ReadToEnd()));
            }
        }

        return _models[designer] = DesignerModel.Read(files);
    }

    /// <summary>The output folder's files at the base, extracted once into a temporary folder.</summary>
    private string Tree()
    {
        if (_tree is not null)
        {
            return _tree;
        }

        var tree = Directory.CreateTempSubdirectory("driftengine-base-").FullName;
        // An output folder the base doesn't have, an application added since, held no files there.
        if (_prefix.Length > 0 && !Git.Run(_repository, _cancellationToken, "cat-file", "-e", $"{Commit}:{_prefix}").Ok)
        {
            return _tree = tree;
        }

        var (ok, output, error) = Git.Run(_repository, _cancellationToken, "archive", "--format=tar", _prefix.Length == 0 ? Commit : $"{Commit}:{_prefix}");
        if (!ok)
        {
            throw new InvalidOperationException($"git archive of {Commit} failed: {error}");
        }

        using var archive = new MemoryStream(output);
        using var reader = new TarReader(archive);
        while (reader.GetNextEntry() is { } entry)
        {
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile) || entry.DataStream is null)
            {
                continue;
            }

            var file = Path.GetFullPath(Path.Combine(tree, entry.Name));
            if (!file.StartsWith(tree, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var target = File.Create(file);
            entry.DataStream.CopyTo(target);
        }

        return _tree = tree;
    }

    private string RepositoryPath(string path) => _prefix.Length == 0 ? path : $"{_prefix}/{path}";

    public void Dispose()
    {
        if (_tree is not null && Directory.Exists(_tree))
        {
            try
            {
                Directory.Delete(_tree, recursive: true);
            }
            catch (IOException)
            {
                // A temporary folder left behind is the operating system's to clear.
            }
        }
    }

    /// <summary>
    /// The base for an output folder, or why there is none: no git repository, no <c>origin/HEAD</c>, or no merge-base.
    /// </summary>
    internal static (ChangeBase? Base, string? Missing) Find(string outputFolder, Func<string, IReadOnlyList<string>, CodeGraph> read, CancellationToken cancellationToken,
        string? metadataFolder = null)
    {
        var (inRepository, top, _) = Git.Run(outputFolder, cancellationToken, "rev-parse", "--show-toplevel");
        if (!inRepository)
        {
            return (null, "no git repository");
        }

        var repository = Path.GetFullPath(Encoding.UTF8.GetString(top).Trim());
        var (hasHead, head, _) = Git.Run(repository, cancellationToken, "symbolic-ref", "--quiet", "refs/remotes/origin/HEAD");
        if (!hasHead)
        {
            return (null, "the repository has no `origin/HEAD` to name its default branch (`git remote set-head origin --auto` sets it)");
        }

        var reference = Encoding.UTF8.GetString(head).Trim();
        var shown = reference.StartsWith("refs/remotes/", StringComparison.Ordinal) ? reference["refs/remotes/".Length..] : reference;
        var (hasBase, mergeBase, _) = Git.Run(repository, cancellationToken, "merge-base", "HEAD", reference);
        if (!hasBase)
        {
            return (null, $"HEAD has no merge-base with `{shown}`, as in a shallow clone (fetch the default branch's history)");
        }

        var commit = Encoding.UTF8.GetString(mergeBase).Trim();
        var prefix = Path.GetRelativePath(repository, Path.GetFullPath(outputFolder)).Replace('\\', '/');
        prefix = prefix == "." ? "" : prefix;
        var changes = new List<FileChange>();
        var (diffed, diff, diffError) = Git.Run(repository, cancellationToken, "-c", "core.quotepath=off", "diff", "--name-status", "-M", "-z", "--no-color", commit, "--");
        var (listed, untracked, listError) = Git.Run(repository, cancellationToken, "ls-files", "--others", "--exclude-standard", "-z");
        if (!diffed || !listed)
        {
            return (null, $"git couldn't compare the workspace with `{shown}`: {(diffed ? listError : diffError).Trim()}");
        }

        var fields = Encoding.UTF8.GetString(diff).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < fields.Length; i++)
        {
            var status = fields[i];
            if (status.StartsWith('R') || status.StartsWith('C'))
            {
                var from = Relative(fields[++i]);
                var to = Relative(fields[++i]);
                if (to is not null)
                {
                    changes.Add(status.StartsWith('R') ? new FileChange(to, "renamed", from) : new FileChange(to, "added"));
                }
                else if (from is not null && status.StartsWith('R'))
                {
                    changes.Add(new FileChange(from, "deleted"));
                }

                continue;
            }

            if (Relative(fields[++i]) is { } path)
            {
                changes.Add(new FileChange(path, status switch { "A" => "added", "D" => "deleted", _ => "modified" }));
            }
        }

        foreach (var path in Encoding.UTF8.GetString(untracked).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            if (Relative(path) is { } added)
            {
                changes.Add(new FileChange(added, "added"));
            }
        }

        // The metadata folder in repository terms; none when it is outside the repository.
        string? metadata = null;
        if (metadataFolder is not null)
        {
            var relative = Path.GetRelativePath(repository, Path.GetFullPath(metadataFolder)).Replace('\\', '/');
            metadata = relative == "." ? "" : relative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(relative) ? null : relative;
        }

        return (new ChangeBase(repository, prefix, shown, commit, changes.OrderBy(x => x.Path, StringComparer.Ordinal).ToList(), read, cancellationToken, metadata), null);

        // A repository path as the output folder's, or null for one outside it.
        string? Relative(string path) =>
            prefix.Length == 0 ? path : path.StartsWith(prefix + "/", StringComparison.Ordinal) ? path[(prefix.Length + 1)..] : null;
    }
}

/// <summary>Runs git, reading what it writes; never a command that changes the repository.</summary>
internal static class Git
{
    public static (bool Ok, byte[] Output, string Error) Run(string folder, CancellationToken cancellationToken, params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        // A repository git distrusts for its owner (safe.directory) or a prompt for credentials would stop the run.
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        try
        {
            using var process = Process.Start(start)!;
            using var output = new MemoryStream();
            var copy = process.StandardOutput.BaseStream.CopyToAsync(output, cancellationToken);
            var error = process.StandardError.ReadToEndAsync(cancellationToken);
            if (!process.WaitForExit(TimeSpan.FromMinutes(2)))
            {
                process.Kill(entireProcessTree: true);
                return (false, [], "git took too long");
            }

            copy.Wait(cancellationToken);
            return (process.ExitCode == 0, output.ToArray(), error.Result);
        }
        catch (Win32Exception e)
        {
            // No git on the PATH is no git repository, as far as the run can tell.
            return (false, [], e.Message);
        }
        catch (InvalidOperationException e)
        {
            return (false, [], e.Message);
        }
    }
}
