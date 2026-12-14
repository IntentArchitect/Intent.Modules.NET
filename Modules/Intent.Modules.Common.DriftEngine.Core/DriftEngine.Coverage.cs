using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Intent.Exceptions;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// Coverage of the model (vocabulary.md, R6, R7, R32): nothing modelled is skipped silently. Each designer's element types,
/// applied stereotypes, stereotype properties set away from their defaults and association types are read by some pack's
/// vocabulary, some extension's code (its claims, or what it declares it reads), or declared non-checkable with a reason.
/// Anything else is an <c>engine/noVocabulary</c> error, once per element and feature.
/// </summary>
public sealed partial class DriftEngine
{
    private const string NoVocabulary = "engine/noVocabulary";

    /// <summary>The vocabulary key of non-claims that hold in every designer.</summary>
    private const string EveryDesigner = "*";

    // Expressions quote with ', which the default encoder writes as '.
    private static readonly System.Text.Json.JsonSerializerOptions Unescaped = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly Regex StereotypeExpression = new(@"(?<fn>hasStereotype|stereotype|enclosing)\('(?<name>[^']+)'\)(?:\.(?<property>[A-Za-z_]\w*)|\['(?<quoted>[^']+)'\])?", RegexOptions.Compiled);

    /// <summary>An expression reading an element's children of a type, such as an index's columns.</summary>
    private static readonly Regex ChildrenExpression = new(@"children\('(?<type>[^']+)'\)", RegexOptions.Compiled);

    /// <summary>An expression reading an element's links of a type, such as its Generalization.</summary>
    private static readonly Regex AssociationsExpression = new(@"associations\('(?<type>[^']+)'\)", RegexOptions.Compiled);

