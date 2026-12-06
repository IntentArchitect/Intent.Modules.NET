using System.Xml.Linq;
using Intent.Metadata.Models;

namespace Intent.Modules.Common.DriftEngine.Extensions;

/// <summary>
/// A designer's model as a design rule compares it (guardrails plan, decision 25): its packages with their elements, and its
/// associations, as the model is now (<see cref="RuleContext.ModelOf"/>) or as the application's Intent metadata had it at
/// the base (<see cref="ChangeBase.ModelOf"/>), in one shape, so a published contract is compared as modelled.
/// </summary>
public sealed class DesignerModel
{
    private readonly Dictionary<string, ModelNode> _byId;

    internal DesignerModel(IReadOnlyList<ModelNode> packages, IReadOnlyList<ModelAssociation> associations)
    {
        Packages = packages;
        Associations = associations;
        _byId = new Dictionary<string, ModelNode>(StringComparer.Ordinal);
        foreach (var node in All)
        {
            _byId.TryAdd(node.Id, node);
        }
    }

    /// <summary>The designer's packages, each with its elements at any depth under <see cref="ModelNode.Children"/>.</summary>
    public IReadOnlyList<ModelNode> Packages { get; }

    /// <summary>The associations between its elements.</summary>
    public IReadOnlyList<ModelAssociation> Associations { get; }

    /// <summary>Every package and element, depth first in model order.</summary>
    public IEnumerable<ModelNode> All => Packages.SelectMany(x => x.Descendants);

    /// <summary>A package or element by id; null when the model hasn't it.</summary>
    public ModelNode? Find(string id) => _byId.GetValueOrDefault(id);

    /// <summary>The type a type reference names, when it is an element of this designer.</summary>
    public ModelNode? TypeOf(ModelType? type) => type?.Id is { } id ? Find(id) : null;

    /// <summary>An empty model, of a designer the application hasn't.</summary>
    public static DesignerModel Empty { get; } = new([], []);

    /// <summary>The model now, from the packages the run was given.</summary>
    internal static DesignerModel Of(IReadOnlyList<IPackage>? packages)
    {
        if (packages is null || packages.Count == 0)
        {
            return Empty;
        }

        var associations = new Dictionary<string, ModelAssociation>(StringComparer.Ordinal);
        ModelNode Node(string id, string name, string type, IEnumerable<IStereotype> stereotypes, ITypeReference? typeReference, IEnumerable<IElement> children)
        {
            var node = new ModelNode
            {
                Id = id,
                Name = name,
                Type = type,
                TypeReference = TypeOf(typeReference),
                Stereotypes = stereotypes.Select(x => new ModelStereotype(x.Name, x.Properties
                    .GroupBy(p => p.Key, StringComparer.Ordinal)
                    .ToDictionary(p => p.Key, p => p.First().Value, StringComparer.Ordinal))).ToList()
            };
            node.Adopt(children.Select(x =>
            {
                foreach (var end in x.AssociatedElements ?? [])
                {
                    if (end.Association is { } association && association.SourceEnd?.TypeReference?.Element?.Id is { } source
                        && association.TargetEnd?.TypeReference?.Element?.Id is { } target)
                    {
                        associations.TryAdd(association.Id, new ModelAssociation(association.Id, association.SpecializationType, source, target));
                    }
                }

                return Node(x.Id, x.Name, x.SpecializationType, x.Stereotypes, x.TypeReference, x.ChildElements);
            }).ToList());
            return node;
        }

        var nodes = packages.Select(x => Node(x.Id, x.Name, x.SpecializationType, x.Stereotypes, null, x.ChildElements)).ToList();
        return new DesignerModel(nodes, associations.Values.OrderBy(x => x.Id, StringComparer.Ordinal).ToList());
    }

    private static ModelType? TypeOf(ITypeReference? reference) =>
        reference?.Element is { } element
            ? new ModelType(element.Id, element.Name, reference.IsNullable, reference.IsCollection, (reference.GenericTypeParameters ?? []).Select(TypeOf).OfType<ModelType>().ToList())
            : null;

