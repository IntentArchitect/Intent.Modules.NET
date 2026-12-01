using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Stacks.Ui;

/// <summary>
/// Where one type depends on another: the code side of the User Interface designer's Uses from a plain class (a View Model,
/// a Store, a UI Service), which the designer describes as "an import, hook call, injection or instance it creates". Read
/// from the graph alone, so every C# front end shares it: Blazor's classes, MVC views and a MAUI view model alike.
/// </summary>
public static class Dependencies
{
    private static readonly HashSet<string> Registrations = new(StringComparer.Ordinal)
    {
        "AddSingleton", "AddScoped", "AddTransient", "TryAddSingleton", "TryAddScoped", "TryAddTransient", "AddKeyedSingleton", "AddKeyedScoped", "AddKeyedTransient"
    };

    /// <summary>
    /// Where <paramref name="user"/> depends on <paramref name="used"/>, the nearest first: a field, property or constructor
    /// parameter (a primary constructor's too) typed by it, by an interface of the code it implements (<c>IBasketState</c>
    /// for <c>BasketState</c>), by a library interface the composition root registers it as
    /// (<c>AddTransient&lt;IBrowser, MauiAuthenticationBrowser&gt;()</c>), or by a generic type over any of them
    /// (<c>IReadOnlyList&lt;CatalogBrandSelectionViewModel&gt;</c>), its bases' fields and properties included; else an object
    /// of it the type creates; else a call made through a property of one of its dependencies that is typed by it
    /// (<c>_appEnvironment.IdentityService.GetUserInfoAsync()</c>). Types are resolved as the code names them, so a type of the
    /// same name elsewhere doesn't count, and a library interface it also implements (<c>IDisposable</c>) doesn't stand for it
    /// unless it is registered as one. Every other field, property and parameter typed so is in
    /// <see cref="Dependency.Others"/>: the one Uses states them all, as an injected service and the property exposing it are
    /// one dependency. Null when the code shows none.
    /// </summary>
    public static Dependency? Find(CodeGraph graph, TypeNode user, TypeNode used)
    {
        var accepted = new HashSet<TypeNode> { used };
        accepted.UnionWith(graph.Bases(used).Where(x => x.Kind == "interface"));
        var registeredAs = RegisteredAs(graph, used);
        bool Names(TypeRefNode? type, string file) =>
            type is not null && (graph.TypeFor(type, user) is { } resolved
                ? accepted.Contains(resolved)
                : registeredAs.Any(x => Same(NameOf(graph, type, file), x))
            ) || type is not null && type.Arguments.Any(x => Names(x, file));

        var members = graph.MembersOf(user).ToList();
        var found = new List<(object Node, Span At)>();
        foreach (var member in members)
        {
            if (member.Kind is "field" or "property" && Names(member.Type, member.At.File))
            {
                found.Add((member, member.At));
            }

            if (member.Kind == "constructor")
            {
                found.AddRange(member.Parameters.Where(x => Names(x.Type, x.At.File)).Select(x => ((object)x, x.At)));
            }
        }

        if (found.Count > 0)
        {
            return new Dependency(found[0].Node, found[0].At) { Others = found.Skip(1).Select(x => x.At).ToList() };
        }

        if (user.Members.SelectMany(x => x.Creations).FirstOrDefault(x => Names(x.Type, x.At.File)) is { } creation)
        {
            return new Dependency(creation, creation.At);
        }

        // A call through a dependency's property typed by the used type: `_holder.Used.Call()`.
        var holders = members.Where(x => x.Kind is "field" or "property").Select(x => x.Type)
            .Concat(members.Where(x => x.Kind == "constructor").SelectMany(x => x.Parameters).Select(x => x.Type))
            .OfType<TypeRefNode>()
            .Select(x => graph.TypeFor(x, user))
            .OfType<TypeNode>()
            .Where(x => !accepted.Contains(x))
            .Distinct()
            .ToList();
        var through = holders.SelectMany(x => graph.ImplementationsOf(x).Prepend(x))
            .SelectMany(owner => graph.MembersOf(owner).Select(member => (Owner: owner, Member: member)))
            .Where(x => x.Member.Kind == "property" && x.Member.Type is { } type && graph.TypeFor(type, x.Owner) is { } resolved && accepted.Contains(resolved))
            .Select(x => x.Member.Name)
            .ToHashSet(StringComparer.Ordinal);
        if (through.Count > 0 && user.Members.SelectMany(x => x.Calls).FirstOrDefault(x => x.Receiver is { } receiver && through.Contains(receiver.Split('.')[^1])) is { } call)
        {
            return new Dependency(call, call.At);
        }

        return null;
    }

