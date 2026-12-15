using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Interactions;
using Intent.Modules.Common.DriftEngine.Stacks.Python;

namespace Intent.Modules.Common.DriftEngine.Stacks.SqlAlchemy;

/// <summary>
/// How SQLAlchemy's declarative mapping states the relational claims (<see cref="Relational.RelationalExtension"/>), as
/// <c>intent.efcore</c> and <c>intent.jpa</c> read theirs: a class with a <c>__tablename__</c> or a <c>DeclarativeBase</c> is
/// persisted, its <c>mapped_column(...)</c>s its columns, its <c>relationship(...)</c>s its navigations, a <c>ForeignKey</c> its
/// relationship's key. An attribute's type is the <c>T</c> of its <c>Mapped[T]</c>, nullable when <c>T</c> is a union with
/// <c>None</c>. A service's data access through a <c>Session</c> (<c>select(Order)</c>, <c>session.get(Order, id)</c>) queries the
/// entity. It answers only for a declarative class.
/// </summary>
public sealed class SqlAlchemyExtension : IDriftExtension
{
    public string Id => "intent.sqlalchemy";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["python"];

    public IEnumerable<ICodeReader> Readers { get; } = [new SqlAlchemyReader()];

    public IEnumerable<IMemberRefiner> Refiners { get; } = [new MappedTypes()];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new SqlAlchemyClaims(), new SessionAccess()];
}

/// <summary>A <c>mapped_column(...)</c>, a classic <c>Column(...)</c>, or a bare <c>Mapped[T]</c> annotation, of a declarative class.</summary>
internal sealed class SqlColumn(MemberNode member, CallNode? call)
{
    public MemberNode Member { get; } = member;

    public CallNode? Call { get; } = call;

    public string Name => Member.Name;

    public Span At => Call?.At ?? Member.At;

    private IEnumerable<ValueNode> Positional => Call?.Arguments.Where(x => x.Name is null) ?? [];

    public string? Flag(string name) => Call?.Arguments.FirstOrDefault(x => x.Name == name)?.Literal?.Value;

    /// <summary>Where a keyword argument is given: <c>index=True</c>'s place.</summary>
    public Span? FlagAt(string name) => Call?.Arguments.FirstOrDefault(x => x.Name == name)?.At;

    /// <summary>Its column's name: the name <c>mapped_column("customer_id", ...)</c> gives it, else the attribute's.</summary>
    public string ColumnName => Positional.FirstOrDefault()?.Literal is { Kind: "string", Value: { } column } ? column : Name;

    public bool PrimaryKey => Flag("primary_key") == "true";

    public bool Unique => Flag("unique") == "true";

    public bool Index => Flag("index") == "true";

    /// <summary>The <c>ForeignKey("table.column")</c> it is given, if any.</summary>
    public string? ForeignKey => Positional.SelectMany(x => x.Creations).FirstOrDefault(x => x.Type.Name == "ForeignKey")?.Arguments.FirstOrDefault()?.Literal?.Value;

    /// <summary>
    /// The column type it is given: <c>String(100)</c>, <c>Text</c>, <c>UTCDateTime()</c>, or what a helper it calls returns
    /// (<c>_enum_column(Status)</c> returning <c>Enum</c>). Null when the annotation decides it.
    /// </summary>
    public (string Name, ValueNode Value, CreationNode? Creation)? ColumnType
    {
        get
        {
            foreach (var argument in Positional)
            {
                if (argument.Creations.FirstOrDefault() is { } creation)
                {
                    if (creation.Type.Name == "ForeignKey")
                    {
                        continue;
                    }

                    return (creation.Type.Name, argument, creation);
                }

                if (argument.Call is { } helper)
                {
                    return (helper.Target?.Member.Type?.Name ?? helper.Name, argument, null);
                }

                if (argument.Literal is null && argument.Text.Length > 0 && char.IsUpper(argument.Text.Split('.')[^1][0]) && !argument.Text.Contains('('))
                {
                    return (argument.Text.Split('.')[^1], argument, null);
                }
            }

            return null;
        }
    }
}