    /// <summary>
    /// A designer's model from its Intent metadata files: each package's <c>.pkg.config</c>, each element's own file (its
    /// children inline, its parent named by <c>parentFolderId</c>) and each association's, by path under the designer's folder.
    /// A file that isn't metadata is skipped.
    /// </summary>
    internal static DesignerModel Read(IEnumerable<(string Path, string Xml)> files)
    {
        var packages = new List<ModelNode>();
        var roots = new List<(ModelNode Node, string? Parent)>();
        var associations = new List<ModelAssociation>();
        var types = new List<(ModelNode Node, XElement Reference)>();
        foreach (var (path, xml) in files.OrderBy(x => x.Path, StringComparer.Ordinal))
        {
            XElement root;
            try
            {
                root = XDocument.Parse(xml).Root!;
            }
            catch (System.Xml.XmlException)
            {
                continue;
            }

            switch (root.Name.LocalName)
            {
                case "package" when path.EndsWith(".pkg.config", StringComparison.OrdinalIgnoreCase):
                    packages.Add(new ModelNode
                    {
                        Id = (string?)root.Attribute("id") ?? "",
                        Name = (string?)root.Element("name") ?? "",
                        Type = (string?)root.Attribute("type") ?? "",
                        Stereotypes = Stereotypes(root)
                    });
                    break;
                case "class":
                    roots.Add((Element(root, types, associations), (string?)root.Element("parentFolderId")));
                    break;
                case "association":
                    Association(root, null, associations);
                    break;
            }
        }

        // An element's own file names its parent: a package, or an element in another file or inline in one.
        var byId = packages.Concat(roots.SelectMany(x => x.Node.Descendants)).GroupBy(x => x.Id, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
        foreach (var (node, parent) in roots)
        {
            if (parent is not null && byId.TryGetValue(parent, out var holder) && !ReferenceEquals(holder, node))
            {
                holder.Adopt([node]);
            }
        }

        var model = new DesignerModel(packages, associations.OrderBy(x => x.Id, StringComparer.Ordinal).ToList());
        foreach (var (node, reference) in types)
        {
            node.TypeReference = TypeOf(reference, model);
        }

        return model;
    }

    /// <summary>
    /// An association, in its own file or inline among the children of the element its source end is on (a handler's
    /// subscription), whose source end then names no type.
    /// </summary>
    private static void Association(XElement association, string? on, List<ModelAssociation> associations)
    {
        var source = (string?)association.Element("sourceEnd")?.Element("typeReference")?.Element("typeId") ?? on;
        var target = (string?)association.Element("targetEnd")?.Element("typeReference")?.Element("typeId");
        if (source is not null && target is not null)
        {
            associations.Add(new ModelAssociation((string?)association.Attribute("id") ?? "", (string?)association.Element("associationType") ?? "", source, target));
        }
    }

    private static ModelNode Element(XElement element, List<(ModelNode Node, XElement Reference)> types, List<ModelAssociation> associations)
    {
        var node = new ModelNode
        {
            Id = (string?)element.Attribute("id") ?? "",
            Name = (string?)element.Element("name") ?? "",
            Type = (string?)element.Attribute("type") ?? "",
            Stereotypes = Stereotypes(element)
        };
        if (element.Element("typeReference") is { } reference && reference.Element("typeId") is not null)
        {
            types.Add((node, reference));
        }

        // Older metadata holds an element's children in childElements.
        var holder = element.Element("children") ?? element.Element("childElements");
        foreach (var association in holder?.Elements("association") ?? [])
        {
            Association(association, node.Id, associations);
        }

        node.Adopt((holder?.Elements("element") ?? []).Select(x => Element(x, types, associations)).ToList());
        return node;
    }

    /// <summary>A type reference, its type's name taken from the model where the type is one of its elements.</summary>
    private static ModelType? TypeOf(XElement reference, DesignerModel model)
    {
        var id = (string?)reference.Element("typeId");
        if (id is null)
        {
            return null;
        }

        var arguments = (reference.Element("genericTypeParameters")?.Elements("genericTypeParameter") ?? [])
            .Select(x => TypeOf(x, model)).OfType<ModelType>().ToList();
        return new ModelType(id, model.Find(id)?.Name ?? (string?)reference.Element("typeName") ?? "",
            (bool?)reference.Element("isNullable") ?? false, (bool?)reference.Element("isCollection") ?? false, arguments);
    }

    /// <summary>A package's or element's stereotypes, each property by the name its designer shows it under.</summary>
    private static IReadOnlyList<ModelStereotype> Stereotypes(XElement element) =>
        (element.Element("stereotypes")?.Elements("stereotype") ?? [])
        .Select(x => new ModelStereotype((string?)x.Attribute("name") ?? "", (x.Element("properties")?.Elements("property") ?? [])
            .Select(p => (Name: (string?)p.Attribute("display") ?? (string?)p.Attribute("name") ?? "", Value: (string?)p.Attribute("value")))
            .GroupBy(p => p.Name, StringComparer.Ordinal)
            .ToDictionary(p => p.Key, p => p.First().Value, StringComparer.Ordinal)))
        .ToList();
}

/// <summary>A package or element of a <see cref="DesignerModel"/>.</summary>
public sealed class ModelNode
{
    private List<ModelNode> _children = [];

    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Its element type, as the designer names it: <c>Services Package</c>, <c>Command</c>, <c>DTO-Field</c>.</summary>
    public required string Type { get; init; }

