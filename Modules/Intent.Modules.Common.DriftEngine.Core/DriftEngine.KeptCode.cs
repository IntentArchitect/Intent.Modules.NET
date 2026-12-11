using System.Security.Cryptography;
using System.Text;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// What a read of the code produced, kept in this process for the next run over the same output folder
/// (<see cref="DriftInput.KeepCode"/>): the Software Factory's process outlives a run, and runs again over code that often
/// hasn't changed. It is reused whole or not at all, since one file's reading depends on the others (a call in one file
/// reaches a method in another), and only when nothing the read depends on has changed (<see cref="ReadKey"/>). The files'
/// decisions aren't kept: each run decides them again, so what lies out of scope is always this run's.
/// </summary>
/// <param name="ExcludedTypes">The types a scope row excluded by name, each with the row's position among the scope's rows.</param>
internal sealed record KeptRead(
    string Key,
    IReadOnlyList<(TypeNode Type, int Row)> ExcludedTypes,
    IReadOnlyDictionary<string, int> Read,
    CodeGraph Graph,
    IReadOnlyCollection<Type> Stored,
    Dictionary<string, (string Language, string Why)> Claimed);

public sealed partial class DriftEngine
{
    /// <summary>The last read of each output folder, one each; a run takes its folder's, so no two runs share a graph.</summary>
    private static readonly Dictionary<string, KeptRead> Kept = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>What this run's read depends on (<see cref="ReadKey"/>); null when it isn't to be kept.</summary>
    private string? _readKey;

    /// <summary>What the readers stored on the graph (<see cref="CodeGraph.Set{T}"/>), as against what claims stored later.</summary>
    private IReadOnlyCollection<Type> _stored = [];

    /// <summary>
    /// Everything a read depends on, as one hash: the path, size and last-write time of each walked file the read can depend
    /// on (<see cref="ReadDependsOn"/>), what the scope's rows decide by (not their reasons: each run reports its own rows),
    /// and each language and code reader with its assembly's build. Any change to them means the code is read afresh. The
    /// claim readers and rules aren't part of it, so a run with other extensions still takes the read: what one of them kept
    /// with it (<see cref="IKeptWithCode"/>) is found only by its own type, which another build of its assembly doesn't have.
    /// </summary>
    private string ReadKey(WalkedFolder walked)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Add(string text) => hash.AppendData(Encoding.UTF8.GetBytes(text + "\n"));

        foreach (var file in ReadDependsOn(walked))
        {
            Add($"file|{file.Path}|{file.Length}|{file.LastWrite.Ticks}");
        }

        foreach (var row in _scope.Rows)
        {
            Add($"row|{row.Id}|{row.BasePath}|{string.Join(",", row.Globs.Select(x => x.Pattern))}|{string.Join(",", row.Types)}|{row.Scope}");
        }

        // A module rebuilt at the same version is another build, so each assembly is known by its build's id too.
        static string Build(Type type) => $"{type.FullName}, {type.Assembly.FullName}, {type.Assembly.ManifestModule.ModuleVersionId}";
        foreach (var (extension, language) in _languages)
        {
            Add($"language|{extension}|{language.Name}|{Build(language.GetType())}");
        }

        foreach (var extension in _extensions)
        {
            foreach (var reader in extension.Readers)
            {
                Add($"reader|{extension.Id}|{Build(reader.GetType())}");
            }
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>
    /// The walked files a read can depend on, in the walk's order: every in-scope file; every file no language reads, as
    /// settings, project and package files are, wherever it is; and every file in a folder holding an in-scope file, or a
    /// folder above one, where what governs a file sits when it is code (a Vite or Nuxt config, a Razor <c>_Imports.razor</c>).
    /// A reader reads no other out-of-scope code, so a change to it, such as another application's code in the same output
    /// folder, leaves the read as it is. The files' decisions are this run's (<see cref="ReadCode"/>).
    /// </summary>
    private IEnumerable<WalkedFile> ReadDependsOn(WalkedFolder walked)
    {
        static string FolderOf(string path)
        {
            var slash = path.LastIndexOf('/');
            return slash >= 0 ? path[..slash] : "";
        }

        var governing = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (path, decision) in _files)
        {
            if (!decision.In)
            {
                continue;
            }

            // A folder already there has its folders above it there too.
            for (var folder = FolderOf(path); governing.Add(folder) && folder.Length > 0; folder = FolderOf(folder))
            {
            }
        }

        // The walk and the decisions are in the same order.
        for (var i = 0; i < walked.Files.Count; i++)
        {
            var file = walked.Files[i];
            if (_files[i].Decision.In || !_languages.Any(x => x.Language.Reads(file.Path)) || governing.Contains(FolderOf(file.Path)))
            {
                yield return file;
            }
        }
    }

    /// <summary>
    /// Takes the output folder's kept read when nothing it depends on has changed. A stale one is dropped either way, so it
    /// isn't held while the code is read again.
    /// </summary>
    private KeptRead? TakeKept(string key)
    {
        lock (Kept)
        {
            return Kept.Remove(Path.GetFullPath(_input.OutputFolder), out var kept) && kept.Key == key ? kept : null;
        }
    }

    /// <summary>
    /// Keeps this run's read for the next run over the folder, without what claims stored on the graph: a claim's reading
    /// depends on the model (the calls a link claim covered), and is worked out again. What a claim reader or rule worked out
    /// from the code alone and marked so (<see cref="IKeptWithCode"/>) stays with the read. Not a read that was cancelled, or one
    /// a language or reader threw in, which may be the machine's doing (Node.js failing to start) rather than the code's.
    /// </summary>
    private void Keep()
    {
        if (_readKey is null || !_readDone || _readFailed)
        {
            return;
        }

        _graph.KeepOnly(_stored);
        // A row is a record, so two of the same values are told apart by which they are.
        var rows = new Dictionary<ScopeRow, int>(ReferenceEqualityComparer.Instance);
        for (var position = 0; position < _scope.Rows.Count; position++)
        {
            rows[_scope.Rows[position]] = position;
        }

        lock (Kept)
        {
            Kept[Path.GetFullPath(_input.OutputFolder)] = new KeptRead(_readKey, _excludedTypes.Select(x => (x.Type, rows[x.Row])).ToList(), _readCounts, _graph, _stored, _claimed);
        }
    }

    /// <summary>A language or code reader threw while reading (<c>config/pluginFailed</c>).</summary>
    private bool _readFailed;

    /// <summary>The read finished, or a kept one was taken: a cancelled read is never kept.</summary>
    private bool _readDone;

    /// <summary>How many files each language read.</summary>
    private IReadOnlyDictionary<string, int> _readCounts = new Dictionary<string, int>();

    /// <summary>Drops an output folder's kept read, so the next run over it reads its code afresh.</summary>
    internal static void ForgetKeptCode(string outputFolder)
    {
        lock (Kept)
        {
            Kept.Remove(Path.GetFullPath(outputFolder));
        }
    }

    /// <summary>Whether an output folder has a kept read.</summary>
    internal static bool HasKeptCode(string outputFolder)
    {
        lock (Kept)
        {
            return Kept.ContainsKey(Path.GetFullPath(outputFolder));
        }
    }
}