/// <summary>A declarative class: its table, columns, relationships and indexes.</summary>
internal sealed record SqlEntity(TypeNode Type, MemberNode? TableName, List<SqlColumn> Columns, List<(MemberNode Member, CallNode Call)> Relationships)
{
    public string? Table => TableName?.Value?.Literal?.Value;

    /// <summary>
    /// Its indexes and unique constraints: <c>mapped_column(index=True)</c> or <c>unique=True</c>, an <c>Index(...)</c> or
    /// <c>UniqueConstraint(...)</c> in its <c>__table_args__</c>, and an <c>Index(...)</c> at a module's top level on its columns.
    /// </summary>
    public List<SqlIndex> Indexes { get; } = [];

    public SqlColumn? Column(string name) => Columns.FirstOrDefault(x => x.Name == name);

    /// <summary>The attribute a column is: by its column's name, else by the attribute's own.</summary>
    public string AttributeOf(string column) => (Columns.FirstOrDefault(x => x.ColumnName == column) ?? Column(column))?.Name ?? column;
}

/// <summary>An index or unique constraint, its columns as the code writes them.</summary>
internal sealed record SqlIndex(string? Name, IReadOnlyList<string> Columns, bool Unique, Span At);

/// <summary>The SQLAlchemy declarative mapping the code states, read once per run.</summary>
internal sealed class SqlAlchemySite
{
    public Dictionary<TypeNode, SqlEntity> Entities { get; } = [];

    public static SqlAlchemySite? Of(CodeGraph graph) => graph.Get<SqlAlchemySite>();

    public SqlEntity? EntityOf(MemberNode? member) => member is null ? null : Entities.Values.FirstOrDefault(x => x.Type.Members.Contains(member));

    internal static SqlAlchemySite? Read(CodeGraph graph)
    {
        // A file that imports sqlalchemy: another library's mapped_column isn't SQLAlchemy's.
        var files = graph.Files.Where(x => x.Imports.Any(i => i.Target == "sqlalchemy" || i.Target.StartsWith("sqlalchemy.", StringComparison.Ordinal))).Select(x => x.Path).ToHashSet(StringComparer.Ordinal);
        if (files.Count == 0)
        {
            return null;
        }

        var site = new SqlAlchemySite();
        foreach (var type in graph.Types.Where(x => x.Kind == "class" && x.Files.Any(files.Contains)))
        {
            var tableName = type.Members.FirstOrDefault(x => x.Name == "__tablename__");
            var supertypes = graph.Supertypes(type);
            var declarative = supertypes.Contains("DeclarativeBase") || supertypes.Contains("DeclarativeBaseNoMeta");
            // The declarative base itself, and an abstract or mixin class, has no table of its own.
            if (tableName is null && (!declarative || type.IsAbstract || type.BaseTypes.Any(x => x.Name is "DeclarativeBase" or "DeclarativeBaseNoMeta")))
            {
                continue;
            }

            var columns = new List<SqlColumn>();
            var relationships = new List<(MemberNode, CallNode)>();
            foreach (var member in type.Members.Where(x => x.Kind == "field" && !(x.Name.StartsWith("__", StringComparison.Ordinal) && x.Name.EndsWith("__", StringComparison.Ordinal))))
            {
                var call = member.Value?.Call;
                if (call?.Name == "relationship")
                {
                    relationships.Add((member, call));
                }
                else if (call?.Name is "mapped_column" or "Column")
                {
                    columns.Add(new SqlColumn(member, call));
                }
                else if (member.Type?.Name == "Mapped" && member.Value is null)
                {
                    columns.Add(new SqlColumn(member, null));
                }
            }

            var entity = site.Entities[type] = new SqlEntity(type, tableName, columns, relationships);
            entity.Indexes.AddRange(columns.Where(x => x.Index || x.Unique)
                .Select(x => new SqlIndex(null, [x.ColumnName], x.Unique, x.FlagAt(x.Unique ? "unique" : "index") ?? x.At)));
            if (type.Members.FirstOrDefault(x => x.Name == "__table_args__")?.Value is { } args)
            {
                // A tuple of constraints, its last item perhaps a dict of options.
                foreach (var item in args.Items.Count > 0 ? args.Items : [args])
                {
                    if (item.Creations.FirstOrDefault(x => x.Type.Name is "Index" or "UniqueConstraint") is { } creation && IndexOf(creation) is { } index)
                    {
                        entity.Indexes.Add(index);
                    }
                }
            }
        }

        // Index("ix_orders_customer", Order.customer_id) at a module's top level is on the class its columns name.
        foreach (var file in graph.Files.Where(x => files.Contains(x.Path)))
        {
            foreach (var creation in file.TopLevel?.Creations.Where(x => x.Type.Name == "Index") ?? [])
            {
                var on = creation.Arguments.Where(x => x.Name is null).Skip(1).Select(x => x.Text).FirstOrDefault(IsPath)?.Split('.')[0];
                if (site.Entities.Values.FirstOrDefault(x => x.Type.Name == on) is { } entity && IndexOf(creation) is { } index)
                {
                    entity.Indexes.Add(index);
                }
            }
        }

        return site.Entities.Count == 0 ? null : site;
    }

