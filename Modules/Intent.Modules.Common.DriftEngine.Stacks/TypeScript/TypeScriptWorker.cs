using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// Parses TypeScript with TypeScript's own parser: the worker (Worker/ts-reader.js) and <c>typescript.js</c> are embedded in
/// this assembly, written to a folder named for their content, and run by Node.js once for all of a run's files.
/// </summary>
internal static class TypeScriptWorker
{
    private const string Resources = "typescript-worker/";

    private static readonly string[] Names = ["ts-reader.js", "typescript.js"];

    private static readonly Lazy<string> Folder = new(FolderName);

    /// <summary>
    /// How deep a file's tree may nest, in syntax nodes; a deeper file is that file's error, read no further. Real code nests a
    /// few dozen levels; a long chain of <c>+</c> or calls nests one level a link.
    /// </summary>
    private const int TreeDepth = 1000;

    /// <summary>
    /// The response's JSON nests up to three levels a syntax node (the node, its children, a list of them), under four of its
    /// own. System.Text.Json's default of 64 failed every file's read on eShop10, whose jQuery, jQuery Validation and Bootstrap
    /// bundles nest 107, 114 and 73 levels.
    /// </summary>
    private static readonly JsonDocumentOptions Response = new() { MaxDepth = 3 * TreeDepth + 8 };

    /// <summary>
    /// The least text, in characters, a batch of files is given to a Node.js process of its own: starting one and loading
    /// TypeScript costs about what parsing a megabyte does, so a smaller codebase is parsed in one.
    /// </summary>
    private const int BatchText = 1024 * 1024;

    /// <summary>How many Node.js processes parse at once, at most: one per core, up to eight.</summary>
    private static int MaxBatches => Math.Clamp(Environment.ProcessorCount, 1, 8);

