#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Layer (guardrails plan, decision 24): a design rule placed on the folder or project whose code is the Layer, with a May
    /// Depend On association to each Layer that code may use. Its code may use its own Layer's code, the Layers it May Depend
    /// On, and code under no Layer (a library's, unlayered code), in whichever language it is written.
    /// <list type="bullet">
    /// <item>A file is the deepest covering Layer's, the later in model order of two in one folder, so a Layer inside another
    /// (an API project's <c>Application</c> folder) owns its own files.</item>
    /// <item>Code uses another Layer where an import reaches its code: the file a module import resolves to (TypeScript,
    /// Python), the type a type import names (<c>using static</c>, an alias, Java's single-type import), or the files that
    /// declare an imported namespace. A namespace its own Layer declares too is its own.</item>
    /// <item>Or where a name is written qualified by a namespace another Layer declares, unless an import of that namespace
    /// already answers for it.</item>
    /// <item>Or where its project's package file references a project in another Layer.</item>
    /// </list>
    /// A Layer that owns no code says so, as it checks nothing.
    /// </summary>
    public sealed class Layers : IPolicyRule
    {
        public const string RuleTypeName = "Layer";

        public const string MayDependOn = "May Depend On";

        public string Id => "guardrails/layer";

        public string RuleType => RuleTypeName;

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var layers = context.Rules(RuleTypeName);
            var code = context.Code;
            var owners = new Dictionary<string, PolicyRuleElement?>(StringComparer.Ordinal);
            PolicyRuleElement? OwnerOf(string path) => owners.TryGetValue(path, out var known) ? known : owners[path] = layers
                .Where(x => x.Covers(path))
                .OrderByDescending(x => x.Folder.Length)
                .ThenByDescending(x => x.Order)
                .FirstOrDefault();
            bool Mine(string path) => OwnerOf(path)?.Id == rule.Id;

            var allowed = Allowed(rule.Element);
            var declaring = code.Files.SelectMany(x => x.Namespaces.Select(ns => (Namespace: ns, File: x.Path)))
                .GroupBy(x => x.Namespace, StringComparer.Ordinal)
                .ToDictionary(x => x.Key, x => x.Select(y => y.File).ToList(), StringComparer.Ordinal);

            // The Layer a use of these files breaks: none where they are its own, an allowed Layer's or no Layer's.
            PolicyRuleElement? Breaks(IEnumerable<string> files)
            {
                var reached = files.Select(OwnerOf).OfType<PolicyRuleElement>().GroupBy(x => x.Id).Select(x => x.First()).ToList();
                return reached.Count == 0 || reached.Any(x => x.Id == rule.Id || allowed.Contains(x.Id))
                    ? null
                    : reached.OrderBy(x => x.Name, StringComparer.Ordinal).First();
            }

            var violations = new List<RuleViolation>();
            var files = rule.Files.Where(Mine).ToHashSet(StringComparer.Ordinal);
            foreach (var file in code.Files.Where(x => files.Contains(x.Path)))
            {
                foreach (var import in file.Imports)
                {
                    if (Breaks(Reached(code, declaring, import)) is { } other)
                    {
                        violations.Add(new RuleViolation(import.At, $"{other.Name} {import.Target}", Message($"`{import.Text}`", rule, other)));
                    }
                }

                var aliases = file.Imports.Where(x => x.Alias is not null).Select(x => x.Alias!).ToHashSet(StringComparer.Ordinal);
                var imported = file.Imports.Select(x => x.Target).ToHashSet(StringComparer.Ordinal);
                foreach (var reference in file.References)
                {
                    // A name an alias qualifies, or one qualified by a namespace the file imports, is the import's finding.
                    var dot = reference.Text.IndexOf('.');
                    if (dot < 0 || aliases.Contains(reference.Text[..dot]) || Namespace(declaring, reference.Text) is not { } ns || imported.Contains(ns))
                    {
                        continue;
                    }

                    if (Breaks(declaring[ns]) is { } other)
                    {
                        violations.Add(new RuleViolation(reference.At, $"{other.Name} {ns}", Message($"`{reference.Text}`", rule, other)));
                    }
                }
            }

            var packageFiles = code.Dependencies.Keys.Where(x => rule.Covers(x) && Mine(x)).OrderBy(x => x, StringComparer.Ordinal).ToList();
            foreach (var packageFile in packageFiles)
            {
                foreach (var dependency in code.Dependencies[packageFile].Where(x => x.Kind == "project"))
                {
                    if (Breaks([dependency.Name]) is { } other)
                    {
                        violations.Add(new RuleViolation(dependency.At, $"{other.Name} {dependency.Name}",
                            Message($"`{packageFile}`'s reference to the project `{dependency.Name}`", rule, other)));
                    }
                }
            }

            if (files.Count == 0 && packageFiles.Count == 0)
            {
                throw new ArgumentException(
                    $"it owns no code the Drift Scope reads under `{(rule.Folder.Length == 0 ? "the output folder" : rule.Folder)}`, so nothing is checked. Put it on the folder or project that holds the Layer's code, or read that code in the Drift Scope");
            }

            return violations;
        }

        /// <summary>The Layers a Layer May Depend On, by id: the targets of the associations it is the source of.</summary>
        private static HashSet<string> Allowed(IElement layer) =>
            (layer.AssociatedElements ?? [])
                .Where(x => x.Association is { SpecializationType: MayDependOn } association && IsTarget(association, x))
                .Select(x => x.TypeReference?.Element?.Id)
                .OfType<string>()
                .ToHashSet(StringComparer.Ordinal);

        private static bool IsTarget(IAssociation association, IAssociationEnd end) =>
            ReferenceEquals(association.TargetEnd, end) || association.TargetEnd?.Id == end.Id && association.SourceEnd?.Id != end.Id;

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

        private static string Message(string written, PolicyRuleElement layer, PolicyRuleElement other) =>
            $"{written} uses the `{other.Name}` Layer's code, and the `{layer.Name}` Layer may not depend on `{other.Name}`: move the code that needs it into a Layer that may, or depend on an abstraction in a Layer this one may use. A May Depend On from `{layer.Name}` to `{other.Name}` changes the architecture, so ask before adding one.";
    }
}