    /// <summary>The indexes every declarative class declares, for <see cref="Relational.UnmodelledIndexes"/>.</summary>
    public IEnumerable<Relational.DeclaredIndex> DeclaredIndexes() =>
        Entities.Values.SelectMany(e => e.Indexes.Select(x => new Relational.DeclaredIndex(e.Type, e.Type.Name, x.Name, x.Columns, x.At)));

    /// <summary>
    /// <c>Index("ix_name", "customer_id", unique=True)</c>, its columns a column's name or an attribute
    /// (<c>Order.customer_id</c>, <c>Order.__table__.c.customer_id</c>); <c>UniqueConstraint("a", "b", name="uq_name")</c>.
    /// An expression column (<c>func.lower(Order.email)</c>) names no column, and is left out.
    /// </summary>
    private static SqlIndex? IndexOf(CreationNode creation)
    {
        var positional = creation.Arguments.Where(x => x.Name is null).ToList();
        string? Named(string name) => creation.Arguments.FirstOrDefault(x => x.Name == name)?.Literal?.Value;
        static string? ColumnOf(ValueNode value) =>
            value.Literal is { Kind: "string", Value: { } column } ? column : value.Literal is null && IsPath(value.Text) ? value.Text.Split('.')[^1] : null;

        var index = creation.Type.Name == "Index";
        var columns = positional.Skip(index ? 1 : 0).Select(ColumnOf).OfType<string>().ToList();
        return columns.Count == 0 ? null
            : index ? new SqlIndex(positional[0].Literal?.Value, columns, Named("unique") == "true", creation.At)
            : new SqlIndex(Named("name"), columns, true, creation.At);
    }

    /// <summary>A dotted name: <c>Order.customer_id</c>.</summary>
    private static bool IsPath(string? text) =>
        !string.IsNullOrEmpty(text) && text.Split('.').All(x => x.Length > 0 && (char.IsLetter(x[0]) || x[0] == '_') && x.All(c => char.IsLetterOrDigit(c) || c == '_'));
}

internal sealed class SqlAlchemyReader : ICodeReader
{
    public void Read(CodeGraph graph)
    {
        if (SqlAlchemySite.Read(graph) is { } site)
        {
            graph.Set(site);
            graph.Tracked.UnionWith(site.Entities.Keys);
            foreach (var (member, call) in site.Entities.Values.SelectMany(x => x.Relationships))
            {
                graph.Cascades[member] = CascadeOf(call);
            }
        }
    }

