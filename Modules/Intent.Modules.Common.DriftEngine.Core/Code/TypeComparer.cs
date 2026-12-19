using System.Text.Json.Nodes;
using Intent.Metadata.Models;

namespace Intent.Modules.Common.DriftEngine.Code;

/// <summary>
/// The <c>type</c> comparer (rules.md, Language profiles): maps the model's type through the profile's types and
/// collections and compares it with the code's type ref. Nullability isn't part of it.
/// </summary>
internal static class TypeComparer
{
    /// <param name="declared">
    /// The name the code's type is declared with, when the code names it otherwise: an import's other name
    /// (<c>import type { FormSchema as AcmeFormSchema }</c>, or a barrel's <c>export { FormSchema as AcmeFormSchema }</c>).
    /// </param>
    /// <param name="codeOf">
    /// Whether the code's type is a model element's own code by what located it, though not of its name: an interface of the
    /// class a Domain Service located (<c>ICategoryService</c> for <c>CategoryService</c>).
    /// </param>
    public static bool Matches(ITypeReference model, TypeRefNode code, JsonNode profile, Func<TypeRefNode, string?>? declared = null,
        Func<ICanBeReferencedType, TypeRefNode, bool>? codeOf = null)
    {
        if (!model.IsCollection && IsWrittenAs(model, code, profile))
        {
            return true;
        }

        code = WithoutNullable(code, profile);

        // A primitive the profile writes in a collection's form (binary is byte[]) matches as written, before collections.
        if (!model.IsCollection && Written(model, profile) is { } whole && (whole.Contains(code.Text) || whole.Contains(code.QualifiedName)))
        {
            return true;
        }

        // A model that names one of the profile's collection forms itself, with its argument (a Type-Definition IQueryable given
        // Brand), states that type as the code writes it, not a collection of its item: IQueryable<Brand> is IQueryable<Brand>.
        if (!model.IsCollection && model.GenericTypeParameters?.Any() == true && CollectionItem(code, profile) is not null && !code.IsArray
            && ItemMatches(model, code, profile, declared, codeOf))
        {
            return true;
        }

        if (model.IsCollection)
        {
            // Many of a type held by a key, a Dictionary<string, Order>, is a collection of them, less precisely stated.
            if ((CollectionItem(code, profile) ?? KeyedItem(code, profile)) is not { } item)
            {
                return false;
            }

            // A collection of a type definition named as its items are written: int? for int?[].
            if (IsWrittenAs(model, item, profile))
            {
                return true;
            }

            code = WithoutNullable(item, profile);
        }
        else if (CollectionItem(code, profile) is not null)
        {
            return false;
        }

        return ItemMatches(model, code, profile, declared, codeOf);
    }

    /// <summary>An association end's multiplicity as the designer writes it: <c>1</c>, <c>0..1</c>, <c>*</c> or <c>1..*</c>.</summary>
    public static string Multiplicity(ITypeReference end) => end.IsCollection ? end.IsNullable ? "*" : "1..*" : end.IsNullable ? "0..1" : "1";

    /// <summary>Whether the code type is one of the profile's collection forms, nullability aside.</summary>
    public static bool IsCollection(TypeRefNode code, JsonNode profile) => CollectionItem(WithoutNullable(code, profile), profile) is not null;

    /// <summary>
    /// Whether the code type is the model's, but for being a collection or not: <c>ICollection&lt;Order&gt;</c> where the model
    /// says one <c>Order</c>, or the reverse. What a navigation states about its association end's multiplicity.
    /// </summary>
    public static bool MatchesButForCollection(ITypeReference model, TypeRefNode code, JsonNode profile)
    {
        var whole = WithoutNullable(code, profile);
        var item = CollectionItem(whole, profile);
        return (item is not null) != model.IsCollection && ItemMatches(model, item is null ? whole : WithoutNullable(item, profile), profile);
    }