    /// <param name="files">Each file's path, the text to parse and how (<c>ts</c>, <c>tsx</c>, <c>js</c> or <c>jsx</c>).</param>
    /// <param name="parsed">
    /// The trees an earlier parse of these files gave, reused for each file whose text and kind haven't changed, and given this
    /// parse's trees; null to parse every file.
    /// </param>
    /// <returns>
    /// Each file the worker read, in the order given; or, when Node.js couldn't be started, why. A file the worker couldn't
    /// read, or whose answer couldn't be read back, has no tree and says why in its <see cref="TypeScriptFile.Errors"/>, and
    /// so has each file of a batch whose process failed: the other files are read.
    /// </returns>
    /// <remarks>
    /// Node.js parses on one thread, so a large codebase's files are split by size across several of its processes run at once,
    /// each of whose trees is read as its process finishes. A file's tree depends on its text alone, so how the files are split
    /// changes nothing read.
    /// </remarks>
    public static (IReadOnlyList<TypeScriptFile> Files, string? Failure) Parse(IReadOnlyList<(string Path, string Text, string Kind)> files, INodeRunner node, ParsedFiles? parsed = null)
    {
        var read = new TypeScriptFile?[files.Count];
        var unparsed = new List<int>();
        for (var i = 0; i < files.Count; i++)
        {
            if (parsed?.Find(files[i].Path, files[i].Text, files[i].Kind) is { } known)
            {
                read[i] = known;
            }
            else
            {
                unparsed.Add(i);
            }
        }

        // A batch whose process failed: its files aren't kept, so the next run parses them again.
        var unkept = new HashSet<int>();
        if (unparsed.Count > 0)
        {
            var work = Directory.CreateTempSubdirectory("intent-drift-ts-").FullName;
            try
            {
                var script = Path.Combine(Extract(), "ts-reader.js");
                var batches = Batches(unparsed, files);
                var failures = new BatchFailure?[batches.Count];
                if (batches.Count == 1)
                {
                    failures[0] = ParseBatch(0, batches[0], files, read, script, work, node);
                }
                else
                {
                    // Each process is waited on by a thread of its own, not the thread pool's.
                    var running = batches.Select((batch, b) => Task.Factory.StartNew(() => failures[b] = ParseBatch(b, batch, files, read, script, work, node),
                        CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
                    try
                    {
                        Task.WaitAll(running);
                    }
                    catch (AggregateException e) when (e.InnerExceptions.Count > 0)
                    {
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerExceptions[0]).Throw();
                    }
                }

                // Node.js not starting fails every batch alike, so the language fails, as before.
                if (failures.FirstOrDefault(x => x is { Started: false }) is { } notStarted)
                {
                    return ([], notStarted.Why);
                }

                for (var b = 0; b < batches.Count; b++)
                {
                    if (failures[b] is not { } failure)
                    {
                        continue;
                    }

                    foreach (var i in batches[b])
                    {
                        read[i] = new TypeScriptFile(files[i].Path, files[i].Text, []) { Errors = [failure.Why] };
                        unkept.Add(i);
                    }
                }
            }
            finally
            {
                Directory.Delete(work, recursive: true);
            }
        }

        var trees = read.Select(x => x!).ToList();
        if (unkept.Count == 0)
        {
            parsed?.Keep(files, trees);
        }
        else
        {
            var kept = Enumerable.Range(0, files.Count).Where(i => !unkept.Contains(i)).ToList();
            parsed?.Keep(kept.Select(i => files[i]).ToList(), kept.Select(i => trees[i]).ToList());
        }

        return (trees, null);
    }

    /// <summary>Why a batch's process gave no trees; <paramref name="Started"/> is false when Node.js couldn't be started at all.</summary>
    private sealed record BatchFailure(bool Started, string Why);

    /// <summary>
    /// The files to parse, split into batches of about equal text, each in the order given: the largest file first into the
    /// batch with the least text so far. One batch when the text is less than two batches' worth.
    /// </summary>
    private static List<List<int>> Batches(IReadOnlyList<int> unparsed, IReadOnlyList<(string Path, string Text, string Kind)> files)
    {
        var total = unparsed.Sum(i => (long)files[i].Text.Length);
        var count = (int)Math.Clamp(total / BatchText, 1, MaxBatches);
        if (count == 1)
        {
            return [unparsed.ToList()];
        }

        var batches = Enumerable.Range(0, count).Select(_ => (Files: new List<int>(), Text: 0L)).ToArray();
        foreach (var i in unparsed.OrderByDescending(i => files[i].Text.Length).ThenBy(i => i))
        {
            var lightest = 0;
            for (var b = 1; b < count; b++)
            {
                if (batches[b].Text < batches[lightest].Text)
                {
                    lightest = b;
                }
            }

            batches[lightest].Files.Add(i);
            batches[lightest].Text += files[i].Text.Length;
        }

        return batches.Where(x => x.Files.Count > 0).Select(x => x.Files.Order().ToList()).ToList();
    }

    /// <summary>Parses one batch in a Node.js process of its own, and reads each file's tree into <paramref name="read"/>.</summary>
    /// <returns>
    /// Null when its process answered, each file then read on its own: a file whose answer can't be read back is that file's
    /// error. Otherwise why its process gave no answer, which fails the batch's files.
    /// </returns>
    private static BatchFailure? ParseBatch(int batch, IReadOnlyList<int> indexes, IReadOnlyList<(string Path, string Text, string Kind)> files, TypeScriptFile?[] read,
        string script, string work, INodeRunner node)
    {
        var request = Path.Combine(work, $"request-{batch}.json");
        var response = Path.Combine(work, $"response-{batch}.json");
        File.WriteAllText(request, new JsonObject
        {
            ["maxDepth"] = TreeDepth,
            ["files"] = new JsonArray(indexes.Select(i => (JsonNode)new JsonObject { ["path"] = files[i].Path, ["text"] = files[i].Text, ["kind"] = files[i].Kind }).ToArray())
        }.ToJsonString());

        var run = node.Run(script, [request, response]);
        if (run.ExitCode is null)
        {
            return new BatchFailure(false, $"The TypeScript reader runs TypeScript's own parser on Node.js, which couldn't be started: {run.Errors.Trim()}");
        }

        // The worker writes why it failed into the response, as a host may not pass on its error output.
        JsonDocument? document;
        try
        {
            document = File.Exists(response) ? JsonDocument.Parse(File.ReadAllBytes(response), Response) : null;
        }
        catch (JsonException e)
        {
            return new BatchFailure(true, $"TypeScript's parser answered with JSON that couldn't be read (exit code {run.ExitCode}): {e.Message}");
        }

        using (document)
        {
            if (run.ExitCode is not 0 || document is null || document.RootElement.TryGetProperty("error", out _))
            {
                var why = document?.RootElement.TryGetProperty("error", out var error) == true ? Text(error) : run.Errors;
                return new BatchFailure(true, $"TypeScript's parser failed (exit code {run.ExitCode}): {why?.Trim()}");
            }

            var kinds = document.RootElement.GetProperty("kinds").EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString()! : "").ToArray();
            // The worker answers each file in the order it was asked.
            var position = 0;
            foreach (var file in document.RootElement.GetProperty("files").EnumerateArray())
            {
                var i = indexes[position++];
                var (path, text, _) = files[i];
                if (file.GetProperty("path").GetString() != path)
                {
                    throw new InvalidOperationException($"The TypeScript worker answered {file.GetProperty("path").GetString()} where {path} was asked.");
                }

                try
                {
                    read[i] = Answer(file, path, text, kinds);
                }
                catch (Exception e) when (e is InvalidOperationException or FormatException or JsonException or KeyNotFoundException or IndexOutOfRangeException)
                {
                    read[i] = new TypeScriptFile(path, text, []) { Errors = [$"TypeScript's parser read it, but what it answered couldn't be read back: {e.Message}"] };
                }
            }

            return null;
        }
    }

