using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Stacks.SpringMvc;

/// <summary>
/// One URL authorization rule of a Spring Security <c>SecurityFilterChain</c>: a <c>requestMatchers(...)</c> (or
/// <c>antMatchers</c>, <c>mvcMatchers</c>, <c>anyRequest()</c>) and the access call that follows it, such as
/// <c>.requestMatchers("/admin/**").hasRole("ADMIN")</c>.
/// </summary>
internal sealed record SecurityRule(string? Verb, IReadOnlyList<string> Patterns, string Access, IReadOnlyList<string> Arguments, Span At)
{
    /// <summary>
    /// What the model states for the endpoints it decides: <c>Unsecured</c> for <c>permitAll()</c>, <c>Secured</c> for one
    /// that asks for a signed-in user or a role or authority; null for one the Secured and Unsecured stereotypes can't state
    /// (<c>denyAll()</c>, <c>anonymous()</c>, <c>access(...)</c>).
    /// </summary>
    public string? Security => Access switch
    {
        "permitAll" => "Unsecured",
        "authenticated" or "fullyAuthenticated" or "rememberMe" or "hasRole" or "hasAnyRole" or "hasAuthority" or "hasAnyAuthority" => "Secured",
        _ => null
    };

    /// <summary>
    /// The roles it requires, without Spring's <c>ROLE_</c> prefix: <c>hasRole</c>'s and <c>hasAnyRole</c>'s, and an authority
    /// that is a role (<c>hasAuthority("ROLE_ADMIN")</c>). Null when it requires an authority that isn't a role
    /// (<c>hasAuthority("SCOPE_read")</c>), which the model's Security Roles can't state.
    /// </summary>
    public IReadOnlyList<string>? Roles => Access switch
    {
        "hasRole" or "hasAnyRole" => Arguments.Select(Unprefixed).ToList(),
        "hasAuthority" or "hasAnyAuthority" => Arguments.All(x => x.StartsWith("ROLE_", StringComparison.Ordinal)) ? Arguments.Select(Unprefixed).ToList() : null,
        _ => []
    };

    public bool Matches(string verb, string path) =>
        (Verb is null || string.Equals(Verb, verb, StringComparison.OrdinalIgnoreCase)) && Patterns.Any(x => PathPattern.Matches(x, path));

    private static string Unprefixed(string role) => role.StartsWith("ROLE_", StringComparison.Ordinal) ? role["ROLE_".Length..] : role;
}

/// <summary>One <c>SecurityFilterChain</c>'s rules, and the requests it applies to (its <c>securityMatcher</c>; every request without one).</summary>
internal sealed record SecurityChain(IReadOnlyList<string> Matchers, IReadOnlyList<SecurityRule> Rules)
{
    public bool Applies(string path) => Matchers.Count == 0 || Matchers.Any(x => PathPattern.Matches(x, path));
}

/// <summary>
/// The central URL authorization rules of Spring Security, read from
/// <c>http.authorizeHttpRequests(r -&gt; r.requestMatchers(...).permitAll()...anyRequest().authenticated())</c> (and the older
/// <c>authorizeRequests</c>, with <c>antMatchers</c> and <c>mvcMatchers</c>), in order: the first chain whose
/// <c>securityMatcher</c> takes the request, then its first rule that matches it, decides it, as Spring Security does. A
/// matcher's paths may be literals, constants, or a local or field array of them. The chained form of
/// <c>authorizeRequests()</c> without a lambda, removed in Spring Security 7, isn't read.
/// </summary>
internal sealed class SpringSecurityRules
{
    private static readonly HashSet<string> Authorizes = ["authorizeHttpRequests", "authorizeRequests"];

    private static readonly HashSet<string> Matchers = ["requestMatchers", "antMatchers", "mvcMatchers"];

    private static readonly HashSet<string> Accesses =
    [
        "permitAll", "denyAll", "authenticated", "fullyAuthenticated", "anonymous", "rememberMe",
        "hasRole", "hasAnyRole", "hasAuthority", "hasAnyAuthority", "hasIpAddress", "access"
    ];

    private SpringSecurityRules(IReadOnlyList<SecurityChain> chains) => Chains = chains;

    public IReadOnlyList<SecurityChain> Chains { get; }

    /// <summary>The rule that decides a request, or null when no chain's rule covers it.</summary>
    public SecurityRule? For(string verb, string path) =>
        Chains.FirstOrDefault(x => x.Applies(path))?.Rules.FirstOrDefault(x => x.Matches(verb, path));

    public static SpringSecurityRules Read(CodeGraph graph)
    {
        var chains = new List<SecurityChain>();
        var java = graph.Files.Where(x => x.Language == Java.JavaLanguage.LanguageName).Select(x => x.Path).ToHashSet(StringComparer.Ordinal);
        foreach (var type in graph.Types.Where(x => java.Contains(x.At.File)))
        {
            foreach (var member in type.Members.Where(x => x.Body is not null))
            {
                var calls = member.Body!.Calls;
                var rules = calls
                    .Where(x => Authorizes.Contains(x.Name) && x.Arguments.FirstOrDefault()?.Function is not null)
                    .SelectMany(x => Rules(graph, type, x.Arguments[0].Function!.Calls))
                    .ToList();
                if (rules.Count == 0)
                {
                    continue;
                }

                var matchers = calls.Where(x => x.Name == "securityMatcher").SelectMany(x => x.Arguments).SelectMany(x => Strings(graph, type, x)).ToList();
                chains.Add(new SecurityChain(matchers, rules));
            }
        }

        return new SpringSecurityRules(chains);
    }

