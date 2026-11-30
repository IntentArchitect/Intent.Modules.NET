using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Stacks.Http;

/// <summary>
/// The media type an endpoint's response is sent as (<c>operation.mediaType</c>, the Http Settings Return Type Mediatype): what
/// the code states, else the framework's own for what the handler returns.
/// </summary>
internal static class MediaType
{
    public const string Kind = "operation.mediaType";

    /// <summary><c>System.Net.Mime.MediaTypeNames</c>' constants, by the name the code writes them with.</summary>
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["Application.Json"] = "application/json", ["Application.Xml"] = "application/xml", ["Application.Pdf"] = "application/pdf",
        ["Application.Octet"] = "application/octet-stream", ["Application.ProblemJson"] = "application/problem+json", ["Application.Zip"] = "application/zip",
        ["Text.Plain"] = "text/plain", ["Text.Html"] = "text/html", ["Text.Xml"] = "text/xml", ["Text.Csv"] = "text/csv"
    };

    /// <summary>
    /// ASP.NET Core's <c>[Produces("application/json")]</c> (or <c>[Produces(MediaTypeNames.Application.Json)]</c>) on the action,
    /// else on its controller; without one, the formatter ASP.NET picks: <c>text/plain</c> for a <c>string</c>, JSON for anything else.
    /// </summary>
    public static ClaimReading AspNetCore(ClaimContext context, MemberNode action, TypeNode? controller)
    {
        var produces = action.Attributes.FirstOrDefault(x => x.Name == "Produces" && x.Arguments.Count > 0)
                       ?? new[] { controller }.Concat(controller is null ? [] : context.Code.Bases(controller)).OfType<TypeNode>()
                           .SelectMany(x => x.Attributes).FirstOrDefault(x => x.Name == "Produces" && x.Arguments.Count > 0);
        if (produces is not null)
        {
            return Value(produces.Arguments[0]) is { } stated
                ? ClaimReading.Stated(stated, produces.At)
                : ClaimReading.CantVerify("unresolved", $"`{produces.Arguments[0]}` isn't a media type the engine reads", produces.At);
        }

        var returns = Unwrap(action.Type);
        return returns?.Name is "string" or "String"
            ? ClaimReading.Defaulted("text/plain", action.At, "no [Produces]: ASP.NET Core sends a string as text/plain")
            : ClaimReading.Defaulted("application/json", action.At, "no [Produces]: ASP.NET Core sends a returned object as JSON");
    }

    /// <summary>A media type as written: a string, or a <c>MediaTypeNames</c> constant.</summary>
    private static string? Value(string argument)
    {
        if (argument.Contains('/'))
        {
            return argument.Trim('"');
        }

        var name = argument.StartsWith("MediaTypeNames.", StringComparison.Ordinal) ? argument["MediaTypeNames.".Length..] : argument;
        return Names.GetValueOrDefault(name);
    }

    /// <summary>The type a handler's response carries: <c>Task&lt;ActionResult&lt;string&gt;&gt;</c> is <c>string</c>.</summary>
    private static TypeRefNode? Unwrap(TypeRefNode? type)
    {
        while (type is { Name: "Task" or "ValueTask" or "ActionResult" or "Ok", Arguments.Count: 1 })
        {
            type = type.Arguments[0];
        }

        return type;
    }
}
