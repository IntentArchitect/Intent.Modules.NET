namespace Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;

/// <summary>What the ecosystems' package file readers share: paths relative to the folder read, and lines in a file's text.</summary>
internal static class PackageFile
{
    /// <summary>The folder a path is in, relative, with <c>/</c>; empty for one at the root.</summary>
    public static string FolderOf(string path) => Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";

    /// <summary>
    /// A path written relative to a folder (<c>../core</c> in <c>apps/web</c>), as a path relative to the root (<c>apps/core</c>),
    /// with <c>/</c>. A path that leaves the root stays relative to it, <c>..</c> and all.
    /// </summary>
    public static string Resolve(string root, string folder, string written)
    {
        var full = Path.GetFullPath(Path.Combine(root, folder.Replace('/', Path.DirectorySeparatorChar), written.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar)));
        return Path.GetRelativePath(Path.GetFullPath(root), full).Replace('\\', '/').TrimEnd('/');
    }

    /// <summary>The project a folder holds, as a dependency on it names it: the first of the package files given in it, else the folder.</summary>
    public static string ProjectIn(string folder, IReadOnlyCollection<string> files, params string[] names)
    {
        foreach (var name in names)
        {
            var path = folder is "" or "." ? name : $"{folder}/{name}";
            if (files.Contains(path))
            {
                return path;
            }
        }

        return folder;
    }

    /// <summary>The offset each line of a text starts at, for <see cref="LineAt"/>.</summary>
    public static int[] LineStarts(string text)
    {
        var starts = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                starts.Add(i + 1);
            }
        }

        return starts.ToArray();
    }

    /// <summary>The 1-based line an offset is on.</summary>
    public static int LineAt(int[] starts, int offset)
    {
        var index = Array.BinarySearch(starts, offset);
        return (index >= 0 ? index : ~index - 1) + 1;
    }

    /// <summary>A file's text without a byte order mark.</summary>
    public static string ReadText(string root, string path) => File.ReadAllText(Path.Combine(root, path)).TrimStart('﻿');
}