    /// <summary>
    /// The library types the container is told to give <paramref name="used"/> as (<c>services.AddTransient&lt;IBrowser,
    /// MauiAuthenticationBrowser&gt;()</c>, anywhere in scope), each as the registering file names it, through an alias using:
    /// <c>IdentityModel.OidcClient.Browser.IBrowser</c>. A service type of the code's own is left to the interfaces
    /// <paramref name="used"/> implements.
    /// </summary>
    private static IReadOnlyList<string> RegisteredAs(CodeGraph graph, TypeNode used)
    {
        if (graph.Get<ServiceRegistrations>() is not { } registrations)
        {
            var calls = graph.Types.SelectMany(t => t.Members.SelectMany(m => m.Calls).Select(c => (Call: c, From: (TypeNode?)t)))
                .Concat(graph.Files.Select(x => x.TopLevel).OfType<FunctionNode>().SelectMany(x => x.Calls).Select(c => (Call: c, From: (TypeNode?)null)))
                .Where(x => Registrations.Contains(x.Call.Name) && x.Call.TypeArguments.Count == 2)
                .ToList();
            graph.Set(registrations = new ServiceRegistrations(calls));
        }

        var names = new List<string>();
        foreach (var (call, from) in registrations.Calls)
        {
            var (service, implementation) = (call.TypeArguments[0], call.TypeArguments[1]);
            var implemented = from is not null
                ? graph.TypeFor(implementation, from)
                : graph.TypesNamed(implementation.Name).ToList() is [var only] ? only : null;
            var serviceType = from is not null ? graph.TypeFor(service, from) : null;
            if (implemented == used && serviceType is null)
            {
                names.Add(NameOf(graph, service, call.At.File));
            }
        }

        return names;
    }

    /// <summary>
    /// The name a type reference written in a file stands for, without type arguments: an alias using's target
    /// (<c>using IBrowser = IdentityModel.OidcClient.Browser.IBrowser;</c>), else the name as written.
    /// </summary>
    private static string NameOf(CodeGraph graph, TypeRefNode type, string file)
    {
        var written = type.QualifiedName.StartsWith("global::", StringComparison.Ordinal) ? type.QualifiedName["global::".Length..] : type.QualifiedName;
        var first = written.Split('.')[0];
        var alias = graph.Files.FirstOrDefault(x => x.Path == file)?.Imports.FirstOrDefault(x => x.Alias == first);
        return alias is null ? written : alias.Target + written[first.Length..];
    }

    /// <summary>Two names of one type: equal, or one the other qualified further (<c>IBrowser</c>, <c>IdentityModel.OidcClient.Browser.IBrowser</c>).</summary>
    private static bool Same(string a, string b) =>
        a == b || a.EndsWith("." + b, StringComparison.Ordinal) || b.EndsWith("." + a, StringComparison.Ordinal);

    /// <summary>The container registrations of a service and its implementation in the code, found once per run.</summary>
    private sealed record ServiceRegistrations(IReadOnlyList<(CallNode Call, TypeNode? From)> Calls);
}

/// <summary>
/// Where a type depends on another: the field, property, parameter, creation or call that shows it, and its place; and the
/// places of its other fields, properties and parameters typed by it, which the same Uses states.
/// </summary>
public sealed record Dependency(object Node, Span At)
{
    public IReadOnlyList<Span> Others { get; init; } = [];
}