    /// <summary>
    /// What a session saves through a <c>relationship(...)</c> (<see cref="CodeGraph.Cascades"/>), from its <c>cascade</c>: by
    /// default <c>save-update, merge</c>, so a new object appended to, or set on, a loaded parent's relationship is added to
    /// the session and inserted at the flush; <c>delete-orphan</c> also deletes one removed. A <c>cascade</c> without
    /// <c>save-update</c> or <c>all</c> inserts nothing, and a <c>viewonly=True</c> relationship saves nothing.
    /// </summary>
    private static Cascade CascadeOf(CallNode relationship)
    {
        string? Keyword(string name) => relationship.Arguments.FirstOrDefault(x => x.Name == name) is { } argument ? argument.Literal?.Value ?? argument.Text : null;
        if (Keyword("viewonly") is "True" or "true")
        {
            return Cascade.None;
        }

        var cascade = (Keyword("cascade") ?? "save-update, merge").Split([',', ' '], StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        return (cascade.Contains("all") || cascade.Contains("save-update") ? Cascade.Inserts : Cascade.None)
               | (cascade.Contains("delete-orphan") ? Cascade.DeletesOrphans : Cascade.None);
    }
}

/// <summary>
/// A declarative attribute is the <c>T</c> of its <c>Mapped[T]</c>, as SQLAlchemy reads it: nullable when <c>T</c> is a union
/// with <c>None</c> or <c>Optional</c>, unless its <c>mapped_column(nullable=...)</c> says otherwise.
/// </summary>
internal sealed class MappedTypes : IMemberRefiner
{
    public IReadOnlyCollection<string> Kinds { get; } = ["member.type", "member.nullable"];

    public MemberNode? Refine(ClaimContext context)
    {
        var member = context.Member;
        if (member?.Type is not { Name: "Mapped", Arguments: [var inner] } || SqlAlchemySite.Of(context.Code)?.EntityOf(member) is not { } entity)
        {
            return null;
        }

        var stated = entity.Columns.FirstOrDefault(x => x.Member == member)?.Flag("nullable");
        var type = new TypeRefNode
        {
            Text = inner.Text,
            Name = inner.Name,
            QualifiedName = inner.QualifiedName,
            Arguments = inner.Arguments,
            Union = inner.Union,
            IsArray = inner.IsArray,
            Literal = inner.Literal,
            Language = inner.Language,
            Nullable = stated is "true" or "false" ? stated : PythonTypes.Nullability(inner)
        };
        return member with { Type = type };
    }
}

/// <summary>
/// The Domain's persistence as a declarative class states it: that it is mapped, its table and key, each attribute's column,
/// SQL type, text type and length, its indexes and unique constraints (<c>index=True</c>, <c>unique=True</c>, <c>Index(...)</c> and
/// <c>UniqueConstraint(...)</c> in <c>__table_args__</c> or at a module's top level),
/// and each relationship's foreign key and navigability.
/// </summary>
internal sealed class SqlAlchemyClaims : IClaimReader
{
    /// <summary>Column types SQLAlchemy maps an annotation to anyway: given without a length, they restate the default.</summary>
    private static readonly HashSet<string> Defaults =
        ["String", "Unicode", "Text", "UnicodeText", "Enum", "Integer", "BigInteger", "SmallInteger", "Boolean", "Float", "Numeric", "DateTime", "Date", "Time", "Uuid", "LargeBinary"];

    public IReadOnlyCollection<string> Kinds { get; } =
    [
        "entity.persisted", "table.name", "table.kind", "key", "index.columns", "index.unique", "index.name",
        "column.mapped", "column.type", "column.textType", "column.maxLength", "relationship.foreignKey", "relationship.navigable"
    ];

    public ClaimReading? Read(ClaimContext context)
    {
        if (SqlAlchemySite.Of(context.Code) is not { } site)
        {
            return null;
        }

        switch (context.Kind)
        {
            case "relationship.foreignKey" or "relationship.navigable":
                return Relationship(context, site);
            case "column.mapped" or "column.type" or "column.textType" or "column.maxLength":
                return Column(context, site);
            case "index.columns" or "index.unique" or "index.name":
                return Index(context, site);
        }

        if (context.Type is not { } type || !site.Entities.TryGetValue(type, out var entity))
        {
            return null;
        }

        switch (context.Kind)
        {
            case "entity.persisted":
                return ClaimReading.Stated("true", entity.TableName?.At ?? type.At);
            case "table.name":
                return entity.Table is { } table ? ClaimReading.Stated(table, entity.TableName!.At) : ClaimReading.Absent(type.At);
            case "table.kind":
                return entity.Table is null ? ClaimReading.Absent(type.At) : ClaimReading.Stated("Table", entity.TableName!.At);
            case "key":
            {
                var keys = entity.Columns.Where(x => x.PrimaryKey).ToList();
                return keys.Count == 0 ? ClaimReading.Absent(type.At) : ClaimReading.Stated(string.Join(", ", keys.Select(x => x.Name)), keys[0].At);
            }
            default:
                return null;
        }
    }

