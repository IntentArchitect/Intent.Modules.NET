using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks;

namespace Intent.Modules.Common.DriftEngine.Migrations
{
    /// <summary>
    /// Where the code declares each type, read by the engine's stock languages as a run reads it, so the conversion can put
    /// an exception under the rule whose folder holds the type it names. Only the folders the rules are placed on are read.
    /// </summary>
    internal sealed class DeclaringCode
    {
        private readonly CodeGraph _graph;

        private DeclaringCode(CodeGraph graph) => _graph = graph;

        /// <param name="root">The application's output folder.</param>
        /// <param name="folders">The folders to read, relative to <paramref name="root"/>, with <c>/</c> separators; empty for all of it.</param>
        /// <returns>Null when the code can't be read; the conversion then puts each exception under every rule of its kind.</returns>
        public static DeclaringCode Read(string root, IEnumerable<string> folders, ICollection<string> log)
        {
            if (root == null || !Directory.Exists(root))
            {
                return null;
            }

            try
            {
                var files = folders.Distinct(StringComparer.OrdinalIgnoreCase)
                    .Select(x => Path.Combine(root, x))
                    .Where(Directory.Exists)
                    .SelectMany(x => Directory.EnumerateFiles(x, "*", SearchOption.AllDirectories))
                    .Select(x => Path.GetRelativePath(root, x).Replace('\\', '/'))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToList();
                var graph = new CodeGraph();
                // A framework's language reads a file only where other code claims it; reading by extension finds the types.
                foreach (var language in StockExtensions.All.SelectMany(x => x.Languages).Where(x => x is not IClaimingLanguage))
                {
                    var own = files.Where(language.Reads).ToList();
                    if (own.Count > 0)
                    {
                        language.Read(root, own, graph, CancellationToken.None);
                    }
                }

                return new DeclaringCode(graph);
            }
            catch (Exception e)
            {
                log.Add($"Warning: the code couldn't be read to place the exceptions ({e.GetType().Name}: {e.Message}), so each is under every rule of its kind.");
                return null;
            }
        }

        /// <summary>The files, relative to the output folder, that declare a type of the name.</summary>
        public IReadOnlyList<string> FilesDeclaring(string name) => _graph.TypesNamed(name).SelectMany(x => x.Files).Distinct(StringComparer.Ordinal).ToList();
    }
}
