#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// The types a Naming and Placement or Required Shape rule is about, from its settings: those named like a pattern
    /// (<c>Types Named</c>, <c>*Handler</c>), deriving from or implementing a type (<c>Types Deriving From</c>), or carrying an
    /// attribute, annotation or decorator (<c>Types Carrying</c>). A type must match every setting given, in any language. A
    /// file's own top-level code (a TypeScript or Python module) is no type.
    /// </summary>
    internal sealed class TypePick
    {
        private readonly IReadOnlyList<Regex> _named;
        private readonly IReadOnlyList<string> _derivingFrom;
        private readonly IReadOnlyList<string> _carrying;

        private TypePick(IReadOnlyList<string> named, IReadOnlyList<string> derivingFrom, IReadOnlyList<string> carrying)
        {
            Named = named;
            _named = named.Select(Wildcard).ToList();
            _derivingFrom = derivingFrom.Select(Bare).ToList();
            _carrying = carrying.Select(Bare).Select(x => x.TrimStart('@')).ToList();
        }

        public IReadOnlyList<string> Named { get; }

        public static TypePick Of(PolicyRuleElement rule)
        {
            var pick = new TypePick(rule.Lines("Types Named"), rule.Lines("Types Deriving From"), rule.Lines("Types Carrying"));
            return pick;
        }

        /// <summary>It picks some types: at least one setting is given.</summary>
        public bool PicksAny => _named.Count + _derivingFrom.Count + _carrying.Count > 0;

        /// <summary>The types it picks, declared in the files given.</summary>
        public IEnumerable<TypeNode> In(CodeGraph code, IReadOnlySet<string> files) =>
            code.Types.Where(x => x.Kind != "module" && files.Contains(x.At.File) && Picks(code, x));

        /// <summary>
        /// What it picks, as prose: "Types named `*Handler`", "Types deriving from `ControllerBase`", or "All types" when it
        /// picks every type (Types Named <c>*</c>).
        /// </summary>
        public string Describe(PolicyRuleElement rule)
        {
            var parts = new List<string>();
            var named = rule.Lines("Types Named");
            var deriving = rule.Lines("Types Deriving From");
            var carrying = rule.Lines("Types Carrying");
            if (named.Count > 0 && !named.Any(MatchesAll))
            {
                parts.Add($"named {Prose.List(Prose.Quoted(named), "or")}");
            }

            if (deriving.Count > 0)
            {
                parts.Add($"deriving from {Prose.List(Prose.Quoted(deriving), "or")}");
            }

            if (carrying.Count > 0)
            {
                parts.Add($"carrying {Prose.List(Prose.Quoted(carrying), "or")}");
            }

            return parts.Count == 0 ? "All types" : $"Types {Prose.List(parts)}";
        }

        /// <summary>
        /// A finding's subject, with why the type is picked: "`X` derives from `IRequestHandler`, so it", "`X` is named like
        /// `*Dto`, so it", or "`X`" alone when the rule picks every type.
        /// </summary>
        public string Subject(CodeGraph code, TypeNode type)
        {
            var why = _derivingFrom.FirstOrDefault(x => DerivesFrom(code, type, [x])) is { } based ? $"derives from `{based}`"
                : _carrying.FirstOrDefault(x => Carries(type, [x])) is { } carried ? $"carries `{carried}`"
                : Named.Count == 0 || Named.Any(MatchesAll) ? null
                : $"is named like {Prose.List(Prose.Quoted(Named), "or")}";
            return why is null ? $"`{type.Name}`" : $"`{type.Name}` {why}, so it";
        }

        /// <summary>A name pattern every name matches: <c>*</c>.</summary>
        private static bool MatchesAll(string pattern) => pattern.Trim().Trim('*').Length == 0;

        private bool Picks(CodeGraph code, TypeNode type) =>
            (_named.Count == 0 || _named.Any(x => x.IsMatch(type.Name)))
            && (_derivingFrom.Count == 0 || DerivesFrom(code, type, _derivingFrom))
            && (_carrying.Count == 0 || Carries(type, _carrying));

        /// <summary>
        /// The type derives from or implements one of the names, directly or through its bases: a name with a dot is matched
        /// whole (<c>Shop.Domain.Entity</c>), one without by the last part of what it derives from (<c>Entity</c>).
        /// </summary>
        public static bool DerivesFrom(CodeGraph code, TypeNode type, IEnumerable<string> names)
        {
            var supertypes = code.Supertypes(type);
            return names.Select(Bare).Any(name => supertypes.Any(x => Matches(x, name)));
        }

        /// <summary>The type carries an attribute, annotation or decorator of one of the names, with or without C#'s <c>Attribute</c> suffix.</summary>
        public static bool Carries(TypeNode type, IEnumerable<string> names) =>
            names.Select(x => Bare(x).TrimStart('@')).Any(name => type.Attributes.Any(a => Matches(a.Name, name) || Matches(a.Name + "Attribute", name) || Matches(a.Name, name + "Attribute")));

        /// <summary>A file's path matches a glob relative to the rule's folder.</summary>
        public static bool Under(PolicyRuleElement rule, string path, IReadOnlyList<string> globs)
        {
            var relative = rule.Folder.Length == 0 ? path : path.StartsWith(rule.Folder + "/", StringComparison.OrdinalIgnoreCase) ? path[(rule.Folder.Length + 1)..] : null;
            return relative is not null && CodeScope.GlobMatches(globs, relative);
        }

        /// <summary>A name pattern with <c>*</c> for any run of characters.</summary>
        public static Regex Wildcard(string pattern) =>
            new($"^{Regex.Escape(pattern.Trim()).Replace("\\*", ".*")}$", RegexOptions.CultureInvariant);

        private static bool Matches(string written, string name) =>
            string.Equals(written, name, StringComparison.Ordinal)
            || !name.Contains('.') && string.Equals(written[(written.LastIndexOf('.') + 1)..], name, StringComparison.Ordinal);

        /// <summary>A name without generic arguments or whitespace: <c>IRequestHandler</c> for <c>IRequestHandler&lt;,&gt;</c>.</summary>
        private static string Bare(string name)
        {
            var trimmed = Regex.Replace(name, @"\s+", "");
            var generic = trimmed.IndexOfAny(['<', '[']);
            return generic > 0 ? trimmed[..generic] : trimmed;
        }
    }
}