    /// <summary>One file's answer: its tree, tokens and diagnostics, or the worker's error for it.</summary>
    private static TypeScriptFile Answer(JsonElement file, string path, string text, string[] kinds)
    {
        if (file.TryGetProperty("error", out var error))
        {
            return new TypeScriptFile(path, text, []) { Errors = [Text(error)] };
        }

        var positions = file.GetProperty("tokens");
        var tokens = new List<(int Start, int End)>(positions.GetArrayLength() / 2);
        using (var each = positions.EnumerateArray())
        {
            while (each.MoveNext())
            {
                var start = each.Current.GetInt32();
                each.MoveNext();
                tokens.Add((start, each.Current.GetInt32()));
            }
        }

        var parsed = new TypeScriptFile(path, text, tokens)
        {
            Errors = file.GetProperty("diagnostics").EnumerateArray()
                .Select(x => $"{Text(x.GetProperty("m"))} (line {LineOf(text, x.GetProperty("s").GetInt32())})")
                .ToList()
        };
        parsed.Root = Node(file.GetProperty("tree"), parsed, kinds);
        return parsed;
    }

    /// <summary>
    /// A message the worker wrote, read whatever it holds: its raw JSON when it can't be read as a string (a lone surrogate),
    /// so why something failed is never itself a failure.
    /// </summary>
    private static string Text(JsonElement value)
    {
        try
        {
            return value.GetString() ?? "";
        }
        catch (InvalidOperationException)
        {
            return value.GetRawText();
        }
    }