    /// <summary>The type it is typed as: a field's, a parameter's, an operation's or a command's return type. Null for none.</summary>
    public ModelType? TypeReference { get; internal set; }

    public IReadOnlyList<ModelStereotype> Stereotypes { get; init; } = [];

    /// <summary>Its child elements, in model order.</summary>
    public IReadOnlyList<ModelNode> Children => _children;

    /// <summary>The package or element it is in; null for a package.</summary>
    public ModelNode? Parent { get; private set; }

    /// <summary>The package it is in, itself for a package.</summary>
    public ModelNode Package => Parent?.Package ?? this;

    public bool IsPackage => Parent is null;

    /// <summary>Itself and every element under it, depth first in model order.</summary>
    public IEnumerable<ModelNode> Descendants => new[] { this }.Concat(_children.SelectMany(x => x.Descendants));

    /// <summary>Its names from its package down, as a finding names it: <c>Ordering.API/Orders/CreateOrderCommand</c>.</summary>
    public string Path => Parent is null ? Name : $"{Parent.Path}/{Name}";

    /// <summary>A stereotype of this name; null when it hasn't one.</summary>
    public ModelStereotype? Stereotype(string name) => Stereotypes.FirstOrDefault(x => x.Name == name);

    public bool Has(string stereotype) => Stereotype(stereotype) is not null;

    /// <summary>A stereotype property's value, trimmed; null when it is unset, blank or the stereotype isn't applied.</summary>
    public string? Property(string stereotype, string property) =>
        Stereotype(stereotype)?.Properties.GetValueOrDefault(property) is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <summary>Itself and the elements and package it is in, nearest first.</summary>
    public IEnumerable<ModelNode> AndAncestors
    {
        get
        {
            for (var node = this; node is not null; node = node.Parent)
            {
                yield return node;
            }
        }
    }

    internal void Adopt(IReadOnlyList<ModelNode> children)
    {
        foreach (var child in children)
        {
            child.Parent = this;
        }

        _children = [.. _children, .. children];
    }

    public override string ToString() => $"{Path} [{Type}]";
}

/// <summary>A type reference: the element or type it names, by id and name, and whether it is nullable or a collection.</summary>
public sealed record ModelType(string? Id, string Name, bool IsNullable, bool IsCollection, IReadOnlyList<ModelType> Arguments);

/// <summary>An applied stereotype, its properties by the names the designer shows them under.</summary>
public sealed record ModelStereotype(string Name, IReadOnlyDictionary<string, string?> Properties);

/// <summary>An association, by its type and the ids of the elements its source and target ends are on and point to.</summary>
public sealed record ModelAssociation(string Id, string Type, string Source, string Target);
