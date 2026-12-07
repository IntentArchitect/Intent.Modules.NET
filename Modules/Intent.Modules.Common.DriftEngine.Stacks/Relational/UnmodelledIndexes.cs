using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Relational;

/// <summary>
/// An index the code declares, as its framework's reader finds it: what <see cref="UnmodelledIndexes"/> asks the model for.
/// </summary>
/// <param name="Type">The mapped type it is on; null when the code names its entity and no type of that name is read.</param>
/// <param name="Entity">The entity it is on, as the code names it.</param>
/// <param name="Name">Its database name when the code gives one; null for an unnamed index.</param>
/// <param name="Columns">Its columns as the code writes them.</param>
/// <param name="At">Where it is declared: the index claims of an index the model describes read from here.</param>
internal sealed record DeclaredIndex(TypeNode? Type, string Entity, string? Name, IReadOnlyList<string> Columns, Span At);

/// <summary>
/// <c>unmodelled.index</c>: an index the code declares in checked code that no index claim read, so no Index element or Index
/// stereotype describes it, whatever maps it: EF Core's <c>HasIndex</c>, JPA's <c>@Index</c>, <c>@UniqueConstraint</c> and
/// <c>@Column(unique = true)</c>, SQLAlchemy's <c>Index(...)</c>, <c>UniqueConstraint(...)</c> and
/// <c>mapped_column(index=True)</c> or <c>unique=True</c>. An index is a part of the class it is on, so Members turns the rule
/// on. It is named by its database name, else by its entity and columns. Only an index claim's reading describes an index: a
/// column's claims read on the same line as <c>mapped_column(index=True)</c> say nothing of the index.
/// </summary>
internal sealed class UnmodelledIndexes : IOptInRule
{
    public string Id => "unmodelled.index";

    public string? What => "Members";

    public IEnumerable<UnmodelledCode> Find(RuleContext context)
    {
        var described = context.Claims
            .Where(x => x.Kind.StartsWith("index.", StringComparison.Ordinal) && x.Reading is { At: not null, From: not "absent" })
            .Select(x => x.Reading!.At!)
            .ToLookup(x => x.File, StringComparer.Ordinal);
        var declared = EfCore.EfCoreIndexes.Of(context.Code)
            .Concat(Jpa.JpaClaims.Indexes(context.Code))
            .Concat(SqlAlchemy.SqlAlchemySite.Of(context.Code)?.DeclaredIndexes() ?? []);
        foreach (var index in declared)
        {
            if (!context.Scope.Checks(index.At.File) || described[index.At.File].Any(x => Inside(index.At, x)))
            {
                continue;
            }

            var owner = index.Type is null ? null : context.ElementOf(index.Type);
            var shown = index.Name ?? $"{index.Entity}({string.Join(", ", index.Columns)})";
            yield return new UnmodelledCode(owner?.Designer ?? "Domain", index.At, shown,
                $"The index `{shown}` on `{index.Entity}` isn't in the model. Model it as an Index on `{index.Entity}`, or add an exception with a reason to its rule.",
                owner?.Element.Id, index.Entity);
        }
    }

    /// <summary>
    /// A reading is the index's when it starts inside the index: by line and column where both say their columns, as two
    /// indexes can share a line (<c>__table_args__ = (Index(...), UniqueConstraint(...))</c>), else by line.
    /// </summary>
    private static bool Inside(Span index, Span reading)
    {
        if (index.Column is not { } column || reading.Column is not { } at)
        {
            return reading.Line >= index.Line && reading.Line <= (index.EndLine ?? index.Line);
        }

        var end = (index.EndLine ?? index.Line, index.EndColumn ?? int.MaxValue);
        return (reading.Line, at).CompareTo((index.Line, column)) >= 0 && (reading.Line, at).CompareTo(end) <= 0;
    }
}
