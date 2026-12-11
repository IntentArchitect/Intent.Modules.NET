using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>
/// What claims look up in the code again and again, indexed once per run on first use, so no claim walks the whole graph or
/// every walked file: on a 4,300-type TypeScript codebase in an 11,800-file folder, each <c>type.exists</c> claim whose type the
/// code doesn't declare spent about 40 ms walking every use of a type, and each claim no reader answered scanned every file.
/// Each lookup gives what the scan it replaces gave, in the same order. The code's lookups are built once it is read, and
/// don't change after; the claims' are dropped whenever a claim is added.
/// </summary>
public sealed partial class DriftEngine
{
    /// <summary>A use of a type in the code: the reference, the files of the code that makes it, where, and its place in the walk.</summary>
    private readonly record struct TypeUse(TypeRefNode Type, IReadOnlyList<string> Files, Span At, int Order);

    private Dictionary<string, List<TypeUse>>? _typeUses;

    /// <summary>
    /// Every use of a type by code that can use a library's type (<see cref="MayUseLibrary"/>), by the name used, in the order a
    /// walk of the graph meets them: each type's bases, then each of its members' type, parameters' types, creations and calls'
    /// type arguments, each reference before its type arguments (<see cref="LibraryUseOf"/>).
    /// </summary>
    private Dictionary<string, List<TypeUse>> TypeUses()
    {
        if (_typeUses is not null)
        {
            return _typeUses;
        }

        var uses = new Dictionary<string, List<TypeUse>>(StringComparer.Ordinal);
        var order = 0;
        void Add(TypeRefNode? type, IReadOnlyList<string> files, Span at)
        {
            if (type is null)
            {
                return;
            }

            if (!uses.TryGetValue(type.Name, out var named))
            {
                uses[type.Name] = named = [];
            }

            named.Add(new TypeUse(type, files, at, order++));
            foreach (var argument in type.Arguments)
            {
                Add(argument, files, at);
            }
        }

        foreach (var type in _graph.Types)
        {
            if (!MayUseLibrary(type.At.File))
            {
                continue;
            }

            foreach (var @base in type.BaseTypes)
            {
                Add(@base, type.Files, type.At);
            }

            foreach (var member in type.Members)
            {
                IReadOnlyList<string> files = [member.At.File];
                Add(member.Type, files, member.At);
                foreach (var parameter in member.Parameters)
                {
                    Add(parameter.Type, files, member.At);
                }

                foreach (var creation in member.Creations)
                {
                    Add(creation.Type, files, member.At);
                }

                foreach (var call in member.Calls)
                {
                    foreach (var argument in call.TypeArguments)
                    {
                        Add(argument, files, member.At);
                    }
                }
            }
        }

        return _typeUses = uses;
    }

    private List<(string Namespace, string[] Segments)>? _namespaces;

    /// <summary>The namespaces the code's types are in, each once, with its segments (<see cref="PlacedNamespaces"/>).</summary>
    private List<(string Namespace, string[] Segments)> Namespaces() =>
        _namespaces ??= _graph.Types.Select(x => x.Namespace).Distinct(StringComparer.Ordinal).Select(x => (x, x.Split('.'))).ToList();

    private List<(string Path, ScopeDecision Decision)>? _ownOutOfScope;
    private Dictionary<string, int>? _namedFor;
    private (string Name, int Position)[]? _byFileName;

    /// <summary>
    /// The out-of-scope files of the application's own code (<see cref="OwnCode"/>) that a language reads, in the walk's order,
    /// which a claim may name as holding its code: indexed by each name a file is named for, its name up to a dot (<c>Order</c>
    /// and <c>Order.Config</c> for <c>Order.Config.cs</c>), and by file name, sorted, for a prefix.
    /// </summary>
    private List<(string Path, ScopeDecision Decision)> OwnOutOfScope()
    {
        if (_ownOutOfScope is not null)
        {
            return _ownOutOfScope;
        }

        var files = _files.Where(x => !x.Decision.In && LanguageOf(x.Path) is not null && OwnCode(x)).ToList();
        var namedFor = new Dictionary<string, int>(StringComparer.Ordinal);
        var byFileName = new (string Name, int Position)[files.Count];
        for (var i = 0; i < files.Count; i++)
        {
            var name = Path.GetFileName(files[i].Path);
            byFileName[i] = (name, i);
            for (var dot = name.IndexOf('.'); dot >= 0; dot = name.IndexOf('.', dot + 1))
            {
                namedFor.TryAdd(name[..dot], i);
            }
        }

        Array.Sort(byFileName, (a, b) =>
        {
            var order = string.CompareOrdinal(a.Name, b.Name);
            return order != 0 ? order : a.Position.CompareTo(b.Position);
        });
        (_namedFor, _byFileName) = (namedFor, byFileName);
        return _ownOutOfScope = files;
    }

