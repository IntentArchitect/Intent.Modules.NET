#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Modules.Common.DriftEngine;
using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Where some files use other code, in whichever language, as Layer and Slices read it: an import that reaches it (the
    /// file a module import resolves to, the type a type import names, the files that declare an imported namespace), a name
    /// written qualified by a namespace it declares that no import of the file answers for, and a package file's reference
    /// to a project.
    /// </summary>
    internal static class CodeUses
    {
        /// <summary>A use of code a rule says the files may not use.</summary>
        /// <param name="Written">What the code writes, as a finding quotes it: <c>`using Shop.Infrastructure;`</c>.</param>
        /// <param name="Target">What it names, for the violation's key: the namespace, module or project.</param>
        public sealed record Use<T>(Span At, string Written, string Target, T Other);

        /// <param name="files">The files whose uses are read.</param>
        /// <param name="packageFiles">The package files whose project references are read.</param>
        /// <param name="breaks">What a use of these files breaks, or null where it may use them.</param>
        public static IReadOnlyList<Use<T>> Of<T>(CodeGraph code, IReadOnlySet<string> files, IEnumerable<string> packageFiles, Func<IReadOnlyList<string>, T?> breaks)
            where T : class
        {
            var declaring = code.Files.SelectMany(x => x.Namespaces.Select(ns => (Namespace: ns, File: x.Path)))
                .GroupBy(x => x.Namespace, StringComparer.Ordinal)
                .ToDictionary(x => x.Key, x => x.Select(y => y.File).ToList(), StringComparer.Ordinal);
            var uses = new List<Use<T>>();
            foreach (var file in code.Files.Where(x => files.Contains(x.Path)))
            {
                foreach (var import in file.Imports)
                {
                    if (breaks(Reached(code, declaring, import).ToList()) is { } other)
                    {
                        uses.Add(new Use<T>(import.At, $"`{import.Text}`", import.Target, other));
                    }
                }

                var aliases = file.Imports.Where(x => x.Alias is not null).Select(x => x.Alias!).ToHashSet(StringComparer.Ordinal);
                var imported = file.Imports.Select(x => x.Target).ToHashSet(StringComparer.Ordinal);
                foreach (var reference in file.References)
                {
                    // A name an alias qualifies, or one qualified by a namespace the file imports, is the import's use.
                    var dot = reference.Text.IndexOf('.');
                    if (dot < 0 || aliases.Contains(reference.Text[..dot]) || Namespace(declaring, reference.Text) is not { } ns || imported.Contains(ns))
                    {
                        continue;
                    }

                    if (breaks(declaring[ns]) is { } other)
                    {
                        uses.Add(new Use<T>(reference.At, $"`{reference.Text}`", ns, other));
                    }
                }
            }

            foreach (var packageFile in packageFiles.OrderBy(x => x, StringComparer.Ordinal))
            {
                foreach (var dependency in code.Dependencies[packageFile].Where(x => x.Kind == "project"))
                {
                    if (breaks([dependency.Name]) is { } other)
                    {
                        uses.Add(new Use<T>(dependency.At, $"`{packageFile}`'s reference to the project `{dependency.Name}`", dependency.Name, other));
                    }
                }
            }

            return uses;
        }

        /// <summary>
        /// The in-scope files an import reaches: the file its module resolves to; the type it names; the files declaring the
        /// namespace it imports, or, for a type the graph doesn't hold, the namespace it is in. None for a library's.
        /// </summary>
        private static IEnumerable<string> Reached(CodeGraph code, IReadOnlyDictionary<string, List<string>> declaring, ImportNode import)
        {
            if (import.File is { } file)
            {
                return [file];
            }

            if (code.TypeOf(import) is { } type)
            {
                return type.Files;
            }

            if (declaring.TryGetValue(import.Target, out var files))
            {
                return files;
            }

            var dot = import.Target.LastIndexOf('.');
            return dot > 0 && !import.Wildcard && declaring.TryGetValue(import.Target[..dot], out var parent) ? parent : [];
        }

        /// <summary>The longest namespace some file declares that a name is written inside: <c>Shop.Infrastructure</c> for <c>Shop.Infrastructure.Context.Save</c>.</summary>
        private static string? Namespace(IReadOnlyDictionary<string, List<string>> declaring, string text)
        {
            for (var end = text.LastIndexOf('.'); end > 0; end = text.LastIndexOf('.', end - 1))
            {
                if (declaring.ContainsKey(text[..end]))
                {
                    return text[..end];
                }
            }

            return null;
        }
    }
}