    /// <summary>
    /// An index the model states on an attribute (its Index stereotype) or as an Index element, against the class's
    /// (<see cref="SqlEntity.Indexes"/>), found by its name, else by its columns, each mapped back to its attribute.
    /// </summary>
    private static ClaimReading? Index(ClaimContext context, SqlAlchemySite site)
    {
        // The Index stereotypes' index is a claim on the class itself; an Index element is in its class.
        var element = context.Element;
        var stated = context.ExpectedValue as Relational.ModelIndex;
        var owner = stated is null ? context.Owner(element) : element;
        if (owner is null || context.TypeOf(owner) is not { } type || !site.Entities.TryGetValue(type, out var entity))
        {
            return null;
        }

        var expected = stated is null ? context.ClaimOn(element, "index.columns")?.Expected : string.Join(", ", stated.Columns);
        var name = stated is null ? element.SpecializationType == "Index" ? element.Name : null : stated.Name;
        var declared = entity.Indexes.Select(x => (Index: x, Columns: string.Join(", ", x.Columns.Select(entity.AttributeOf)))).ToList();
        var found = declared.FirstOrDefault(x => name is not null && x.Index.Name == name).Index
                    ?? declared.FirstOrDefault(x => expected is not null && x.Columns == expected).Index;
        if (found is null)
        {
            // No such index, which index.columns reports; without one nothing is unique or named.
            var column = entity.Column(expected ?? "");
            return context.Kind == "index.columns"
                ? ClaimReading.Absent(column?.At ?? type.At)
                : ClaimReading.CantVerify("unresolved", $"`{type.Name}` has no index on `{expected}` to read its {(context.Kind == "index.unique" ? "uniqueness" : "name")} from.", column?.At ?? type.At);
        }

        return context.Kind switch
        {
            "index.columns" => ClaimReading.Stated(string.Join(", ", found.Columns.Select(entity.AttributeOf)), found.At),
            "index.unique" => ClaimReading.Stated(found.Unique ? "true" : "false", found.At),
            _ => found.Name is { } indexName ? ClaimReading.Stated(indexName, found.At) : ClaimReading.Absent(found.At)
        };
    }

    private static ClaimReading? Column(ClaimContext context, SqlAlchemySite site)
    {
        if (context.Member is not { } member || site.EntityOf(member) is not { } entity)
        {
            return null;
        }

        var column = entity.Columns.FirstOrDefault(x => x.Member == member);
        if (context.Kind == "column.mapped")
        {
            return column is null ? ClaimReading.Absent(member.At, "false") : ClaimReading.Stated("true", column.At);
        }

        if (column is null)
        {
            return null;
        }

        var type = column.ColumnType;
        switch (context.Kind)
        {
            case "column.type":
                if (type is not { } given)
                {
                    return string.IsNullOrEmpty(context.Expected) ? null : ClaimReading.Absent(column.At);
                }

                // Unset in the model: a type that only restates the annotation's mapping (a String the Text Constraints describe, an
                // Enum column for an enum attribute) isn't a column type of its own.
                return string.IsNullOrEmpty(context.Expected) && Defaults.Contains(given.Name)
                    ? ClaimReading.Defaulted(given.Name, given.Value.At)
                    : ClaimReading.Stated(given.Name, given.Value.At);
            case "column.textType":
                return type is { Name: "Text" or "UnicodeText" } text
                    ? ClaimReading.Stated("TEXT", text.Value.At)
                    : ClaimReading.Defaulted("DEFAULT", type?.Value.At ?? column.At);
            default:
            {
                var length = type is { Name: "String" or "Unicode" or "VARCHAR" or "NVARCHAR", Creation: { } creation }
                    ? creation.Arguments.FirstOrDefault(x => x.Name is null or "length")?.Literal?.Value
                    : null;
                return length is null ? ClaimReading.Absent(type?.Value.At ?? column.At) : ClaimReading.Stated(length, type!.Value.Value.At);
            }
        }
    }

