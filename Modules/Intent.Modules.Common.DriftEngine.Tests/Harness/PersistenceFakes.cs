using System.Collections;
using Intent.IArchitect.Agent.Persistence.Model.Common;
using Intent.Persistence.V2;
using NSubstitute;

namespace Intent.Modules.Common.DriftEngine.Tests.Harness;

/// <summary>
/// In-memory stand-ins for Intent.Persistence.SDK's V2 interfaces, which the Version Migration works through. They are shaped
/// like the client's wrappers: a stereotype property holds its concrete property as <c>Inner</c>, which is how the migration
/// reaches item lists the interfaces don't expose.
/// </summary>
internal static class PersistenceFakes
{
    public static IPackageModelPersistable Package(string id, string name, params IStereotypePersistable[] stereotypes)
    {
        var package = Substitute.For<IPackageModelPersistable>();
        package.Id.Returns(id);
        package.Name.Returns(name);
        package.Stereotypes.Returns(new FakeStereotypes(stereotypes));
        var classes = new List<ElementState>();
        package.Classes.Returns(_ => new FakeElements(classes));
        return package;
    }

    public static IStereotypePersistable Stereotype(string definitionId, string name, params IStereotypePropertyPersistable[] properties) =>
        new FakeStereotype(definitionId, name, properties);

    /// <param name="rows">The property's item list, when it is one.</param>
    public static FakeProperty Property(string id, string name, string? value, params StereotypePersistable[] rows) =>
        new(new StereotypePropertyPersistable { DefinitionId = id, Name = name, Value = value, ItemList = rows.Length == 0 ? null : rows.ToList() });

    /// <summary>A row of an item list, as the client persists it.</summary>
    public static StereotypePersistable Row(string definitionId, string name, params (string Id, string Name, string? Value)[] values) => new()
    {
        DefinitionId = definitionId,
        Name = name,
        Properties = values.Select(x => new StereotypePropertyPersistable { DefinitionId = x.Id, Name = x.Name, Value = x.Value }).ToList()
    };
}

/// <summary>
/// Elements as the client's collection gives them: each read wraps the stored element anew, so the same element is never the
/// same object twice, and an added element gets an id of its own.
/// </summary>
internal sealed class FakeElements(List<ElementState>? items = null) : IElementPersistableCollection
{
    private readonly List<ElementState> _items = items ?? [];

    public IElementPersistable Add(string id, string specializationType, string specializationTypeId, string name, string parentId, string? externalReference = null)
    {
        var state = new ElementState
        {
            Id = Guid.NewGuid().ToString(),
            SpecializationType = specializationType,
            SpecializationTypeId = specializationTypeId,
            Name = name,
            Display = name,
            ParentFolderId = parentId,
            ExternalReference = externalReference
        };
        _items.Add(state);
        return new FakeElement(state);
    }

    public bool Exists(string id) => _items.Any(x => x.Id == id);

    public bool TryGet(string id, out IElementPersistable value)
    {
        var state = _items.FirstOrDefault(x => x.Id == id);
        value = state is null ? null! : new FakeElement(state);
        return state is not null;
    }

    public IElementPersistable Get(string id) => new FakeElement(_items.Single(x => x.Id == id));

    public void Remove(IElementPersistable element) => Remove(element.Id);

    public void Remove(string id) => _items.RemoveAll(x => x.Id == id);

    public void Update(string id, IElementPersistable element) => throw new NotSupportedException();

    public IEnumerator<IElementPersistable> GetEnumerator() => _items.Select(x => (IElementPersistable)new FakeElement(x)).ToList().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>What the client persists for an element, which every wrapper of it reads and writes.</summary>
internal sealed class ElementState
{
    public string Id { get; set; } = "";
    public string SpecializationType { get; set; } = "";
    public string SpecializationTypeId { get; set; } = "";
    public string Comment { get; set; } = "";
    public string Name { get; set; } = "";
    public string Display { get; set; } = "";
    public string? ExternalReference { get; set; }
    public string? Value { get; set; }
    public string ParentFolderId { get; set; } = "";
    public string PackageId { get; set; } = "";
    public string PackageName { get; set; } = "";
    public FakeStereotypes Stereotypes { get; } = new([]);
    public List<ElementState> Children { get; } = [];
}

/// <summary>A wrapper of a stored element, like the client's: no equality of its own.</summary>
internal sealed class FakeElement(ElementState state) : IElementPersistable
{
    public string Id { get => state.Id; set => state.Id = value; }
    public string SpecializationType { get => state.SpecializationType; set => state.SpecializationType = value; }
    public string SpecializationTypeId { get => state.SpecializationTypeId; set => state.SpecializationTypeId = value; }
    public string Comment { get => state.Comment; set => state.Comment = value; }
    public string Name { get => state.Name; set => state.Name = value; }
    public string Display { get => state.Display; set => state.Display = value; }
    public string ExternalReference { get => state.ExternalReference!; set => state.ExternalReference = value; }
    public bool IsAbstract { get; set; }
    public bool IsStatic { get; set; }
    public string? Value { get => state.Value; set => state.Value = value; }
    public Intent.Persistence.V2.SortChildrenOptions? SortChildren { get; set; }
    public Intent.Persistence.V2.SortChildrenOptions? SortedBy { get; set; }
    public int? Order { get; set; }
    public ITraitPersistableCollection Traits => throw new NotSupportedException();
    public IGenericTypePersistableCollection GenericTypes => throw new NotSupportedException();
    public ITypeReferencePersistable? TypeReference { get; set; }
    public bool IsMapped { get; set; }
    public IBasicMappingModelPersistable? Mapping => null;
    public string ParentFolderId { get => state.ParentFolderId; set => state.ParentFolderId = value; }
    public string PackageId { get => state.PackageId; set => state.PackageId = value; }
    public string PackageName { get => state.PackageName; set => state.PackageName = value; }
    public IStereotypePersistableCollection Stereotypes => state.Stereotypes;
    public IEnumerable<IElementToElementMappingPersistable>? Mappings => null;
    public IGenericMetadataPersistableCollection Metadata => throw new NotSupportedException();
    public IElementPersistableCollection ChildElements => new FakeElements(state.Children);
    public bool IsChild => false;
    public IElementPersistable? Parent => null;
    public IPackageModelPersistable? Package => null;
}

internal sealed class FakeStereotypes(IEnumerable<IStereotypePersistable> stereotypes) : IStereotypePersistableCollection
{
    private readonly List<IStereotypePersistable> _items = stereotypes.ToList();

