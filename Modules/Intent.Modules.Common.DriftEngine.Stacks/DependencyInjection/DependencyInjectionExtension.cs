using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;

namespace Intent.Modules.Common.DriftEngine.Stacks.DependencyInjection;

/// <summary>
/// The lifetime a model gives a service its container provides (<c>service.lifetime</c>): a Domain Service's Service
/// Registration Settings Service Registration Scope, Transient, Scoped or Singleton, claimed only when set. .NET's containers
/// state it where the code registers the service's class, or its interface: Microsoft.Extensions.DependencyInjection's
/// <c>AddScoped&lt;ICategoryService, CategoryService&gt;()</c> and its other forms, and Autofac's <c>RegisterType&lt;T&gt;()</c>
/// chains (<see cref="ContainerRegistrations"/>). Another language's container is another extension's to read.
/// </summary>
public sealed class DependencyInjectionExtension : IDriftExtension
{
    public string Id => "intent.dependencyinjection";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["csharp"];

    public IEnumerable<Pack> Packs { get; } = [StockExtensions.LoadPack("intent.dependencyinjection")];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new ServiceLifetimes()];
}

/// <summary>
/// A service's lifetime, from the registrations of its type: the one the element located, a class its interface's
/// implementation, or the interface itself where a registration gives no class (a factory). Registered with one lifetime
/// everywhere: that one; with several: each, which differs from what the model states. Registered nowhere, where the code
/// registers other services: missing, unless the code also registers types by scanning an assembly, whose lifetimes it doesn't
/// state per type, and then it can't be verified.
/// </summary>
internal sealed class ServiceLifetimes : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["service.lifetime"];

    public ClaimReading? Read(ClaimContext context)
    {
        if (context.Type is not { } type || !type.Files.Any(x => x.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var container = ContainerRegistrations.Of(context.Code);
        var classes = type.Kind == "interface" ? context.Code.ImplementationsOf(type).Where(x => x.Kind != "interface").ToHashSet() : [type];
        var services = new HashSet<TypeNode>(classes.Concat(classes.SelectMany(context.Code.Bases).Where(x => x.Kind == "interface")).Append(type));
        var found = container.Registrations
            .Where(x => x.Implementation is { } implementation ? container.Resolve(implementation, x.From) is { } resolved && classes.Contains(resolved)
                : container.Resolve(x.Service, x.From) is { } service && services.Contains(service))
            .ToList();

        if (found.Count == 0)
        {
            if (container.Scans.FirstOrDefault() is { } scan)
            {
                return ClaimReading.CantVerify("unresolved",
                    $"No registration names `{type.Name}`, and the code registers types by scanning ({scan.Text}, {scan.At.File}:{scan.At.Line}), which doesn't state each one's lifetime.", scan.At);
            }

            return container.Registrations.Count == 0
                ? ClaimReading.CantVerify("notFound", $"No container registration is in the code read, so how `{type.Name}` is registered can't be read.", type.At)
                : ClaimReading.Compared("none", type.At, false,
                    $"`{context.Element.Name}` isn't registered with the container: no registration of `{type.Name}`{(services.Count > 1 ? " or its interface" : "")} is in the code. The model gives it the lifetime {context.Expected} in its Service Registration Settings. Register it, or clear its Service Registration Scope.");
        }

        var lifetimes = found.Select(x => x.Lifetime).Distinct(StringComparer.Ordinal).ToList();
        if (lifetimes is [var only])
        {
            var stated = found.FirstOrDefault(x => x.Defaulted is null);
            return stated is not null ? ClaimReading.Stated(only, stated.At) : ClaimReading.Defaulted(only, found[0].At, found[0].Defaulted);
        }

        return ClaimReading.Compared(string.Join(", ", lifetimes), found[0].At, false,
            $"`{context.Element.Name}` is registered with several lifetimes: {string.Join(", ", found.Select(x => $"{x.Lifetime} ({x.At.File}:{x.At.Line})"))}. The model gives it {context.Expected} in its Service Registration Settings. Register it with one lifetime.");
    }
}

/// <summary>
/// One registration of a service with a container: the service type it is resolved as, the class that provides it (null when a
/// factory or an instance does, of a type the code doesn't say), the lifetime, and why the lifetime is a default the code
/// doesn't write, when it is.
/// </summary>
internal sealed record ContainerRegistration(TypeRefNode Service, TypeRefNode? Implementation, TypeNode? From, string Lifetime, string? Defaulted, Span At);

/// <summary>
/// The code's container registrations, read once per graph from every call and creation of the in-scope C#, top-level
/// statements included.
/// <list type="bullet">
/// <item>Microsoft.Extensions.DependencyInjection: <c>Add</c>, <c>TryAdd</c>, <c>AddKeyed</c> and <c>TryAddKeyed</c> of
/// <c>Transient</c>, <c>Scoped</c> or <c>Singleton</c>, given the types as type arguments (<c>&lt;TService, TImplementation&gt;</c>,
/// or one, with or without a factory) or as <c>typeof</c> arguments; <c>ServiceDescriptor.Scoped&lt;S, I&gt;()</c> and its kin,
/// <c>ServiceDescriptor.Describe(..., ServiceLifetime.Scoped)</c> and <c>new ServiceDescriptor(..., ServiceLifetime.Scoped)</c>,
/// wherever they are added (<c>Add</c>, <c>TryAdd</c>, <c>TryAddEnumerable</c>, <c>Replace</c>).</item>
/// <item>Autofac: <c>RegisterType&lt;T&gt;()</c> or <c>RegisterType(typeof(T))</c>, as <c>As&lt;I&gt;()</c> or its interfaces, with
/// the lifetime its chain gives: <c>InstancePerLifetimeScope</c>, <c>InstancePerMatchingLifetimeScope</c>, <c>InstancePerRequest</c>
/// and <c>InstancePerOwned</c> are Scoped, <c>SingleInstance</c> Singleton and <c>InstancePerDependency</c> Transient; with none,
/// Transient, Autofac's default. <c>RegisterInstance</c> is a Singleton.</item>
/// </list>
/// Scrutor's <c>Scan</c> and Autofac's <c>RegisterAssemblyTypes</c> register types by scanning, naming none of them.
/// </summary>
internal sealed class ContainerRegistrations
{
    private static readonly Regex Registration = new(@"^(?:Try)?Add(?:Keyed)?(?<lifetime>Transient|Scoped|Singleton)$", RegexOptions.CultureInvariant);

    private static readonly Regex Descriptor = new(@"^(?:Keyed)?(?<lifetime>Transient|Scoped|Singleton)$", RegexOptions.CultureInvariant);

    private static readonly Regex TypeOf = new(@"^typeof\s*\(\s*(?<type>[^()]+?)\s*\)$", RegexOptions.CultureInvariant);

    private static readonly Regex LifetimeValue = new(@"(?:^|\.)ServiceLifetime\s*\.\s*(?<lifetime>Transient|Scoped|Singleton)$", RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, string> AutofacLifetimes = new(StringComparer.Ordinal)
    {
        ["InstancePerLifetimeScope"] = "Scoped", ["InstancePerMatchingLifetimeScope"] = "Scoped", ["InstancePerRequest"] = "Scoped", ["InstancePerOwned"] = "Scoped",
        ["SingleInstance"] = "Singleton", ["InstancePerDependency"] = "Transient"
    };

    private static readonly HashSet<string> Scanning = new(StringComparer.Ordinal) { "Scan", "RegisterAssemblyTypes", "RegisterAssemblyModules" };

    private readonly CodeGraph _code;

    private ContainerRegistrations(CodeGraph code) => _code = code;

    public List<ContainerRegistration> Registrations { get; } = [];

    /// <summary>The calls that register types by scanning, naming none of them.</summary>
    public List<CallNode> Scans { get; } = [];

    public static ContainerRegistrations Of(CodeGraph code)
    {
        if (code.Get<ContainerRegistrations>() is { } known)
        {
            return known;
        }

        var registrations = new ContainerRegistrations(code);
        var bodies = code.Types.SelectMany(t => t.Members.Where(m => m.Body is not null).Select(m => (Body: m.Body!, From: (TypeNode?)t)))
            .Concat(code.Files.Select(x => x.TopLevel).OfType<FunctionNode>().Select(x => (Body: x, From: (TypeNode?)null)));
        foreach (var (body, from) in bodies)
        {
            registrations.Read(body, from);
        }

        code.Set(registrations);
        return registrations;
    }

    /// <summary>The in-scope type a reference written in <paramref name="from"/> is; in top-level statements, the one type of its name.</summary>
    public TypeNode? Resolve(TypeRefNode reference, TypeNode? from) =>
        from is not null ? _code.TypeFor(reference, from) : _code.TypesNamed(reference.Name).ToList() is [var only] ? only : null;

    private void Read(FunctionNode body, TypeNode? from)
    {
        foreach (var call in body.Calls)
        {
            if (Scanning.Contains(call.Name))
            {
                Scans.Add(call);
            }
            else if (Registration.Match(call.Name) is { Success: true } added)
            {
                Add(call, added.Groups["lifetime"].Value, from);
            }
            else if (IsServiceDescriptor(call.Receiver) && Descriptor.Match(call.Name) is { Success: true } described)
            {
                Add(call, described.Groups["lifetime"].Value, from);
            }
            else if (IsServiceDescriptor(call.Receiver) && call.Name is "Describe" or "DescribeKeyed"
                     && call.Arguments.Select(x => LifetimeValue.Match(x.Text)).FirstOrDefault(x => x.Success) is { } lifetime)
            {
                Add(call, lifetime.Groups["lifetime"].Value, from);
            }
            else if (call.Name is "RegisterType" or "RegisterInstance" or "Register" && call.Receiver is not null)
            {
                Autofac(body, call, from);
            }
        }

        foreach (var creation in body.Creations.Where(x => x.Type.Name == "ServiceDescriptor"))
        {
            var types = creation.Arguments.Select(x => TypeOf.Match(x.Text)).Where(x => x.Success).Select(x => Reference(x.Groups["type"].Value)).ToList();
            if (creation.Arguments.Select(x => LifetimeValue.Match(x.Text)).FirstOrDefault(x => x.Success) is { } lifetime && types.Count > 0)
            {
                Registrations.Add(new ContainerRegistration(types[0], types.Count > 1 ? types[1] : null, from, lifetime.Groups["lifetime"].Value, null, creation.At));
            }
        }
    }

    /// <summary>
    /// A registration given its types: <c>&lt;TService, TImplementation&gt;</c>; one type argument, the service, provided by itself
    /// unless a factory or an instance is given; else <c>typeof</c> arguments, the service's first and the implementation's after it.
    /// </summary>
    private void Add(CallNode call, string lifetime, TypeNode? from)
    {
        var provided = call.Arguments.Any(x => x.Function is not null || !TypeOf.IsMatch(x.Text) && !IsKey(call, x));
        switch (call.TypeArguments)
        {
            case [var service, var implementation]:
                Registrations.Add(new ContainerRegistration(service, implementation, from, lifetime, null, call.At));
                return;
            case [var service]:
                Registrations.Add(new ContainerRegistration(service, provided ? Created(call) : service, from, lifetime, null, call.At));
                return;
        }

        var types = call.Arguments.Select(x => TypeOf.Match(x.Text)).Where(x => x.Success).Select(x => Reference(x.Groups["type"].Value)).ToList();
        if (types.Count > 0)
        {
            var implementation = types.Count > 1 ? types[1] : provided ? Created(call) : types[0];
            Registrations.Add(new ContainerRegistration(types[0], implementation, from, lifetime, null, call.At));
        }
    }

    /// <summary>
    /// An Autofac registration: the class <c>RegisterType</c> names, or the one a <c>Register</c> lambda creates, resolved as
    /// itself or what its chain's <c>As&lt;I&gt;()</c> calls give, with its chain's lifetime.
    /// </summary>
    private void Autofac(FunctionNode body, CallNode root, TypeNode? from)
    {
        var implementation = root.TypeArguments is [var given] ? given
            : root.Arguments.Select(x => TypeOf.Match(x.Text)).FirstOrDefault(x => x.Success) is { } typeOf ? Reference(typeOf.Groups["type"].Value)
            : Created(root);
        if (implementation is null && root.Name != "RegisterInstance")
        {
            return;
        }

        var chain = body.Calls.Where(x => Reaches(x, root)).ToList();
        var lifetime = chain.Select(x => AutofacLifetimes.GetValueOrDefault(x.Name)).LastOrDefault(x => x is not null);
        var (value, defaulted) = root.Name == "RegisterInstance" ? ("Singleton", null)
            : lifetime is not null ? (lifetime, (string?)null)
            : ("Transient", "no lifetime in its registration: Autofac's default, InstancePerDependency");
        var services = chain.Where(x => x.Name == "As").SelectMany(x => x.TypeArguments).ToList();
        var service = services.FirstOrDefault() ?? implementation ?? root.Arguments.SelectMany(x => x.Types).FirstOrDefault();
        if (service is null)
        {
            return;
        }

        foreach (var each in services.Count > 0 ? services : [service])
        {
            Registrations.Add(new ContainerRegistration(each, implementation, from, value, defaulted, root.At));
        }
    }

    /// <summary>The call is made on <paramref name="root"/>, directly or through the calls of its chain.</summary>
    private static bool Reaches(CallNode call, CallNode root)
    {
        for (var on = call.On; on is not null; on = on.On)
        {
            if (on == root)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The one type a factory or instance argument creates (<c>sp =&gt; new CategoryService(...)</c>); null when it isn't one.</summary>
    private static TypeRefNode? Created(CallNode call) =>
        call.Arguments.SelectMany(x => x.Function?.Creations ?? x.Creations).Select(x => x.Type).DistinctBy(x => x.Name).ToList() is [var only] ? only : null;

    /// <summary>A keyed registration's key: an argument that is no type and no factory, before the types or factory it is given.</summary>
    private static bool IsKey(CallNode call, ValueNode argument) =>
        call.Name.Contains("Keyed", StringComparison.Ordinal) && argument.Function is null && argument.Creations.Count == 0 && argument == call.Arguments.FirstOrDefault(x => !TypeOf.IsMatch(x.Text));

    private static bool IsServiceDescriptor(string? receiver) =>
        receiver is not null && (receiver == "ServiceDescriptor" || receiver.EndsWith(".ServiceDescriptor", StringComparison.Ordinal));

    private static TypeRefNode Reference(string written)
    {
        var name = written.Trim();
        var bare = name.Split('<')[0];
        return new TypeRefNode { Text = name, Name = bare.Split('.')[^1], QualifiedName = name };
    }
}
