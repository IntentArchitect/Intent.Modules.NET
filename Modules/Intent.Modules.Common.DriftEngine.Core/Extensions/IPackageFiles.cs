using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Extensions;

/// <summary>
/// An ecosystem's package files (code-reader.md, Package files): the project files, manifests and requirements files that
/// declare the packages a project takes from a feed and the other projects it builds with. Each is read into what it
/// declares, where it is written (<see cref="CodeGraph.Dependencies"/>), for the rules about packages and projects.
/// <para>
/// The engine reads every package file under the output folder whatever the Drift Scope says, except one git ignores (build
/// output such as a <c>dist</c> copy of a <c>package.json</c>, or a local environment), so a rule about packages placed on the
/// Root Folder covers every project of every language. It never builds, restores or installs anything.
/// </para>
/// </summary>
public interface IPackageFiles
{
    /// <summary>The ecosystem, as a failure names it: <c>NuGet</c>, <c>npm</c>, <c>Maven</c>, <c>PyPI</c>.</summary>
    string Name { get; }

    /// <summary>It reads the file, by its path.</summary>
    bool Reads(string path);

    /// <param name="root">The folder the files are under: the output folder, or the base's copy of it.</param>
    /// <param name="files">
    /// The package files it reads, relative to <paramref name="root"/>, with <c>/</c> separators, in order: every one the run
    /// has of its kind, so a dependency on another of them is a project reference (<see cref="DependencyNode.Kind"/>).
    /// </param>
    /// <param name="graph">
    /// The graph to add each file's dependencies to (<see cref="CodeGraph.Dependencies"/>), in the order written, even when
    /// it declares none; a file it can't read goes in <see cref="CodeGraph.Failures"/> instead.
    /// </param>
    void Read(string root, IReadOnlyList<string> files, CodeGraph graph);
}
