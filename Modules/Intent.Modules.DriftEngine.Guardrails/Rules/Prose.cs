using System.Collections.Generic;
using System.Linq;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>Wording shared by the rules' guidance sentences (<c>IPolicyRule.Guidance</c>) and findings.</summary>
    internal static class Prose
    {
        /// <summary>Items joined as prose: <c>a, b and c</c>, or with <c>or</c>.</summary>
        public static string List(IEnumerable<string> items, string conjunction = "and")
        {
            var list = items.ToList();
            return list.Count <= 1 ? string.Concat(list) : $"{string.Join(", ", list.Take(list.Count - 1))} {conjunction} {list[^1]}";
        }

        /// <summary>Each item in code quotes.</summary>
        public static IEnumerable<string> Quoted(IEnumerable<string> items) => items.Select(x => $"`{x}`");

        /// <summary>A name in code quotes, or as written when it reads as prose (has a space).</summary>
        public static string Code(string text) => text.Contains(' ') ? text : $"`{text}`";

        /// <summary>Things of one kind, as prose: "the `X` namespace", "the `X` and `Y` namespaces".</summary>
        public static string The(IReadOnlyList<string> names, string kind) =>
            $"the {List(Quoted(names))} {kind}{(names.Count == 1 ? "" : "s")}";
    }
}
