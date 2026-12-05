using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScript;

/// <summary>
/// The names a TypeScript or JavaScript file's code refers to (<see cref="FileNode.References"/>), as the C# reader records
/// C#'s: each name written where only a type can be (a type annotation's <c>HttpClient</c>, a type argument, an
/// <c>extends</c> or <c>implements</c>, a creation's <c>new Date()</c>), each chain of names a property access writes up to a
/// call or anything that isn't a name (<c>console.log</c>, <c>fs.promises.readFile</c>), and a function called by its bare
/// name (<c>eval(code)</c>, <c>fetch(url)</c>), a decorator's too. Imports and exports refer to nothing; a global's name is
/// as written, since no import names it.
/// </summary>
internal static class TypeScriptReferences
{
    public static IReadOnlyList<NameRefNode> Of(TypeScriptNode root)
    {
        var references = new List<NameRefNode>();
        foreach (var node in root.Descendants())
        {
            if (node.Ancestors().Any(x => x.Kind is "ImportDeclaration" or "ImportEqualsDeclaration" or "ExportDeclaration" or "TypeQuery"))
            {
                continue;
            }

            switch (node.Kind)
            {
                case "TypeReference" when Name(node["typeName"]) is { } type:
                    references.Add(new NameRefNode(type, true, node["typeName"]!.Span));
                    break;
                case "ExpressionWithTypeArguments" when Name(node["expression"]) is { } heritage:
                    references.Add(new NameRefNode(heritage, true, node["expression"]!.Span));
                    break;
                case "NewExpression" when Name(node["expression"]) is { } created:
                    references.Add(new NameRefNode(created, true, node["expression"]!.Span));
                    break;
                case "PropertyAccessExpression" when Outermost(node) && Name(node) is { } chain:
                    references.Add(new NameRefNode(chain, false, node.Span));
                    break;
                case "CallExpression" or "Decorator" when node["expression"] is { Kind: "Identifier" } called:
                    references.Add(new NameRefNode(called.Value!, false, called.Span));
                    break;
            }
        }

        return references;
    }

    /// <summary>
    /// A property access ends its chain where nothing goes on from it as a name; one a creation or a heritage clause names
    /// is that type's reference.
    /// </summary>
    private static bool Outermost(TypeScriptNode access) =>
        access.Parent is not { } parent
        || !(parent.Kind == "PropertyAccessExpression" && parent["expression"] == access)
           && !(parent.Kind is "NewExpression" or "ExpressionWithTypeArguments" && parent["expression"] == access);

    /// <summary>A name, a qualified type name or a chain of property accesses, as written: <c>console.log</c>; null where a part isn't a name.</summary>
    private static string? Name(TypeScriptNode? node) => node?.Kind switch
    {
        "Identifier" => node.Value,
        "QualifiedName" => Name(node["left"]) is { } left && node["right"]?.Value is { } right ? $"{left}.{right}" : null,
        "PropertyAccessExpression" => Name(node["expression"]) is { } prefix && node["name"] is { Kind: "Identifier" } name ? $"{prefix}.{name.Value}" : null,
        _ => null
    };
}
