using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// The base change rules compare against (guardrails plan, decision 7), found once a rule asks for it, and the files a rule
/// about files reads whatever the Drift Scope says (decision 3).
/// </summary>
public sealed partial class DriftEngine
{
    private (ChangeBase? Base, string? Missing)? _base;

    internal string OutputFolder => _input.OutputFolder;

    /// <summary>The base; null when there is none (<see cref="BaseMissing"/> says why).</summary>
    internal ChangeBase? Base => (_base ??= ChangeBase.Find(_input.OutputFolder, ReadFiles, _input.CancellationToken)).Base;

    /// <summary>Why there is no base, once <see cref="Base"/> was asked for.</summary>
    internal string? BaseMissing => _base?.Missing;

    /// <summary>
    /// Files under a folder read by the languages, each by the first that reads its extension, into a graph of their own: the
    /// workspace's files a rule about files asks for, or the base's. A language that fails records it on the graph.
    /// </summary>
    internal CodeGraph ReadFiles(string root, IReadOnlyList<string> paths)
    {
        var graph = new CodeGraph();
        var left = paths.ToList();
        foreach (var (_, language) in _languages)
        {
            var files = left.Where(language.Reads).ToList();
            if (files.Count == 0)
            {
                continue;
            }

            left.RemoveAll(files.Contains);
            try
            {
                language.Read(root, files, graph, _input.CancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                graph.Failures.AddRange(files.Select(x => (x, $"{language.Title} reader failed: {e.Message}")));
            }
        }

        return graph;
    }

    private void DisposeBase()
    {
        _base?.Base?.Dispose();
        _base = null;
    }
}
