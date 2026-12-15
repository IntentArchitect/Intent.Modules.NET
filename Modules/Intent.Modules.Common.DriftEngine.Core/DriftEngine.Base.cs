using System.Text;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// The base change rules compare against (guardrails plan, decision 7), found once a rule asks for it, the files a rule
/// about files reads whatever the Drift Scope says (decision 3), and the package files every project declares its packages
/// in (<see cref="IPackageFiles"/>).
/// </summary>
public sealed partial class DriftEngine
{
    private (ChangeBase? Base, string? Missing)? _base;

    private readonly IReadOnlyList<(string Extension, IPackageFiles Reader)> _packageFiles;

    internal string OutputFolder => _input.OutputFolder;

    /// <summary>The base; null when there is none (<see cref="BaseMissing"/> says why).</summary>
    internal ChangeBase? Base => (_base ??= ChangeBase.Find(_input.OutputFolder, ReadFiles, _input.CancellationToken, _input.MetadataFolder)).Base;

    /// <summary>Why there is no base, once <see cref="Base"/> was asked for.</summary>
    internal string? BaseMissing => _base?.Missing;

    private readonly Dictionary<string, DesignerModel> _models = new(StringComparer.Ordinal);

    /// <summary>A designer's model now, as a design rule compares it with the base's (<see cref="ChangeBase.ModelOf"/>).</summary>
    internal DesignerModel ModelOf(string designer) =>
        _models.TryGetValue(designer, out var model) ? model : _models[designer] = DesignerModel.Of(_input.Designers.GetValueOrDefault(designer));

    internal IReadOnlyList<SolutionApplication> Applications => _input.Solution;

    private readonly Dictionary<(string Application, string Designer), DesignerModel> _otherModels = [];

    private readonly Dictionary<(string Application, string Name), CodeGraph> _mentioning = [];

    private readonly Dictionary<string, IReadOnlyList<string>> _otherFiles = new(StringComparer.Ordinal);

    internal DesignerModel ModelOf(SolutionApplication application, string designer)
    {
        if (!_otherModels.TryGetValue((application.Id, designer), out var model))
        {
            try
            {
                // Reading the packages resolves their type references, which throws for a package they reference that can't be
                // loaded (a PackageReferenceException): as much a designer that can't be loaded as one GetDesigner refuses.
                model = DesignerModel.Of(application.Designer(designer));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                // An application whose designer can't be loaded says nothing of what it relies on.
                model = DesignerModel.Of([]);
            }

            _otherModels[(application.Id, designer)] = model;
        }

        return model;
    }

    internal CodeGraph ReadMentioning(SolutionApplication application, string name)
    {
        if (_mentioning.TryGetValue((application.Id, name), out var known))
        {
            return known;
        }

        if (!_otherFiles.TryGetValue(application.Id, out var files))
        {
            files = Directory.Exists(application.OutputFolder) ? CodeOf(application) : [];
            _otherFiles[application.Id] = files;
        }

        var mentioning = files.Where(x =>
        {
            try
            {
                return File.ReadAllText(Path.Combine(application.OutputFolder, x)).Contains(name, StringComparison.Ordinal);
            }
            catch (IOException)
            {
                return false;
            }
        }).ToList();
        return _mentioning[(application.Id, name)] = ReadFiles(application.OutputFolder, mentioning);
    }

    /// <summary>
    /// Another application's own code, as a language reads it: what its Drift Scope checks; with no scope that checks any of
    /// its files, its files less those this run's scope reads, as applications often share one output folder in a monorepo.
    /// </summary>
    private List<string> CodeOf(SolutionApplication application)
    {
        var files = Scope.ScopeModel.Walk(application.OutputFolder).Files.Select(x => x.Path).Where(x => LanguageOf(x) is not null).ToList();
        IReadOnlyList<Intent.Metadata.Models.IPackage> structure;
        try
        {
            structure = application.Designer(CodebaseStructure);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            structure = [];
        }

        var scope = Scope.ScopeModel.From(structure);
        var checkedFiles = files.Where(x => scope.Decide(x).Checked).ToList();
        if (checkedFiles.Count > 0)
        {
            return checkedFiles;
        }

        var own = Path.GetFullPath(_input.OutputFolder);
        return files.Where(x =>
        {
            var relative = Path.GetRelativePath(own, Path.GetFullPath(Path.Combine(application.OutputFolder, x))).Replace('\\', '/');
            return relative.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(relative) || !_codeScope.Includes(relative);
        }).ToList();
    }

