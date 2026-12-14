namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// A framework that puts modules' exports in scope with no import, as unimport does behind Nuxt and
/// <c>unplugin-auto-import</c>: the TypeScript reader binds each name a file uses that such a module exports as an import of it
/// (<c>TypeScriptReader.AutoImports</c>), so every stock reader sees the use as it sees an import.
/// </summary>
internal interface IAutoImports
{
    /// <summary>What <paramref name="module"/> exports is in scope in <paramref name="user"/> with no import.</summary>
    bool AutoImports(string module, string user);

    /// <summary>Names the framework imports from one file only, each name and that file.</summary>
    IReadOnlyDictionary<string, string> Presets { get; }

    /// <summary>A Vue template sees them as its script does.</summary>
    bool InTemplates { get; }
}
