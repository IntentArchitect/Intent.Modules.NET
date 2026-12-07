using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.Relational;

namespace Intent.Modules.Common.DriftEngine.Stacks.EfCore;

/// <summary>
/// The indexes the EF Core configuration declares, for <see cref="Relational.UnmodelledIndexes"/>: each <c>HasIndex</c>,
/// named by its database name (<c>HasDatabaseName</c>, or a named <c>HasIndex(e =&gt; e.A, "IX_A")</c>).
/// </summary>
internal static class EfCoreIndexes
{
    public static IEnumerable<DeclaredIndex> Of(CodeGraph code)
    {
        if (code.Get<EfCoreModel>() is not { } model)
        {
            yield break;
        }

        foreach (var entity in model.Entities.Values)
        {
            var type = code.Types.FirstOrDefault(x => x.Name == entity.Entity && model.Of(x, code) == entity);
            foreach (var chain in entity.Chains.Where(x => x[0].Name == "HasIndex"))
            {
                var name = chain.LastOrDefault(x => x.Name is "HasDatabaseName" or "HasName")?.Arguments.FirstOrDefault() ?? chain[0].Arguments.ElementAtOrDefault(1);
                yield return new DeclaredIndex(type, entity.Entity, name, chain[0].Selected.ToList(), chain[0].At);
            }
        }
    }
}