    /// <summary>The rules of one <c>authorize...</c> lambda: each matcher call, with the access call that follows it.</summary>
    private static IEnumerable<SecurityRule> Rules(CodeGraph graph, TypeNode type, IReadOnlyList<CallNode> calls)
    {
        string? verb = null;
        List<string>? patterns = null;
        foreach (var call in calls)
        {
            if (Matchers.Contains(call.Name))
            {
                verb = null;
                patterns = [];
                foreach (var argument in call.Arguments)
                {
                    if (argument.Text.Trim() is var text && text.StartsWith("HttpMethod.", StringComparison.Ordinal))
                    {
                        verb = text["HttpMethod.".Length..];
                        continue;
                    }

                    patterns.AddRange(Strings(graph, type, argument));
                }

                // A matcher with only a verb matches every path of it.
                if (patterns.Count == 0 && verb is not null)
                {
                    patterns.Add("/**");
                }
            }
            else if (call.Name == "anyRequest")
            {
                verb = null;
                patterns = ["/**"];
            }
            else if (Accesses.Contains(call.Name) && patterns is not null)
            {
                yield return new SecurityRule(verb, patterns, call.Name, call.Arguments.SelectMany(x => Strings(graph, type, x)).ToList(), call.At);
                patterns = null;
                verb = null;
            }
        }
    }

    /// <summary>The strings a value names: a literal or constant, an array of them, a local given one, or a field holding one.</summary>
    private static IEnumerable<string> Strings(CodeGraph graph, TypeNode type, ValueNode value, int depth = 0)
    {
        if (depth > 3)
        {
            return [];
        }

        if (graph.StringOf(value) is { Kind: "string", Value: { } text })
        {
            return [text];
        }

        if (value.Items.Count > 0)
        {
            return value.Items.SelectMany(x => Strings(graph, type, x, depth + 1));
        }

        if (value.Given is [var given])
        {
            return Strings(graph, type, given, depth + 1);
        }

        var name = value.Text.Trim();
        if (name.StartsWith("this.", StringComparison.Ordinal))
        {
            name = name["this.".Length..];
        }

        if (graph.ConstantOf(name, type) is { } constant)
        {
            return [constant];
        }

        return graph.MembersOf(type).FirstOrDefault(x => x.Name == name && x.Kind == "field")?.Value is { Items.Count: > 0 } array
            ? array.Items.SelectMany(x => Strings(graph, type, x, depth + 1))
            : [];
    }
}

/// <summary>
/// Spring's path patterns as request matchers use them: <c>**</c> (or <c>{*name}</c>) any number of segments, <c>*</c> and
/// <c>{name}</c> one segment, and <c>*</c> inside a segment any characters. A route's own <c>{name}</c> segment is a value
/// of any text, so a pattern segment matches it only when it is a wildcard or a variable itself.
/// </summary>
internal static class PathPattern
{
    public static bool Matches(string pattern, string path) => Match(Segments(pattern), 0, Segments(path), 0);

    public static string[] Segments(string path) => path.Split('?')[0].Split('/', StringSplitOptions.RemoveEmptyEntries);

    private static bool Match(string[] pattern, int p, string[] path, int s)
    {
        if (p == pattern.Length)
        {
            return s == path.Length;
        }

        if (pattern[p] == "**" || pattern[p].StartsWith("{*", StringComparison.Ordinal))
        {
            for (var i = s; i <= path.Length; i++)
            {
                if (Match(pattern, p + 1, path, i))
                {
                    return true;
                }
            }

            return false;
        }

        return s < path.Length && Segment(pattern[p], path[s]) && Match(pattern, p + 1, path, s + 1);
    }

    private static bool Segment(string pattern, string segment)
    {
        if (pattern == "*" || Variable(pattern))
        {
            return true;
        }

        if (Variable(segment))
        {
            return false;
        }

        return pattern == segment || pattern.Contains('*') && Wildcard(pattern, segment);
    }

    private static bool Variable(string segment) => segment.StartsWith('{') && segment.EndsWith('}');

    private static bool Wildcard(string pattern, string segment)
    {
        var parts = pattern.Split('*');
        if (!segment.StartsWith(parts[0], StringComparison.Ordinal))
        {
            return false;
        }

        var at = parts[0].Length;
        for (var i = 1; i < parts.Length - 1; i++)
        {
            var index = segment.IndexOf(parts[i], at, StringComparison.Ordinal);
            if (index < 0)
            {
                return false;
            }

            at = index + parts[i].Length;
        }

        return segment.Length - at >= parts[^1].Length && segment.EndsWith(parts[^1], StringComparison.Ordinal);
    }
}
