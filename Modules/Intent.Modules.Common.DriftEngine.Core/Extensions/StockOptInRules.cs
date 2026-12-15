using System.Collections.Concurrent;
using Intent.Modules.Common.DriftEngine.OptIn;

namespace Intent.Modules.Common.DriftEngine.Extensions;

/// <summary>
/// The stock opt-in rules: the engine's own, and the stock extensions' (<c>unmodelled.entityAction</c>,
/// <c>unmodelled.message</c>'s kin). A module's rule with a stock rule's id replaces it; one that only adjusts a stock rule
/// (drops what its house can't model, rewords a finding) runs the stock rule from here and returns what it makes of the result,
/// rather than rebuilding it. What a framework's reader knows a designer can't state needs no rule at all: it marks the code
/// (<see cref="Code.CodeGraph.Unmodellable"/>, <see cref="Code.CodeGraph.Unstatable"/>, <see cref="Code.CodeGraph.StatedByLink"/>).
/// </summary>
public static class StockOptInRules
{
    /// <summary>The engine's own opt-in rules, in the order it runs them; the stock extensions' run as any extension's do.</summary>
    internal static IReadOnlyList<IOptInRule> Own { get; } =
        [new UnmodelledFile(), new UnmodelledType(), new UnmodelledMember(), new UnmodelledInteraction(), new UnmodelledExposed(), new UnmodelledValue()];

    private static readonly ConcurrentDictionary<string, IOptInRule> OfStockExtensions = new(StringComparer.Ordinal);

    /// <summary>Every stock opt-in rule: the engine's own, in the order it runs them, then the stock extensions', by id.</summary>
    public static IReadOnlyList<IOptInRule> All => [.. Own, .. OfStockExtensions.Values.Where(x => Own.All(o => o.Id != x.Id)).OrderBy(x => x.Id, StringComparer.Ordinal)];

    /// <summary>A stock opt-in rule by its id, without <c>optin/</c> (<c>unmodelled.member</c>, <c>unmodelled.entityAction</c>), or null.</summary>
    public static IOptInRule? Find(string id) => All.FirstOrDefault(x => x.Id == id);

    /// <summary>The stock extensions' opt-in rules, as they are built, so <see cref="Find"/> finds them; the latest of an id stands.</summary>
    internal static void Include(IEnumerable<IOptInRule> rules)
    {
        foreach (var rule in rules)
        {
            OfStockExtensions[rule.Id] = rule;
        }
    }
}
