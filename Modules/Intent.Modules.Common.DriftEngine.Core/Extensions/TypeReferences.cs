using Intent.Metadata.Models;

namespace Intent.Modules.Common.DriftEngine.Extensions;

/// <summary>
/// Reading what a type reference points to wherever its element is. Intent loads a referenced element when its
/// <see cref="ITypeReference.Element"/> is read, and throws for a required reference, which an association end's always is, to
/// an element in a package its designer has no package reference to: one such link (a Domain association into another
/// application's package that was never referenced) made the whole drift run fail.
/// </summary>
public static class TypeReferences
{
    /// <summary>The element the reference points to; null when there is no reference, it points to none, or the element can't be loaded.</summary>
    public static ICanBeReferencedType? Target(this ITypeReference? reference)
    {
        if (reference is null)
        {
            return null;
        }

        try
        {
            return reference.Element;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// The reference names an element (its <see cref="ITypeReference.ElementId"/>) that can't be loaded: the package the
    /// element is in isn't referenced by the designer. Null when it can be, or names none.
    /// </summary>
    public static string? Unloadable(this ITypeReference? reference)
    {
        if (reference is null || reference.Target() is not null)
        {
            return null;
        }

        try
        {
            return reference.ElementId is { Length: > 0 } id ? id : null;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return null;
        }
    }
}