    public IStereotypePersistable Add(string definitionId, string name, string definitionPackageId, string definitionPackageName, Action<IStereotypePersistable>? configure = null)
    {
        var stereotype = new FakeStereotype(definitionId, name, []) { DefinitionPackageId = definitionPackageId, DefinitionPackageName = definitionPackageName };
        _items.Add(stereotype);
        configure?.Invoke(stereotype);
        return stereotype;
    }

    public bool Exists(string definitionId) => _items.Any(x => x.DefinitionId == definitionId);

    public bool TryGet(string definitionId, out IStereotypePersistable value)
    {
        value = _items.FirstOrDefault(x => x.DefinitionId == definitionId)!;
        return value is not null;
    }

    public IStereotypePersistable Get(string definitionId) => _items.Single(x => x.DefinitionId == definitionId);

    public void Remove(IStereotypePersistable metadata) => _items.Remove(metadata);

    public void Remove(string definitionId) => _items.RemoveAll(x => x.DefinitionId == definitionId);

    public IEnumerator<IStereotypePersistable> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal sealed class FakeStereotype(string definitionId, string name, IEnumerable<IStereotypePropertyPersistable> properties) : IStereotypePersistable
{
    public string DefinitionId { get; set; } = definitionId;

    public string Name { get; set; } = name;

    public string Comment { get; set; } = "";

    public bool AddedByDefault { get; set; }

    public string DefinitionPackageName { get; set; } = "";

    public string DefinitionPackageId { get; set; } = "";

    public IStereotypePropertyPersistableCollection Properties { get; } = new FakeProperties(properties);
}

internal sealed class FakeProperties(IEnumerable<IStereotypePropertyPersistable> properties) : IStereotypePropertyPersistableCollection
{
    private readonly List<IStereotypePropertyPersistable> _items = properties.ToList();

    public IStereotypePropertyPersistable Add(string id, string name, string value, Action<IStereotypePropertyPersistable>? configure = null)
    {
        var property = new FakeProperty(new StereotypePropertyPersistable { DefinitionId = id, Name = name, Value = value });
        _items.Add(property);
        configure?.Invoke(property);
        return property;
    }

    public IStereotypePropertyPersistable Update(string id, string value, Action<IStereotypePropertyPersistable>? configure = null)
    {
        var property = Get(id);
        property.Value = value;
        configure?.Invoke(property);
        return property;
    }

    public bool Exists(string id) => _items.Any(x => x.DefinitionId == id);

    public bool TryGet(string id, out IStereotypePropertyPersistable value)
    {
        value = _items.FirstOrDefault(x => x.DefinitionId == id)!;
        return value is not null;
    }

    public IStereotypePropertyPersistable Get(string id) => _items.Single(x => x.DefinitionId == id);

    public void Remove(IStereotypePropertyPersistable property) => _items.Remove(property);

    public void Remove(string id) => _items.RemoveAll(x => x.DefinitionId == id);

    public IEnumerator<IStereotypePropertyPersistable> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A stereotype property that, like the client's wrapper, holds the concrete property as <c>Inner</c>.</summary>
internal sealed class FakeProperty(StereotypePropertyPersistable inner) : IStereotypePropertyPersistable
{
    public StereotypePropertyPersistable Inner { get; } = inner;

    public string DefinitionId
    {
        get => Inner.DefinitionId;
        set => Inner.DefinitionId = value;
    }

    public string Name
    {
        get => Inner.Name;
        set => Inner.Name = value;
    }

    public string? Value
    {
        get => Inner.Value;
        set => Inner.Value = value;
    }

    public bool IsActive
    {
        get => Inner.IsActive;
        set => Inner.IsActive = value;
    }
}
