using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Stacks.Python.Syntax;

namespace Intent.Modules.Common.DriftEngine.Stacks.Python;

/// <summary>
/// The names a Python file's code refers to (<see cref="FileNode.References"/>), as the C# reader records C#'s: each name an
/// annotation, a class's base or an <c>except</c> writes, as a type; each chain of names an attribute access writes up to a
/// call or anything that isn't a name (<c>datetime.now</c>, <c>os.system</c>); and a function or class called by its bare
/// name (<c>eval(code)</c>, <c>Order(...)</c>), a decorator's too. Its imports refer to nothing; a builtin's name is as
/// written, and <c>builtins</c> is its implicit import.
/// </summary>
internal static class PythonReferences
{
    public static IReadOnlyList<NameRefNode> Of(PythonModule module, string file)
    {
        var references = new List<NameRefNode>();
        foreach (var child in module.Children)
        {
            Visit(child, null, false);
        }

        return references;

        void Visit(PythonNode node, PythonNode? parent, bool type)
        {
            switch (node)
            {
                case PythonImport or PythonImportFrom:
                    return;
                case PythonName or PythonAttribute when !(parent is PythonAttribute) && Name(node) is { } name:
                    // A name a call calls is the call's; any other is one only as a type, or as a chain of names.
                    if (type || node is PythonAttribute || parent is PythonDecorator)
                    {
                        references.Add(new NameRefNode(name, type, PythonReader.SpanOf(node, file)));
                    }

                    break;
                case PythonCall { Function: PythonName called } call:
                    references.Add(new NameRefNode(called.Id, false, PythonReader.SpanOf(called, file)));
                    foreach (var argument in call.Arguments)
                    {
                        Visit(argument, call, type);
                    }

                    return;
            }

            switch (node)
            {
                case PythonParameter parameter:
                    if (parameter.Annotation is { } annotation)
                    {
                        Visit(annotation, parameter, true);
                    }

                    if (parameter.Default is { } value)
                    {
                        Visit(value, parameter, false);
                    }

                    return;
                case PythonFunction function:
                    foreach (var child in function.Decorators.Concat<PythonNode>(function.Parameters).Concat(function.Body))
                    {
                        Visit(child, function, false);
                    }

                    if (function.Returns is { } returns)
                    {
                        Visit(returns, function, true);
                    }

                    return;
                case PythonAnnotatedAssign assign:
                    Visit(assign.Target, assign, false);
                    Visit(assign.Annotation, assign, true);
                    if (assign.Value is { } assigned)
                    {
                        Visit(assigned, assign, false);
                    }

                    return;
                case PythonClass declared:
                    foreach (var decorator in declared.Decorators)
                    {
                        Visit(decorator, declared, false);
                    }

                    foreach (var basis in declared.Bases)
                    {
                        Visit(basis.Value, basis, basis.Name is null);
                    }

                    foreach (var statement in declared.Body)
                    {
                        Visit(statement, declared, false);
                    }

                    return;
                case PythonExceptHandler handler:
                    if (handler.Type is { } caught)
                    {
                        Visit(caught, handler, true);
                    }

                    foreach (var statement in handler.Body)
                    {
                        Visit(statement, handler, false);
                    }

                    return;
            }

            // Inside an attribute only its outermost chain is a reference; a subscript's value and indexes, a call's arguments
            // and anything else are visited as what they are.
            foreach (var child in node.Children)
            {
                Visit(child, node, type);
            }
        }
    }

    /// <summary>A name or a chain of attribute names, as written: <c>os.path.join</c>; null where a part isn't a name.</summary>
    private static string? Name(PythonNode node) => node switch
    {
        PythonName name => name.Id,
        PythonAttribute attribute => Name(attribute.Value) is { } prefix ? $"{prefix}.{attribute.Name}" : null,
        _ => null
    };
}
