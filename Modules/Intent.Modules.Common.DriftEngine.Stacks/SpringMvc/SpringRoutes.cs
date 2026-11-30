using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Stacks.SpringMvc;

/// <summary>
/// How Spring secures a handler or a page: <c>Secured</c>, <c>Unsecured</c> or <c>None</c>, the roles it requires, and where
/// the code says so. <see cref="Unreadable"/> when the code decides it in a way the model can't state; <see cref="RolesUnreadable"/>
/// when only its roles can't be read.
/// </summary>
internal sealed record SpringSecurityDecision(string? Security, IReadOnlyList<string> Roles, Span At, string? Unreadable = null, string? RolesUnreadable = null);

/// <summary>A verb and path a Spring MVC handler answers on.</summary>
internal sealed record SpringRoute(string Verb, string Path);

/// <summary>The verbs and paths Spring MVC's mapping annotations give a handler.</summary>
internal static class SpringRoutes
{
    public static readonly IReadOnlyDictionary<string, string> Verbs = new Dictionary<string, string>
    {
        ["GetMapping"] = "GET", ["PostMapping"] = "POST", ["PutMapping"] = "PUT", ["DeleteMapping"] = "DELETE", ["PatchMapping"] = "PATCH"
    };

    /// <summary>
    /// Every verb and path a handler is mapped to: its controller's <c>@RequestMapping</c> paths joined with each of its own,
    /// each path with a leading <c>/</c> (<c>/admin/products/{page}</c>). A <c>@RequestMapping</c> with no <c>method</c> answers
    /// every verb.
    /// </summary>
    public static IEnumerable<SpringRoute> Of(TypeNode controller, MemberNode member)
    {
        var prefixes = Paths(controller.Attributes.FirstOrDefault(x => x.Name == "RequestMapping"));
        foreach (var mapping in member.Attributes.Where(x => Verbs.ContainsKey(x.Name) || x.Name == "RequestMapping"))
        {
            IReadOnlyList<string> verbs = Verbs.TryGetValue(mapping.Name, out var verb)
                ? [verb]
                : mapping.Values.FirstOrDefault(x => x.Name == "method") is { } method
                    ? (method.Items.Count > 0 ? method.Items : [method]).Select(x => x.Text.Split('.')[^1]).ToList()
                    : ["GET", "POST", "PUT", "DELETE", "PATCH"];
            foreach (var prefix in prefixes)
            {
                foreach (var path in Paths(mapping))
                {
                    foreach (var each in verbs)
                    {
                        yield return new SpringRoute(each, "/" + string.Join("/", PathPattern.Segments(prefix).Concat(PathPattern.Segments(path))));
                    }
                }
            }
        }
    }

    /// <summary>Every path a mapping names, one or a list, as written; one empty path when it names none.</summary>
    private static IReadOnlyList<string> Paths(AttributeNode? mapping)
    {
        var value = mapping?.Values.FirstOrDefault(x => x.Name is null or "value" or "path");
        var paths = value is null ? [] : (value.Items.Count > 0 ? value.Items : [value]).Select(x => x.Literal ?? x.Text).ToList();
        return paths.Count > 0 ? paths : [""];
    }
}
