#nullable enable
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;

namespace Intent.Modules.Application.Cqrs.Shared;

/// <summary>A closed use of a generic Command or Query: its generic base and the type arguments that close it.</summary>
internal sealed class ClosedUse
{
    public ClosedUse(IElement @base, ITypeReference baseTypeReference)
    {
        Base = @base;
        BaseTypeReference = baseTypeReference;
        Arguments = baseTypeReference.GenericTypeParameters.ToList();
    }

    public IElement Base { get; }
    public ITypeReference BaseTypeReference { get; }
    public IReadOnlyList<ITypeReference> Arguments { get; }
}