    private static ClaimReading? Relationship(ClaimContext context, SqlAlchemySite site)
    {
        if (context.Element is not IAssociationEnd end || context.Owner(end) is not { } owner || end.TypeReference.Target() is not IElement other
            || context.TypeOf(owner) is not { } ownerType || context.TypeOf(other) is not { } otherType
            || !site.Entities.TryGetValue(ownerType, out var ownerEntity) || !site.Entities.TryGetValue(otherType, out var otherEntity))
        {
            return null;
        }

        if (context.Kind == "relationship.navigable")
        {
            return ownerEntity.Relationships.FirstOrDefault(x => x.Member.Name == end.Name) is { Call: { } call }
                ? ClaimReading.Stated("true", call.At)
                : ClaimReading.Absent(ownerType.At, "false");
        }

        // The foreign key is on whichever side references the other's table.
        foreach (var (dependent, principal) in new[] { (otherEntity, ownerEntity), (ownerEntity, otherEntity) })
        {
            var keys = dependent.Columns.Where(x => x.ForeignKey is { } key && principal.Table is { } table && key.Split('.')[0] == table).ToList();
            if (keys.Count > 0)
            {
                return ClaimReading.Stated(string.Join(", ", keys.Select(x => x.Name)), keys[0].At);
            }
        }

        return ClaimReading.Absent(otherType.At);
    }
}

/// <summary>
/// A service's data access through SQLAlchemy's <c>Session</c>, which names the entity as a value rather than through a
/// repository of it: <c>select(Order)</c>, <c>select(Order.total)</c>, <c>session.get(Order, id)</c>, <c>session.query(Order)</c>
/// query it, and an entity it loads that is then changed (<c>order.status = ...</c>, <c>setattr(order, ...)</c>) or merged is
/// updated. Read after the stock reading: only what that doesn't find is looked for.
/// </summary>
internal sealed class SessionAccess : IClaimReader
{
    private static readonly HashSet<string> Selects = ["select", "select_from", "query", "get", "get_one"];

    public IReadOnlyCollection<string> Kinds { get; } = ["intent.queries", "intent.updates"];

    public ClaimReading? Read(ClaimContext context)
    {
        var stock = context.ReadNext();
        if (stock is { From: "compared:same" or "found" } || SqlAlchemySite.Of(context.Code) is not { } site
            || context.Element is not IAssociationEnd { TypeReference.Element: IElement target } end || Reach.Source(context, end) is not { } source)
        {
            return stock;
        }

        var entity = target.SpecializationType == "Class" ? target : context.Owner(target) ?? target;
        if (!site.Entities.Keys.Any(x => x.Name == entity.Name))
        {
            return stock;
        }

        var reached = Reach.From(context, source, out var own);
        if (own == 0)
        {
            return stock;
        }

        Span? queried = null, changed = null;
        foreach (var (_, member) in reached)
        {
            queried ??= member.Calls.FirstOrDefault(x => Selects.Contains(x.Name) && x.Arguments.FirstOrDefault() is { } first && Names(first, entity.Name))?.At;
            changed ??= member.Calls.FirstOrDefault(x => x.Name == "merge" && x.Arguments.Any(a => a.Types.Any(t => t.Name == entity.Name)))?.At
                        ?? member.Body?.Assignments.FirstOrDefault(x => x.Receiver?.Types.Any(t => t.Name == entity.Name) == true)?.At;
        }

        var at = context.Kind == "intent.queries" ? queried : queried is not null ? changed : null;
        return at is { } found ? ClaimReading.Compared("present", found, true) : stock;
    }

    /// <summary>The value is the entity's class, or one of its columns (<c>Order.total</c>).</summary>
    private static bool Names(ValueNode value, string entity) =>
        value.Text == entity || value.Text.StartsWith(entity + ".", StringComparison.Ordinal) || value.Field?.Type.Name == entity;
}
