using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Ui;

/// <summary>
/// What an element does through the state it owns: the elements its Uses links reach that the vocabulary binds as owned
/// (the <c>ViewModel</c> binding of <c>intent.uses</c>, a View Model in the User Interface designer), and those they own in
/// turn, each with the code its existence claim located. A Show Dialog or Navigation drawn from a screen as a whole, not from
/// one of its operations, says what the screen does, whichever of its parts does it: the dialogs its tree nodes open, it
/// opens. So its readers read this code beside the screen's own.
/// </summary>
public static class OwnedScope
{
    /// <summary>The elements <paramref name="element"/> owns, directly or through what it owns, with their located types.</summary>
    public static IEnumerable<(IElement Element, TypeNode Type)> Of(ClaimContext context, IElement element)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal) { element.Id };
        var queue = new Queue<IElement>([element]);
        while (queue.TryDequeue(out var current))
        {
            // An element's own links are the target ends of its associations; a link to it is another element's.
            foreach (var end in (current.AssociatedElements ?? []).Where(x => x.Association?.TargetEnd?.Id == x.Id))
            {
                if (end.TypeReference.Target() is not IElement owned || seen.Contains(owned.Id)
                    || context.ClaimOn(end, "intent.uses")?.Bindings?.GetValueOrDefault("ViewModel") is not { Length: > 0 })
                {
                    continue;
                }

                seen.Add(owned.Id);
                queue.Enqueue(owned);
                if (context.TypeOf(owned) is { } type)
                {
                    yield return (owned, type);
                }
            }
        }
    }
}