    /// <summary>
    /// Files under a folder read by the languages, each by the last registered that reads its extension (a module's over a
    /// stock one, as <see cref="LanguageOf"/> has it), in the languages' order, and by the ecosystem that reads it as a package
    /// file, into a graph of their own: the workspace's files a rule about files asks for, or the base's. A reader that fails
    /// records it on the graph.
    /// </summary>
    internal CodeGraph ReadFiles(string root, IReadOnlyList<string> paths)
    {
        var graph = new CodeGraph();
        var owner = paths.ToDictionary(x => x, x => _languages.Select(l => l.Language).LastOrDefault(l => l.Reads(x)), StringComparer.Ordinal);
        foreach (var (_, language) in _languages)
        {
            var files = paths.Where(x => owner[x] == language).ToList();
            if (files.Count == 0)
            {
                continue;
            }

            try
            {
                language.Read(root, files, graph, _input.CancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                graph.Failures.AddRange(files.Select(x => (x, $"{language.Title} reader failed: {e.Message}")));
            }
        }

        ReadPackages(root, paths, graph, (_, reader, files, e) => graph.Failures.AddRange(files.Select(x => (x, $"{reader.Name} reader failed: {e.Message}"))));
        return graph;
    }

    /// <summary>
    /// Every package file under the output folder, whatever the Drift Scope says, read into the graph by its ecosystem, so a
    /// rule about packages covers every project wherever it is placed. A file git ignores is left out: build output (an
    /// Angular library's <c>dist/</c> copy of its <c>package.json</c>) or a local environment is no project's own. One that
    /// can't be read is reported only where the scope reads it, and a language doesn't read it too (a <c>.csproj</c> is C#'s,
    /// which reports it); elsewhere it is no file of the check's, and adds nothing.
    /// </summary>
    /// <summary>The ecosystem whose reader reads a package file (<see cref="IPackageFiles.Name"/>); null for none.</summary>
    internal string? EcosystemOf(string file) => _packageFiles.FirstOrDefault(x => x.Reader.Reads(file)).Reader?.Name;

    private void ReadPackageFiles()
    {
        var candidates = _files.Select(x => x.Path).Where(x => _packageFiles.Any(p => p.Reader.Reads(x))).ToList();
        if (candidates.Count == 0)
        {
            return;
        }

        var ignored = IgnoredByGit(_input.OutputFolder, candidates, _input.CancellationToken);
        var failures = _graph.Failures.Count;
        ReadPackages(_input.OutputFolder, candidates.Where(x => !ignored.Contains(x)).ToList(), _graph, (extension, reader, _, e) => Failed(extension, reader, e));
        for (var i = _graph.Failures.Count - 1; i >= failures; i--)
        {
            var file = _graph.Failures[i].File;
            if (!_codeScope.Includes(file) || _languages.Any(x => x.Language.Reads(file)))
            {
                _graph.Failures.RemoveAt(i);
            }
        }
    }

    /// <summary>The package files of these each read by the first ecosystem that reads it.</summary>
    private void ReadPackages(string root, IReadOnlyList<string> paths, CodeGraph graph, Action<string, IPackageFiles, IReadOnlyList<string>, Exception> failed)
    {
        var left = paths.ToList();
        foreach (var (extension, reader) in _packageFiles)
        {
            var files = left.Where(reader.Reads).ToList();
            if (files.Count == 0)
            {
                continue;
            }

            left.RemoveAll(files.Contains);
            try
            {
                reader.Read(root, files, graph);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                failed(extension, reader, files, e);
            }
        }
    }

    /// <summary>
    /// The files of these that git ignores, under a folder in a repository; none outside one, or without git. A tracked file
    /// is never ignored, whatever the ignore rules say.
    /// </summary>
    private static HashSet<string> IgnoredByGit(string folder, IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        var ignored = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < paths.Count; i += 100)
        {
            // Exit code 1 is "none of these is ignored", and 128 "not a repository": either way nothing is. It writes each
            // ignored path as given, a line each (-z needs --stdin).
            var (ok, output, _) = Git.Run(folder, cancellationToken, ["-c", "core.quotepath=off", "check-ignore", "--", .. paths.Skip(i).Take(100)]);
            if (!ok)
            {
                if (i == 0 && !IsRepository(folder, cancellationToken))
                {
                    return ignored;
                }

                continue;
            }

            foreach (var line in Encoding.UTF8.GetString(output).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                ignored.Add(line.Trim('"').Replace('\\', '/'));
            }
        }

        return ignored;
    }

    private static bool IsRepository(string folder, CancellationToken cancellationToken) => Git.Run(folder, cancellationToken, "rev-parse", "--git-dir").Ok;

    private void DisposeBase()
    {
        _base?.Base?.Dispose();
        _base = null;
    }
}