    /// <summary>The code type, past any collection, is the model's type: a primitive as the profile writes it, an element by name.</summary>
    private static bool ItemMatches(ITypeReference model, TypeRefNode code, JsonNode profile, Func<TypeRefNode, string?>? declared = null,
        Func<ICanBeReferencedType, TypeRefNode, bool>? codeOf = null)
    {
        if (model.Element is not { } element)
        {
            return false;
        }

        // Any value is an object: the model's object is less precise than whatever the code says, but true, so it isn't drift.
        if (element is { SpecializationType: "Type-Definition", Name: "object" })
        {
            return true;
        }

        if (code.IsAnonymous)
        {
            return Shaped(model, element, code, profile);
        }

        // A primitive is a type definition the profile maps; a modelled element compares by name, unresolved. A literal type, or
        // a union of them, is the primitive its values are (TypeScript's 'en' is a string), less precise but true.
        if (Written(model, profile) is { } written)
        {
            return written.Contains(code.QualifiedName) || written.Contains(code.Text) || Widened(code, profile) is { } widened && written.Contains(widened);
        }

        if (IsWrittenAs(model, code, profile))
        {
            return true;
        }

        // Type arguments count only when the model states them: Paged<Order> isn't Paged<Product>. An array carries its item's
        // name, so an array item (T[] in T[][]) is never the element by name. A model's object argument, which a designer
        // gives every type parameter it isn't told otherwise, is true of any argument, and of one the code leaves to its default
        // (TypeScript's FormCommonConfig for FormCommonConfig<TValues = FormValues>): less precise, but true.
        var arguments = model.GenericTypeParameters?.ToList() ?? [];
        return !code.IsArray && (Named(element.Name, code) || declared?.Invoke(code) == element.Name || codeOf?.Invoke(element, code) == true) && (arguments.Count == 0 ||
            code.Arguments.Count <= arguments.Count && arguments.Select((x, i) => IsObject(x) || i < code.Arguments.Count && Matches(x, code.Arguments[i], profile, declared, codeOf)).All(x => x));
    }

    private static bool IsObject(ITypeReference model) => model.Element is { SpecializationType: "Type-Definition", Name: "object" } && !model.IsCollection;

    /// <summary>
    /// The code type is the element's by name: an element named for a library's type with its namespace
    /// (<c>Acme.Client.Service.Models.WebsiteClient</c>, which a model types a DTO field with) is the type the code
    /// writes qualified, or by its own name.
    /// </summary>
    private static bool Named(string name, TypeRefNode code) =>
        code.Name == name || name.Contains('.') && (code.QualifiedName == name || code.Text == name || name.EndsWith("." + code.Name, StringComparison.Ordinal));

    /// <summary>
    /// An anonymous type is the model's <c>object</c>, or a modelled type of its shape: the same members, by name with case
    /// aside (as JSON names them), each of the member's type where the code says it.
    /// </summary>
    private static bool Shaped(ITypeReference model, ICanBeReferencedType element, TypeRefNode code, JsonNode profile)
    {
        if (Written(model, profile) is { } written)
        {
            return written.Contains("object");
        }

        if (element is not IElement shaped)
        {
            return false;
        }

        var members = shaped.ChildElements
            .Where(x => x.TypeReference?.Element is not null && !x.SpecializationType.Contains("Operation", StringComparison.Ordinal) && x.SpecializationType != "Constructor")
            .ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
        return members.Count == code.Members.Count
               && code.Members.All(x => members.TryGetValue(x.Name, out var member) && (x.Type is null || Matches(member.TypeReference, x.Type, profile)));
    }

    /// <summary>
    /// A type definition the profile doesn't map, named as the code writes the type (<c>Func&lt;Task&gt;</c>, <c>int?</c>, a
    /// tuple's <c>(string Enabled, string Latest)</c>), is that type, nullability included. A plain name is compared as a name,
    /// with the type arguments the model states.
    /// </summary>
    private static bool IsWrittenAs(ITypeReference model, TypeRefNode code, JsonNode profile) =>
        model.Element is { SpecializationType: "Type-Definition" } element && element.Name.IndexOfAny(['<', '[', '?', '(']) >= 0 && Written(model, profile) is null
        && element.Name.Replace(" ", "") == code.Text.Replace(" ", "");