    /// <summary>Kinds that read an element's children of a type, besides the element they are claimed on.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> ChildReads = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["operation.parameters"] = ["Parameter"]
    };

    /// <summary>The engine's own configuration on the Codebase Structure designer, which it reads itself.</summary>
    private static readonly string[] EngineStereotypes = ["Drift Scope", RuleModel.DriftCheck, RuleModel.RuleExceptionType];

    /// <summary>What a stereotype read on anything is read on: another value's, an enclosing folder's or package's.</summary>
    private const string Anywhere = "*";

    /// <summary>What a designer's features are read through, or declared non-checkable by.</summary>
    private sealed class DesignerReads
    {
        public HashSet<string> Elements { get; } = new(StringComparer.Ordinal);

        public HashSet<string> Associations { get; } = new(StringComparer.Ordinal);

        /// <summary>
        /// Each stereotype read, by the element or package type it is read on (<see cref="Anywhere"/> for any), with the
        /// properties read by name; null when all of them are.
        /// </summary>
        public Dictionary<(string On, string Name), HashSet<string>?> Stereotypes { get; } = [];

        public bool Any => Elements.Count > 0 || Associations.Count > 0 || Stereotypes.Count > 0;

        public void Stereotype(string name, string? property, string on = Anywhere)
        {
            if (Stereotypes.TryGetValue((on, name), out var properties))
            {
                if (properties is not null && property is not null)
                {
                    properties.Add(property);
                }
                else if (property is null)
                {
                    Stereotypes[(on, name)] = null;
                }

                return;
            }

            Stereotypes[(on, name)] = property is null ? null : new HashSet<string>(StringComparer.Ordinal) { property };
        }

        /// <summary>
        /// Whether the stereotype is read on an owner of the type (on anything, for a null type), and the properties read:
        /// those read on the type and on anything; null when all of them are.
        /// </summary>
        public bool Read(string name, string? on, out HashSet<string>? properties)
        {
            properties = new HashSet<string>(StringComparer.Ordinal);
            var found = false;
            foreach (var ((type, stereotype), read) in Stereotypes)
            {
                if (stereotype != name || on is not null && type != on && type != Anywhere)
                {
                    continue;
                }

                found = true;
                if (read is null)
                {
                    properties = null;
                    return true;
                }

                properties?.UnionWith(read);
            }

            return found;
        }
    }

    /// <summary>A non-claim in use: the feature, its reason and who declared it, with how many elements it covers.</summary>
    private sealed record NonClaim(string Designer, string Feature, string Reason, string DeclaredBy)
    {
        public int Uses { get; set; }
    }

    private IEnumerable<Finding> Unread()
    {
        var findings = new List<Finding>();
        var nonClaims = NonClaims();
        foreach (var designer in _input.Designers.Keys)
        {
            var elements = Elements(designer);
            var packages = Packages(designer);
            var reads = ReadsOf(designer);
            if (!reads.Any)
            {
                // A designer no pack or extension reads at all is one finding, not one per element (R7), unless one declares it
                // non-checkable. A non-claim only explains what nothing reads, so a pack that reads the designer overrides it.
                if (nonClaims.FirstOrDefault(x => x.Designer == designer && x.Feature == "") is { } designerNonClaim)
                {
                    designerNonClaim.Uses += elements.Count;
                }
                else if (elements.Count > 0)
                {
                    findings.Add(new Finding(NoVocabulary, designer, "ModelCode", "error",
                        $"The {designer} designer has {elements.Count} elements, and no installed pack or extension says what any of them states in code, so none of it is checked. Install the module whose extension reads the {designer} designer, or declare it non-checkable with a reason.",
                        new Anchor(Text: designer)));
                }

                continue;
            }

            // A non-claim declared for every designer (vocabulary key *) covers a feature wherever it is applied, such as a
            // language's own stereotype that any designer's elements may carry.
            NonClaim? Covered(string feature) => nonClaims.FirstOrDefault(x => x.Designer == designer && x.Feature == feature)
                                                 ?? nonClaims.FirstOrDefault(x => x.Designer == EveryDesigner && x.Feature == feature && feature.Length > 0);

            foreach (var package in packages)
            {
                findings.AddRange(UnreadStereotypes(designer, package, $"Package `{package.Name}`", new Anchor(Text: $"{designer} package {package.Name}"), reads, Covered));
            }

            foreach (var element in elements)
            {
                if (!reads.Elements.Contains(element.SpecializationType))
                {
                    if (Covered($"element:{element.SpecializationType}") is { } nonClaim)
                    {
                        nonClaim.Uses++;
                    }
                    else
                    {
                        var type = element.SpecializationType;
                        findings.Add(Unread(designer,
                            new UnreadCause($"element:{type}", "", $"`{element.Name}`", n => $"{n} {Plural(type)} aren't checked", $"no pack says what {Article(type)} {type} states in code."),
                            $"`{element.Name}` is a {type}, and no pack says what a {type} states in code, so it isn't checked. Add vocabulary for it, or declare it non-checkable with a reason.",
                            new Anchor(Element: element.Id)));
                    }

                    // An element nothing reads isn't reported again for its stereotypes and links.
                    continue;
                }

                findings.AddRange(UnreadStereotypes(designer, element, $"`{element.Name}`", new Anchor(Element: element.Id), reads, Covered));

                // A rule element's links are its rule's to read, as a Layer reads its May Depend On to the Layers it may use.
                if (designer == CodebaseStructure && _ruleTypes.Contains(element.SpecializationType))
                {
                    continue;
                }

                foreach (var end in Ends(element).Where(IsTargetEnd).DistinctBy(x => x.Id))
                {
                    var association = end.Association!.SpecializationType;
                    if (reads.Associations.Contains(association))
                    {
                        // A read link's ends carry stereotypes of their own, such as an index on a navigation.
                        foreach (var side in new[] { end.Association.SourceEnd, end }.OfType<IAssociationEnd>())
                        {
                            findings.AddRange(UnreadStereotypes(designer, side, $"`{element.Name}`'s {association} to `{end.TypeReference.Target()?.Name ?? end.Name}`", new Anchor(Element: end.Id), reads, Covered));
                        }

                        continue;
                    }

                    if (Covered($"association:{association}") is { } nonClaim)
                    {
                        nonClaim.Uses++;
                        continue;
                    }

                    var link = $"`{element.Name}`'s {association} to `{end.TypeReference.Target()?.Name ?? end.Name}`";
                    findings.Add(Unread(designer,
                        new UnreadCause($"association:{association}", "", link, n => $"{n} {association} links aren't checked", $"no pack says what {Article(association)} {association} states in code."),
                        $"{link}: no pack says what a {association} states in code, so it isn't checked. Add vocabulary for it, or declare it non-checkable with a reason.",
                        new Anchor(Element: end.Id)));
                }
            }
        }

        // One finding per feature nothing reads, not one per element that has it (DriftEngine.Grouping.cs).
        findings = GroupedUnread(findings);

        // Each non-claim in use is listed in the Software Factory log, so a reviewer sees what isn't checked and why (R32).
        findings.AddRange(nonClaims.Where(x => x.Uses > 0).Select(x => new Finding("scope/coverage", ScopeArea, "ModelCode", "info",
            $"Not checked: {(x.Designer == EveryDesigner ? "every designer's" : $"the {x.Designer} designer's")} {Describe(x.Feature)} ({x.Uses} in the model). {x.Reason} (declared by {x.DeclaredBy})",
            new Anchor(Text: x.Designer == EveryDesigner ? "every designer" : x.Designer))));
        return findings;
    }

    private static string Describe(string feature) => feature switch
    {
        "" => "content",
        _ when feature.StartsWith("element:", StringComparison.Ordinal) => $"{feature["element:".Length..]} elements",
        _ when feature.StartsWith("association:", StringComparison.Ordinal) => $"{feature["association:".Length..]} links",
        _ when feature.StartsWith("stereotype:", StringComparison.Ordinal) => $"{feature["stereotype:".Length..].Replace("/", " stereotype's ")}{(feature.Contains('/') ? " property" : " stereotype")}",
        _ => feature
    };

    private IEnumerable<Finding> UnreadStereotypes(string designer, IHasStereotypes owner, string display, Anchor subject, DesignerReads reads,
        Func<string, NonClaim?> covered)
    {
        // A stereotype is read on the element types whose vocabulary reads it, so a Command's Secured isn't read because an
        // Operation's is. A package's is read on its type; an association end's on any.
        var on = owner switch
        {
            IAssociationEnd => null,
            IElement element => element.SpecializationType,
            IPackage package => package.SpecializationType,
            _ => null
        };
        foreach (var stereotype in owner.Stereotypes ?? [])
        {
            if (!reads.Read(stereotype.Name, on, out var properties))
            {
                // A pack that reads the stereotype overrides another's non-claim for it, as for an element or a link.
                if (covered($"stereotype:{stereotype.Name}") is { } whole)
                {
                    whole.Uses++;
                    continue;
                }

                // A stereotype the designer applies by itself states nothing by being there: only its properties set away from
                // their defaults do, each its own finding below (a Domain Service's Service Registration Settings, its scope left
                // empty, says nothing).
                if (!AppliedByDesigner(stereotype))
                {
                    // Read on other types only, it is named with the type it isn't read on.
                    var applied = stereotype.Name;
                    yield return on is not null && reads.Read(applied, null, out _)
                        ? Unread(designer,
                            new UnreadCause($"stereotype:{applied}", on, display, n => $"The `{applied}` stereotype isn't checked on {n} {Plural(on)}",
                                $"packs read it on other element types, but none says what it states on {Article(on)} {on} in code."),
                            $"{display}'s `{applied}` stereotype: packs read it on other element types, but none says what it states on {Article(on)} {on} in code, so it isn't checked. Add vocabulary for it, or declare it non-checkable with a reason.",
                            subject)
                        : Unread(designer,
                            new UnreadCause($"stereotype:{applied}", "", display, n => $"The `{applied}` stereotype isn't checked on {n} elements", "no pack says what it states in code."),
                            $"{display}'s `{applied}` stereotype: no pack says what it states in code, so it isn't checked. Add vocabulary for it, or declare it non-checkable with a reason.",
                            subject);
                    continue;
                }

                properties = [];
            }

            if (properties is null)
            {
                continue;
            }

            foreach (var (name, value) in SetProperties(stereotype))
            {
                if (properties.Contains(name))
                {
                    continue;
                }

                if (covered($"stereotype:{stereotype.Name}/{name}") is { } nonClaim)
                {
                    nonClaim.Uses++;
                    continue;
                }

                var (stereotypeName, property) = (stereotype.Name, name);
                yield return Unread(designer,
                    new UnreadCause($"stereotype:{stereotypeName}/{property}", "", display, n => $"`{stereotypeName}` {property} is set on {n} elements and isn't checked", "no pack says what it states in code."),
                    $"{display}'s `{stereotype.Name}` {name} is `{value}`, and no pack says what it states in code, so it isn't checked. Add vocabulary for it, or declare it non-checkable with a reason.",
                    subject);
            }
        }
    }

    private static string Article(string noun) => noun.Length > 0 && "AEIOU".Contains(char.ToUpperInvariant(noun[0])) ? "an" : "a";

    /// <summary>
    /// The designer applies the stereotype by itself, when an element is created or always (its definition's Apply Mode), not a
    /// developer. False when the application doesn't have its definition, as whether it does can't be told.
    /// </summary>
    private static bool AppliedByDesigner(IStereotype stereotype)
    {
        try
        {
            return stereotype.Definition?.ApplyMode is StereotypeApplyMode.OnElementCreated or StereotypeApplyMode.Always;
        }
        catch (ElementException)
        {
            return false;
        }
    }

    /// <summary>
    /// A stereotype's properties set away from their defaults, by name: a checkbox left unticked or a box left empty isn't one.
    /// None when the application doesn't have the stereotype's definition (its module isn't installed), as Intent gives no list
    /// of its properties then (<see cref="StereotypeProperties"/>): whether anything reads them can't be told.
    /// </summary>
    private static IReadOnlyList<(string Name, string Value)> SetProperties(IStereotype stereotype)
    {
        try
        {
            var definitions = (stereotype.Definition?.Properties ?? []).ToList();
            var set = new List<(string Name, string Value)>();
            foreach (var property in stereotype.Properties ?? [])
            {
                var definition = definitions.FirstOrDefault(x => x.Id == property.PropertyDefinitionId);
                var name = definition?.Name ?? property.Key;
                var value = property.Value?.Trim() ?? "";
                var fallback = definition?.DefaultValue?.Trim() ?? "";
                if (value.Length == 0 || value == fallback || fallback.Length == 0 && value == "false")
                {
                    continue;
                }

                set.Add((name, value));
            }

            return set;
        }
        catch (ElementException)
        {
            return [];
        }
    }

    /// <summary>What reads a designer: the packs' vocabulary, the claims made on its elements, and what extensions declare.</summary>
    private DesignerReads ReadsOf(string designer)
    {
        var reads = new DesignerReads();
        var model = Elements(designer);
        foreach (var pack in _packs)
        {
            var vocabulary = pack.Data["vocabulary"]?[designer];
            foreach (var entry in pack.Vocabulary(designer))
            {
                var element = entry["for"]?["element"]?.GetValue<string>();
                if (element is not null)
                {
                    reads.Elements.Add(element);
                }

                if ((entry["for"]?["associationEnd"] ?? entry["for"]?["association"])?.GetValue<string>() is { } association)
                {
                    reads.Associations.Add(association);
                }

                if (entry["for"]?["stereotype"]?.GetValue<string>() is { } stereotype)
                {
                    reads.Stereotype(stereotype, null);
                }

                foreach (var child in ChildReads.GetValueOrDefault(entry["kind"]?.GetValue<string>() ?? "") ?? [])
                {
                    reads.Elements.Add(child);
                }

                // The stereotypes and properties its expressions name, each on what it is read on: the entry's element type, the
                // types of those elements' parents, or anything.
                foreach (var (name, property, receiver) in StereotypeReads(entry.ToJsonString(Unescaped)))
                {
                    var selected = model.Where(x => x.SpecializationType == element).ToList();
                    IEnumerable<string?> types = element is null || receiver == Receiver.Anything ? [Anywhere]
                        : receiver switch
                        {
                            Receiver.Self => [element],
                            Receiver.Parent => selected.Select(x => x.ParentElement?.SpecializationType),
                            Receiver.Package => selected.Select(x => x.Package?.SpecializationType),
                            _ => selected.SelectMany(x => Ancestors(x).Select(a => a.SpecializationType).Append(x.Package?.SpecializationType))
                        };
                    foreach (var type in types.OfType<string>().Distinct())
                    {
                        reads.Stereotype(name, property, type);
                    }
                }
            }

            // The rest of its vocabulary for the designer, and its conventions, read stereotypes on anything.
            var rest = (vocabulary as JsonObject)?.Where(x => x.Key != "entries").Select(x => x.Value) ?? [];
            foreach (var (name, property, _) in StereotypeReads(string.Join("\n", rest.Append(pack.Data["conventions"]?[designer]).OfType<JsonNode>().Select(x => x.ToJsonString(Unescaped)))))
            {
                reads.Stereotype(name, property);
            }

            var text = string.Join("\n", new[] { vocabulary, pack.Data["conventions"]?[designer] }.OfType<JsonNode>().Select(x => x.ToJsonString(Unescaped)));

            foreach (Match match in ChildrenExpression.Matches(text))
            {
                reads.Elements.Add(match.Groups["type"].Value);
            }

            foreach (Match match in AssociationsExpression.Matches(text))
            {
                reads.Associations.Add(match.Groups["type"].Value);
            }
        }

        foreach (var claim in _claims.Where(x => x.Designer == designer))
        {
            if (claim.Source is IAssociationEnd end)
            {
                if (end.Association?.SpecializationType is { } association)
                {
                    reads.Associations.Add(association);
                }
            }
            else
            {
                reads.Elements.Add(claim.Source.SpecializationType);
            }

            foreach (var child in ChildReads.GetValueOrDefault(claim.Kind) ?? [])
            {
                reads.Elements.Add(child);
            }
        }

        foreach (var read in _extensions.SelectMany(x => x.Reads).Where(x => x.Designer == designer))
        {
            if (read.Element is not null)
            {
                reads.Elements.Add(read.Element);
            }

            if (read.Association is not null)
            {
                reads.Associations.Add(read.Association);
            }

            if (read.Stereotype is not null)
            {
                reads.Stereotype(read.Stereotype, read.Property, read.Element ?? Anywhere);
            }
        }

        if (designer == CodebaseStructure)
        {
            foreach (var stereotype in EngineStereotypes)
            {
                reads.Stereotype(stereotype, null);
            }

            // Rule elements, the engine's and its extensions', are policy the engine reads itself: their settings are the
            // stereotype named as the type.
            foreach (var type in _ruleTypes)
            {
                reads.Elements.Add(type);
                reads.Stereotype(type, null);
            }

            reads.Elements.Add(RuleModel.RuleExceptionType);
            // The element a place holds its rules in states nothing itself: the engine reads its rules as placed on that place.
            reads.Elements.Add(RuleModel.GuardrailsType);
        }

        // hasStereotype reads presence alone, recorded as the empty property; it reads none of the stereotype's values.
        return reads;
    }

    /// <summary>What an expression's stereotype is read on, from how it is written.</summary>
    private enum Receiver
    {
        /// <summary><c>stereotype('Secured')</c>: the element the expression is evaluated for.</summary>
        Self,

        /// <summary><c>parent.stereotype('Secured')</c>: the element's parent.</summary>
        Parent,

        /// <summary><c>package.stereotype('Secured')</c>: the element's package.</summary>
        Package,

        /// <summary><c>enclosing('Schema')</c>: the folders holding the element, and its package.</summary>
        Enclosing,

        /// <summary>Another value's (<c>item.element.stereotype(...)</c>), or each item's a <c>where</c> or <c>map</c> evaluates its second argument for.</summary>
        Anything
    }

    /// <summary>The stereotypes the text's expressions read, each with the property read (empty for presence alone) and what it is read on.</summary>
    private static IEnumerable<(string Name, string? Property, Receiver On)> StereotypeReads(string text)
    {
        var perItem = PerItemArguments(text);
        foreach (Match match in StereotypeExpression.Matches(text))
        {
            var property = match.Groups["property"].Success ? match.Groups["property"].Value : match.Groups["quoted"].Success ? match.Groups["quoted"].Value : null;
            var receiver = perItem.Any(x => match.Index > x.Start && match.Index < x.End) ? Receiver.Anything
                : Follows(text, match.Index, "parent.") ? Receiver.Parent
                : Follows(text, match.Index, "package.") ? Receiver.Package
                : match.Index > 0 && text[match.Index - 1] == '.' ? Receiver.Anything
                : match.Groups["fn"].Value == "enclosing" ? Receiver.Enclosing
                : Receiver.Self;
            yield return (match.Groups["name"].Value, match.Groups["fn"].Value == "hasStereotype" ? "" : property, receiver);
        }

        static bool Follows(string text, int index, string prefix) =>
            index >= prefix.Length && string.CompareOrdinal(text, index - prefix.Length, prefix, 0, prefix.Length) == 0;
    }

    /// <summary>The elements holding one, nearest first.</summary>
    private static IEnumerable<IElement> Ancestors(IElement element)
    {
        for (var parent = element.ParentElement; parent is not null; parent = parent.ParentElement)
        {
            yield return parent;
        }
    }

    /// <summary>
    /// Where each <c>where</c> and <c>map</c> call's second argument is written, which is evaluated with each item of its first as
    /// the element: <c>map(children('Operation'), stereotype('Http Settings').Route)</c> reads the operations' stereotype.
    /// </summary>
    private static List<(int Start, int End)> PerItemArguments(string text)
    {
        var spans = new List<(int Start, int End)>();
        foreach (Match call in PerItemCall.Matches(text))
        {
            var depth = 0;
            var second = -1;
            for (var i = call.Index + call.Length - 1; i < text.Length; i++)
            {
                switch (text[i])
                {
                    case '\'':
                        i = text.IndexOf('\'', i + 1) is var close and >= 0 ? close : text.Length;
                        break;
                    case '(':
                        depth++;
                        break;
                    case ',' when depth == 1 && second < 0:
                        second = i;
                        break;
                    case ')' when --depth == 0:
                        if (second >= 0)
                        {
                            spans.Add((second, i));
                        }

                        i = text.Length;
                        break;
                }
            }
        }

        return spans;
    }

    private static readonly Regex PerItemCall = new(@"\b(?:where|map)\(", RegexOptions.Compiled);

    /// <summary>Every pack's and extension's non-claims, keyed by designer and feature (<c>""</c> for the whole designer).</summary>
    private List<NonClaim> NonClaims()
    {
        var nonClaims = new List<NonClaim>();
        foreach (var pack in _packs)
        {
            foreach (var (designer, vocabulary) in pack.Data["vocabulary"] as JsonObject ?? [])
            {
                foreach (var item in (vocabulary?["nonClaims"] as JsonArray ?? []).OfType<JsonNode>())
                {
                    nonClaims.Add(new NonClaim(item["designer"]?.GetValue<string>() ?? designer, Feature(item["for"]), item["reason"]?.GetValue<string>() ?? "", pack.Id));
                }
            }
        }

        foreach (var extension in _extensions)
        {
            foreach (var feature in extension.NonClaims)
            {
                var key = feature.Element is not null ? $"element:{feature.Element}"
                    : feature.Association is not null ? $"association:{feature.Association}"
                    : feature.Stereotype is not null ? $"stereotype:{feature.Stereotype}{(feature.Property is null ? "" : $"/{feature.Property}")}"
                    : "";
                nonClaims.Add(new NonClaim(feature.Designer, key, feature.Reason ?? "", extension.Id));
            }
        }

        return nonClaims;

        static string Feature(JsonNode? selector) => selector switch
        {
            null => "",
            _ when selector["element"]?.GetValue<string>() is { } element => $"element:{element}",
            _ when selector["association"]?.GetValue<string>() is { } association => $"association:{association}",
            _ when selector["stereotype"]?.GetValue<string>() is { } stereotype =>
                $"stereotype:{stereotype}{(selector["property"]?.GetValue<string>() is { } property ? $"/{property}" : "")}",
            _ => ""
        };
    }
}