    /// <summary>A node and what it holds, each of its properties read in one pass over them.</summary>
    private static TypeScriptNode Node(JsonElement json, TypeScriptFile file, string[] kinds)
    {
        var kind = "";
        string? value = null, @operator = null, declared = null;
        var (start, end) = (0, 0);
        IReadOnlySet<string> flags = TypeScriptNode.NoFlags;
        JsonElement children = default;
        foreach (var property in json.EnumerateObject())
        {
            switch (property.Name)
            {
                case "k":
                    kind = kinds[property.Value.GetInt32()];
                    break;
                case "s":
                    start = property.Value.GetInt32();
                    break;
                case "e":
                    end = property.Value.GetInt32();
                    break;
                case "t":
                    value = property.Value.GetString();
                    break;
                case "o":
                    @operator = kinds[property.Value.GetInt32()];
                    break;
                case "d":
                    declared = property.Value.GetString();
                    break;
                case "b":
                    flags = property.Value.EnumerateArray().Select(x => x.GetString()!).ToHashSet(StringComparer.Ordinal);
                    break;
                case "c":
                    children = property.Value;
                    break;
            }
        }

        var node = new TypeScriptNode(file, kind, start, end) { Value = value, Operator = @operator, Declared = declared, Flags = flags };
        if (children.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in children.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    var list = new List<TypeScriptNode>(property.Value.GetArrayLength());
                    foreach (var item in property.Value.EnumerateArray())
                    {
                        list.Add(Node(item, file, kinds));
                    }

                    node.Add(property.Name, list);
                }
                else
                {
                    node.Add(property.Name, Node(property.Value, file, kinds));
                }
            }
        }

        return node;
    }

    private static int LineOf(string text, int position) => text.AsSpan(0, Math.Min(position, text.Length)).Count('\n') + 1;

    /// <summary>
    /// Writes the worker and <c>typescript.js</c> to their folder unless they are there, on every run: the Software Factory's
    /// process outlives a run, and the temp folder may be cleaned between two. A later run, or another run at the same time,
    /// finds them there.
    /// </summary>
    private static string Extract()
    {
        var folder = Folder.Value;
        Directory.CreateDirectory(folder);
        foreach (var name in Names)
        {
            var target = Path.Combine(folder, name);
            if (File.Exists(target))
            {
                continue;
            }

            var partial = $"{target}.{Guid.NewGuid():N}.tmp";
            using (var stream = Resource(name))
            using (var file = File.Create(partial))
            {
                stream.CopyTo(file);
            }

            try
            {
                File.Move(partial, target);
            }
            catch (IOException) when (File.Exists(target))
            {
                // Another run wrote it first.
                File.Delete(partial);
            }
        }

        return folder;
    }

    /// <summary>The folder, named for the files' content, so a module upgrade that changes them writes a new one.</summary>
    private static string FolderName()
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var name in Names)
        {
            using var stream = Resource(name);
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            sha.AppendData(memory.ToArray());
        }

        var hash = Convert.ToHexString(sha.GetHashAndReset())[..16].ToLowerInvariant();
        return Path.Combine(Path.GetTempPath(), "intent-drift-engine", $"typescript-{hash}");
    }

    private static Stream Resource(string name) =>
        typeof(TypeScriptWorker).Assembly.GetManifestResourceStream(Resources + name)
        ?? throw new InvalidOperationException($"The TypeScript worker's {name} is missing from the stock extensions' resources.");
}

/// <summary>
/// The trees a folder's last parse of one set of its files gave (its code, its Markdown components, its Vite configs), kept in
/// this process for the next parse (<see cref="TypeScriptWorker.Parse"/>): the Software Factory's process outlives a run, and
/// a file's tree depends on its text alone, so a file whose text hasn't changed isn't parsed again. What the read makes of the
/// trees depends on every file, so the read itself is done again whenever the code changed. The last few folders' are kept,
/// so a process that reads many folders, as the acceptance suite does, doesn't pile them up.
/// </summary>
internal sealed class ParsedFiles
{
    private const int Folders = 8;

    private static readonly List<(string Key, ParsedFiles Files)> Recent = [];

    private readonly object _lock = new();
    private Dictionary<string, (string Kind, TypeScriptFile File)> _files = new(StringComparer.Ordinal);

    /// <param name="root">The output folder.</param>
    /// <param name="files">Which of its files: each set is kept apart, as each parse keeps only the trees it gave.</param>
    public static ParsedFiles For(string root, string files)
    {
        var key = $"{Path.GetFullPath(root)}|{files}";
        lock (Recent)
        {
            var at = Recent.FindIndex(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
            var parsed = at >= 0 ? Recent[at].Files : new ParsedFiles();
            if (at >= 0)
            {
                Recent.RemoveAt(at);
            }

            Recent.Insert(0, (key, parsed));
            if (Recent.Count > Folders)
            {
                Recent.RemoveRange(Folders, Recent.Count - Folders);
            }

            return parsed;
        }
    }

    /// <summary>The file's tree from the last parse, when it was parsed from the same text the same way; otherwise null.</summary>
    public TypeScriptFile? Find(string path, string text, string kind)
    {
        lock (_lock)
        {
            return _files.TryGetValue(path, out var known) && known.Kind == kind && string.Equals(known.File.Text, text, StringComparison.Ordinal) ? known.File : null;
        }
    }

    /// <summary>Keeps this parse's trees in place of the last one's, so a file no longer parsed isn't held.</summary>
    public void Keep(IReadOnlyList<(string Path, string Text, string Kind)> files, IReadOnlyList<TypeScriptFile> trees)
    {
        var kept = new Dictionary<string, (string Kind, TypeScriptFile File)>(files.Count, StringComparer.Ordinal);
        for (var i = 0; i < files.Count; i++)
        {
            kept[files[i].Path] = (files[i].Kind, trees[i]);
        }

        lock (_lock)
        {
            _files = kept;
        }
    }
}