    /// <summary>
    /// The primitive a literal type's values are, as the profile's <c>literals</c> writes it (TypeScript's <c>'en'</c> is a
    /// <c>string</c>, <c>4</c> a <c>number</c>): a literal's, or a union's whose members are all literals of one primitive,
    /// nulls aside (<c>'SIZE' | 'TOPPING'</c>). Null for any other type.
    /// </summary>
    private static string? Widened(TypeRefNode code, JsonNode profile)
    {
        if (code.Literal is { Kind: var kind })
        {
            return profile["literals"]?[kind]?.GetValue<string>();
        }

        var nulls = (profile["nullable"]?["unionMembers"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToHashSet() ?? [];
        var widened = code.Union.Where(x => !nulls.Contains(x.Text)).Select(x => x.Literal is null ? null : Widened(x, profile)).Distinct().ToList();
        return widened is [{ } only] ? only : null;
    }

    /// <summary>
    /// The type a code type keeps some of the values of, the profile's <c>subsets</c> (TypeScript's <c>Exclude&lt;T, U&gt;</c> and
    /// <c>Extract&lt;T, U&gt;</c>): its first argument. Null for any other type.
    /// </summary>
    public static TypeRefNode? SubsetOf(TypeRefNode code, JsonNode profile) =>
        code.Arguments.Count > 0 && (profile["subsets"] as JsonArray)?.Any(x => x!.GetValue<string>() == code.Name) == true ? code.Arguments[0] : null;

    /// <summary>How the profile writes the model's type, when it's a primitive (a type definition the profile maps).</summary>
    private static IReadOnlyList<string>? Written(ITypeReference model, JsonNode profile) =>
        model.Element is { SpecializationType: "Type-Definition" } element && profile["types"]?[element.Name] is JsonArray names
            ? names.Select(x => x!.GetValue<string>()).ToList()
            : null;

    private static TypeRefNode WithoutNullable(TypeRefNode code, JsonNode profile)
    {
        // A union with what only makes it nullable (TypeScript's string | null) is its one other member, written once or more
        // (string | null | string is string | null).
        if (code.Union.Count > 0)
        {
            var nulls = (profile["nullable"]?["unionMembers"] as JsonArray)?.Select(x => x!.GetValue<string>()).ToHashSet() ?? [];
            return code.Union.Where(x => !nulls.Contains(x.Text)).DistinctBy(x => x.Text).ToList() is [var only] ? WithoutNullable(only, profile) : code;
        }

        if (code.NullableMarked)
        {
            return new TypeRefNode { Text = code.Text.TrimEnd('?'), Name = code.Name, QualifiedName = code.QualifiedName, Arguments = code.Arguments, IsArray = code.IsArray, IsPredefinedValueType = code.IsPredefinedValueType, Language = code.Language };
        }

        var wrappers = (profile["nullable"]?["wrappers"] as JsonArray)?.Select(x => x!.GetValue<string>().Split('<')[0]) ?? [];
        if (wrappers.Contains(code.Name) && code.Arguments.Count == 1)
        {
            return code.Arguments[0];
        }

        // A wrapper that keeps its type's shape (TypeScript's Readonly<T> and Partial<T>, Python's Annotated[T, ...] and
        // Final[T], the profile's sameShape) is its type to the model, which states no readonly or optional members.
        var sameShape = (profile["sameShape"] as JsonArray)?.Select(x => x!.GetValue<string>()) ?? [];
        return code.Arguments.Count > 0 && sameShape.Contains(code.Name) ? WithoutNullable(code.Arguments[0], profile) : code;
    }

    /// <summary>Whether the code type is one of the profile's keyed collection forms (<c>Dictionary&lt;K, T&gt;</c>), nullability aside.</summary>
    public static bool IsKeyedCollection(TypeRefNode code, JsonNode profile) => KeyedItem(WithoutNullable(code, profile), profile) is not null;

    /// <summary>The item a keyed collection holds, nullability aside; null when the code type is none.</summary>
    public static TypeRefNode? KeyedItemOf(TypeRefNode code, JsonNode profile) => KeyedItem(WithoutNullable(code, profile), profile);

    /// <summary>
    /// The item type, when the code type is one of the profile's keyed collection forms (<c>keyedCollections</c>): the values it
    /// holds by their keys, <c>Order</c> of a <c>Dictionary&lt;string, Order&gt;</c>, and the items of each value when it is a
    /// collection of them, <c>Order</c> of a <c>Dictionary&lt;string, List&lt;Order&gt;&gt;</c>.
    /// </summary>
    private static TypeRefNode? KeyedItem(TypeRefNode code, JsonNode profile)
    {
        foreach (var form in (profile["keyedCollections"] as JsonArray)?.Select(x => x!.GetValue<string>()) ?? [])
        {
            var open = form.IndexOf('<');
            if (open <= 0 || form[..open] != code.Name)
            {
                continue;
            }

            var parameters = form[(open + 1)..^1].Split(',', StringSplitOptions.TrimEntries);
            var at = Array.IndexOf(parameters, "T");
            if (at >= 0 && parameters.Length == code.Arguments.Count)
            {
                var value = WithoutNullable(code.Arguments[at], profile);
                return CollectionItem(value, profile) ?? value;
            }
        }

        return null;
    }

    /// <summary>The item type, when the code type is one of the profile's collection forms.</summary>
    private static TypeRefNode? CollectionItem(TypeRefNode code, JsonNode profile)
    {
        if (code.IsArray)
        {
            return code.Arguments[0];
        }

        var forms = (profile["collections"] as JsonArray)?.Select(x => x!.GetValue<string>()).Where(x => x.EndsWith("<T>", StringComparison.Ordinal)).Select(x => x[..^3]);
        return code.Arguments.Count == 1 && forms?.Contains(code.Name) == true ? code.Arguments[0] : null;
    }
}
