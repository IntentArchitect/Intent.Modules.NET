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
    /// Aggregate Boundaries: aggregates refer to each other by id. The Domain model gives the aggregates: a class owned through
    /// a composite association (whose owning end, the source, is of multiplicity 1) is part of its owner's aggregate, and a
    /// class nothing owns is an aggregate's root.
    /// <list type="bullet">
    /// <item>An entity's code holds no other aggregate's entity: a property or field of a Domain class's type (a collection of
    /// one included) that is another aggregate's class, whether the model draws it or not.</item>
    /// <item>Only an aggregate's root has a repository: a Domain Repository of a part is one too many.</item>
    /// </list>
    /// </summary>
    public sealed class AggregateBoundaries : IPolicyRule
    {
        public const string RuleTypeName = "Aggregate Boundaries";

        private const string Domain = "Domain";

        public string Id => "guardrails/aggregateBoundaries";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.Boundaries;

        public string Guidance(PolicyRuleElement rule) =>
            "Aggregates refer to each other by id: an entity here holds no other aggregate's entity, and only an aggregate's root has a repository.";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var classes = context.Elements(Domain).Where(x => x.SpecializationType == "Class").ToList();
            var files = rule.Files.ToHashSet(StringComparer.Ordinal);
            var violations = new List<RuleViolation>();
            foreach (var entity in classes)
            {
                if (context.TypeOf(Domain, entity) is not { } type || !files.Contains(type.At.File))
                {
                    continue;
                }

                var root = Root(entity);
                foreach (var member in type.Members.Where(x => x.Kind is "property" or "field" && x.Type is not null))
                {
                    var held = Item(member.Type!);
                    if (context.Code.TypeFor(held, type) is not { } heldType || context.ElementOf(heldType) is not ("Domain", { SpecializationType: "Class" } other))
                    {
                        continue;
                    }

                    var otherRoot = Root(other);
                    if (otherRoot.Id != root.Id)
                    {
                        violations.Add(new RuleViolation(member.At, $"{entity.Name}.{member.Name} {other.Name}",
                            $"`{type.Name}.{member.Name}` holds a `{heldType.Name}`, which is the `{otherRoot.Name}` aggregate's: refer to it by its id, and load it through that aggregate's repository where it is needed."));
                    }
                }
            }

            foreach (var repository in context.Elements(Domain).Where(x => x.SpecializationType == "Repository"))
            {
                if (repository.TypeReference?.Element is not IElement entity || Owner(entity) is null
                    || context.TypeOf(Domain, repository) is not { } code || !rule.Covers(code.At.File))
                {
                    continue;
                }

                var root = Root(entity);
                violations.Add(RuleViolation.Of(Domain, repository.Id, repository.Name, $"repository of {entity.Name}",
                    $"`{repository.Name}` is a repository of `{entity.Name}`, which is part of the `{root.Name}` aggregate: load and save it through `{root.Name}`'s repository, and remove this one."));
            }

            return violations;
        }

        /// <summary>A collection's item, else the type itself.</summary>
        private static TypeRefNode Item(TypeRefNode type) => type is { IsArray: false, Arguments: [var one] } ? one : type;

        /// <summary>What owns a class through a composite association: the source of one whose source end is of multiplicity 1.</summary>
        private static IElement? Owner(IElement entity) =>
            (entity.AssociatedElements ?? [])
                .FirstOrDefault(end => end.Association is { SpecializationType: "Association", SourceEnd.TypeReference: { IsNullable: false, IsCollection: false } } association
                                       && !IsTarget(association, end) && end.TypeReference?.Element is IElement owner && owner.Id != entity.Id)
                ?.TypeReference?.Element as IElement;

        /// <summary>The root of a class's aggregate: what owns it, and what owns that, up to what nothing owns.</summary>
        private static IElement Root(IElement entity)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal) { entity.Id };
            var root = entity;
            while (Owner(root) is { } owner && seen.Add(owner.Id))
            {
                root = owner;
            }

            return root;
        }

        private static bool IsTarget(IAssociation association, IAssociationEnd end) =>
            ReferenceEquals(association.TargetEnd, end) || association.TargetEnd?.Id == end.Id && association.SourceEnd?.Id != end.Id;
    }
}
