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

        public string? Theme => Themes.Boundaries;

        /// <summary>Each Layer element's code is an area of the code, inside the Layer whose folder holds its own.</summary>
        public bool IsLayer => true;

        /// <summary>The Layers it May Depend On, by id.</summary>
        public IEnumerable<string> MayUse(PolicyRuleElement rule) => MayDependOnTargets(rule.Element).Distinct(StringComparer.Ordinal);

        public string? Guidance(PolicyRuleElement rule)
        {
            var allowed = (rule.Element.AssociatedElements ?? [])
                .Where(x => x.Association is { SpecializationType: MayDependOn } association && IsTarget(association, x))
                .Select(x => x.TypeReference?.Element?.Name)
                .OfType<string>()
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToList();
            return allowed.Count == 0
                ? "Code here may use only code in this Layer or in no Layer."
                : $"Code here may use only code in this Layer, in {Prose.The(allowed, "Layer")} or in no Layer.";
        }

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

            // The Layer a use of these files breaks: none where they are its own, an allowed Layer's or no Layer's.
            PolicyRuleElement? Breaks(IEnumerable<string> files)
            {
                var reached = files.Select(OwnerOf).OfType<PolicyRuleElement>().GroupBy(x => x.Id).Select(x => x.First()).ToList();
                return reached.Count == 0 || reached.Any(x => x.Id == rule.Id || allowed.Contains(x.Id))
                    ? null
                    : reached.OrderBy(x => x.Name, StringComparer.Ordinal).First();
            }

            var files = rule.Files.Where(Mine).ToHashSet(StringComparer.Ordinal);
            var packageFiles = code.Dependencies.Keys.Where(x => rule.Covers(x) && Mine(x)).ToList();
            var violations = CodeUses.Of(code, files, packageFiles, Breaks)
                .Select(x => new RuleViolation(x.At, $"{x.Other.Name} {x.Target}", Message(x.Written, rule, x.Other)) { FromLayer = rule.Id, ToLayer = x.Other.Id })
                .ToList();

            if (files.Count == 0 && packageFiles.Count == 0)
            {
                throw new ArgumentException(
                    $"it owns no code the Drift Scope reads under `{(rule.Folder.Length == 0 ? "the output folder" : rule.Folder)}`, so nothing is checked. Put it on the folder or project that holds the Layer's code, or read that code in the Drift Scope");
            }

            return violations;
        }

        /// <summary>The Layers a Layer May Depend On, by id: the targets of the associations it is the source of.</summary>
        private static HashSet<string> Allowed(IElement layer) => MayDependOnTargets(layer).ToHashSet(StringComparer.Ordinal);

        /// <summary>The targets of the May Depend On associations a Layer is the source of, by id, in model order.</summary>
        private static IEnumerable<string> MayDependOnTargets(IElement layer) =>
            (layer.AssociatedElements ?? [])
                .Where(x => x.Association is { SpecializationType: MayDependOn } association && IsTarget(association, x))
                .Select(x => x.TypeReference?.Element?.Id)
                .OfType<string>();

        private static bool IsTarget(IAssociation association, IAssociationEnd end) =>
            ReferenceEquals(association.TargetEnd, end) || association.TargetEnd?.Id == end.Id && association.SourceEnd?.Id != end.Id;

        private static string Message(string written, PolicyRuleElement layer, PolicyRuleElement other) =>
            $"{written} uses the `{other.Name}` Layer's code, and the `{layer.Name}` Layer may not depend on `{other.Name}`: move the code that needs it into a Layer that may, or depend on an abstraction in a Layer this one may use. A May Depend On from `{layer.Name}` to `{other.Name}` changes the architecture, so ask before adding one.";
    }
}