    /// <summary>
    /// The first out-of-scope file of the application's own code named for one of the stems, a type's file (<c>Order.cs</c>,
    /// <c>Order.Config.cs</c> for <c>Order</c>); <c>default</c> when none is.
    /// </summary>
    private (string Path, ScopeDecision Decision) ShadowNamedFor(IEnumerable<string> stems)
    {
        var files = OwnOutOfScope();
        var first = stems.Select(x => _namedFor!.TryGetValue(x, out var position) ? position : int.MaxValue).DefaultIfEmpty(int.MaxValue).Min();
        return first == int.MaxValue ? default : files[first];
    }

    /// <summary>The first out-of-scope file of the application's own code whose name starts with one of the stems; <c>default</c> when none does.</summary>
    private (string Path, ScopeDecision Decision) ShadowStartingWith(IEnumerable<string> stems)
    {
        var files = OwnOutOfScope();
        var byFileName = _byFileName!;
        var first = int.MaxValue;
        foreach (var stem in stems)
        {
            // The first name not ordered before the stem, then each that starts with it.
            var (low, high) = (0, byFileName.Length);
            while (low < high)
            {
                var middle = (low + high) / 2;
                (low, high) = string.CompareOrdinal(byFileName[middle].Name, stem) < 0 ? (middle + 1, high) : (low, middle);
            }

            for (var i = low; i < byFileName.Length && byFileName[i].Name.StartsWith(stem, StringComparison.Ordinal); i++)
            {
                first = Math.Min(first, byFileName[i].Position);
            }
        }

        return first == int.MaxValue ? default : files[first];
    }

    private int? _inScopeRead;

    /// <summary>How many in-scope files a language reads.</summary>
    private int InScopeRead => _inScopeRead ??= _files.Count(x => x.Decision.In && LanguageOf(x.Path) is not null);

    private Dictionary<string, List<Claim>>? _typeClaimsByName;

    /// <summary>The <c>type.exists</c> claims on elements of the name, in the claims' order; rebuilt after a claim is added.</summary>
    private IReadOnlyList<Claim> TypeClaimsNamed(string? name)
    {
        _typeClaimsByName ??= _claims.Where(x => x.Kind == "type.exists")
            .GroupBy(x => x.Source?.Name ?? NoName, StringComparer.Ordinal)
            .ToDictionary(x => x.Key, x => x.ToList(), StringComparer.Ordinal);
        return _typeClaimsByName.GetValueOrDefault(name ?? NoName) ?? [];
    }

    /// <summary>Stands for an element with no name, which no name equals.</summary>
    private const string NoName = "\0";

    private Dictionary<string, (List<IElement> Elements, Dictionary<string, IElement> ByName)>? _typedElements;

    /// <summary>
    /// A designer's elements with a <c>type.exists</c> claim, in the model's order, and the first of each name; rebuilt after a
    /// claim is added. A <c>type.generalization</c> claim looks its base up among them, which walked the whole model per claim.
    /// </summary>
    private (List<IElement> Elements, Dictionary<string, IElement> ByName) TypedElements(string designer)
    {
        _typedElements ??= new Dictionary<string, (List<IElement>, Dictionary<string, IElement>)>(StringComparer.Ordinal);
        if (!_typedElements.TryGetValue(designer, out var typed))
        {
            var elements = Elements(designer).Where(x => ClaimOn(designer, x, "type.exists") is not null).ToList();
            var byName = new Dictionary<string, IElement>(StringComparer.Ordinal);
            foreach (var element in elements)
            {
                byName.TryAdd(element.Name, element);
            }

            _typedElements[designer] = typed = (elements, byName);
        }

        return typed;
    }

    private Dictionary<MemberNode, TypeNode>? _ownerOfMember;

    /// <summary>The first type in the graph whose members include the member; null for one no type has, such as a refined copy.</summary>
    private TypeNode? OwnerOfMember(MemberNode member)
    {
        if (_ownerOfMember is null)
        {
            _ownerOfMember = new Dictionary<MemberNode, TypeNode>(ReferenceEqualityComparer.Instance);
            foreach (var type in _graph.Types)
            {
                foreach (var each in type.Members)
                {
                    _ownerOfMember.TryAdd(each, type);
                }
            }
        }

        return _ownerOfMember.GetValueOrDefault(member);
    }
}
