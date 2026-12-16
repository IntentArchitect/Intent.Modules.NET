using System.Text.RegularExpressions;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Ui;

namespace Intent.Modules.Common.DriftEngine.Stacks.TypeScriptUi;

/// <summary>
/// What TypeScript code uses, navigates to, opens and calls, read from its code and, for a component, its markup: a child
/// component's tag, an import of a store, service or utility, a link or a router's navigation to a page's route, a dialog it
/// renders, and a call of a proxy's method, itself or through the code's own functions. What is read from code is the same
/// for every framework; a framework's reader says which code is its own and how its markup renders, links and calls.
/// </summary>
internal abstract class ScriptLinks : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["intent.uses", "intent.navigates", "intent.opens", "intent.invokes", "intent.target"];

    /// <summary>The code a link starts in is this reader's to read.</summary>
    protected abstract bool Answers(TypeNode type);

    /// <summary>The code a link starts in is this reader's to read, where that takes the rest of the code to tell (an AngularJS page is a class a router shows).</summary>
    protected virtual bool Answers(CodeGraph code, TypeNode type) => Answers(type);

    /// <summary>The units of code a link from the type reads: by default every unit of its file.</summary>
    protected virtual IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> Units(CodeGraph code, FileNode file, TypeNode type) => UiCode.Units(code, file).ToList();

    /// <summary>The markup the type renders, every element at any depth; none for code that renders nothing.</summary>
    protected virtual IReadOnlyList<MarkupNode> Markup(FileNode file, TypeNode type) => [];

    /// <summary>The markup the type renders, where it can be another file's (an Angular component's <c>templateUrl</c>).</summary>
    protected virtual IReadOnlyList<MarkupNode> Markup(CodeGraph code, FileNode file, TypeNode type) => Markup(file, type);

    /// <summary>
    /// A link's path as the router resolves it from the type's code: a relative path from the component's own route, and a
    /// path a static redirect sends on, followed. As written by default.
    /// </summary>
    protected virtual string Resolve(CodeGraph code, TypeNode type, string path) => path;

    /// <summary>Where a link the code doesn't make is reported.</summary>
    protected virtual Span Start(FileNode file, TypeNode type) => new(file.Path, 1);

    /// <summary>A tag of the name, for a target nothing located: the name as written, or as the framework also writes it.</summary>
    protected virtual bool Tagged(MarkupNode tag, string name) => tag.Tag == name;

    /// <summary>The paths the markup links to, null for one it computes whole, and where each is.</summary>
    protected virtual IEnumerable<(string? Path, Span At)> MarkupLinks(CodeGraph code, TypeNode type, IReadOnlyList<MarkupNode> markup) => [];

    /// <summary>A call of the method written in markup that isn't code the units hold (a Vue template's <c>@click="api.save()"</c>).</summary>
    protected virtual MarkupAttributeNode? MarkupCall(IReadOnlyList<MarkupNode> markup, string name) => null;

    /// <summary>
    /// The names of the functions the markup calls by name, with where each call is (a Vue template's
    /// <c>:to="getStatusRoute(status)"</c>): what they do is the type's code too.
    /// </summary>
    protected virtual IEnumerable<(string Name, Span At)> MarkupCalled(IReadOnlyList<MarkupNode> markup) => [];

    /// <summary>The paths of the routes named <paramref name="name"/> (vue-router's <c>{ name: 'status' }</c>); none where the router names none.</summary>
    protected virtual IEnumerable<string> NamedRoute(CodeGraph code, string name) => [];

    /// <summary>The route names the markup links to (<c>:to="{ name: 'status' }"</c>), and where each is.</summary>
    protected virtual IEnumerable<(string Name, Span At)> MarkupRouteNames(IReadOnlyList<MarkupNode> markup) => [];

    /// <summary>
    /// A navigation the framework's code makes by a route's name (ui-router's <c>$state.go('orders.detail', { id })</c>): the
    /// value naming the route, whose paths <see cref="NamedRoute"/> gives; null for any other call.
    /// </summary>
    protected virtual ValueNode? NamedNavigation(CallNode call) => null;

    /// <summary>A navigation to a path, its first argument, the framework's code makes besides the stock routers' (AngularJS's <c>$location.path('/cart')</c>).</summary>
    protected virtual bool PathNavigation(CallNode call) => false;

    /// <summary>
    /// Where the markup applies used code that isn't a component, as the framework applies a behaviour to an element (an
    /// AngularJS attribute directive, <c>&lt;div team-board-area&gt;</c>); null where it doesn't, or the framework has none.
    /// </summary>
    protected virtual MarkupNode? Applied(CodeGraph code, IReadOnlyList<MarkupNode> markup, TypeNode used) => null;

    /// <summary>
    /// Where the framework's injector gives the code the used type, though the code neither imports nor holds it: AngularJS
    /// injects a service by name into a constructor, a <c>$inject</c> list, or a state's <c>resolve</c>. Null for none.
    /// </summary>
    protected virtual (object Value, Span At)? Injected(CodeGraph code, TypeNode type, TypeNode used) => null;

    public ClaimReading? Read(ClaimContext context)
    {
        // A link is an association, from the element at its source end, or an element its source holds and types by the target
        // (a house designer's Rendered Component).
        var (source, target) = context.Element is IAssociationEnd end
            ? (context.Owner(end), end.TypeReference.Target() as IElement)
            : (context.Element.ParentElement, context.Element.TypeReference?.Element as IElement);
        if (source is null || target is null
            || UiCode.CodeOf(context, source) is not { } located || !UiCode.IsTypeScript(located.Type) || !Answers(context.Code, located.Type)
            || UiCode.FileOf(context.Code, located.Type.At.File) is not { } file)
        {
            return null;
        }

        var (holder, type) = located;
        var code = context.Code;
        var start = Start(file, type);
        var markup = Markup(code, file, type);
        // From one of a component's operations, only that function's code is read.
        var units = Units(code, file, type);
        if (holder != source && units.FirstOrDefault(x => x.Member is { } member && UiCode.Words(member.Name) == UiCode.Words(source.Name)) is { Member: not null } operation)
        {
            units = [operation];
        }

        // A Show Dialog or Navigation from the element as a whole is made by whatever it does, the View Models it owns
        // included (a screen's tree nodes opening its dialogs), and what each of them inherits (a tree node running its base
        // class's context-menu action); one from an operation stays that operation's own.
        if (holder == source && context.Kind is "intent.opens" or "intent.navigates")
        {
            var owned = OwnedScope.Of(context, source).Select(x => x.Type).ToList();
            var inherited = new[] { type }.Concat(owned).SelectMany(code.Bases).Where(x => x.Kind != "interface");
            units = [.. units.Concat(owned.Concat(inherited)
                .SelectMany(x => UiCode.FileOf(code, x.At.File) is { } scoped ? Units(code, scoped, x).Where(u => u.Type == x) : []))
                .Distinct()];
        }

        switch (context.Kind)
        {
            case "intent.uses" or "intent.opens":
            {
                if (context.TypeOf(target) is not { } used)
                {
                    // A target whose own claim found no code is that claim's finding; one nothing claims is looked for by name.
                    if (context.ClaimOn(target, "type.exists") is not null)
                    {
                        return ClaimReading.CantVerify("blocked", $"Waits on `{target.Name}`, which nothing located.");
                    }

                    return markup.FirstOrDefault(x => Tagged(x, target.Name)) is { } named
                        ? ClaimReading.Found(named, named.At)
                        : file.Imports.FirstOrDefault(x => !x.TypeOnly && x.File is { } imported && UiCode.Words(UiCode.Stem(imported)) == UiCode.Words(target.Name)) is { } byName
                            ? ClaimReading.Found(byName, byName.At)
                            : ClaimReading.Absent(start);
                }

                return Used(used);
            }
            case "intent.navigates":
                return Navigates(context, code, file, type, markup, units, target, start);
            case "intent.target":
                return Target(context, code, file, type, markup, units, target);
            default:
                // Every call of the operation the code makes is the link's: two methods calling it are both stated by it.
                return Invocation(context, code, file, markup, units, target) is { } call ? ClaimReading.Found(call.Value, call.At).Through(call.Also)
                    : Request(context, code, units, target) is { } request ? ClaimReading.Found(request.Call, request.At)
                    // A TypeScript back end's own call (a Nitro route's handler calling a server util, a Perform Invocation) is
                    // the interaction readers' to find, asked next, before the link is read as missing.
                    : context.ReadNext() is { From: "found" or "code" or "compared:same" } next ? next
                    : ClaimReading.Absent(start);
        }

        ClaimReading Used(TypeNode used)
        {
            if (used.Kind == "component" && Rendered(code, markup, type, used) is { } tag)
            {
                return ClaimReading.Found(tag, tag.At);
            }

            if (used.Kind != "component" && Applied(code, markup, used) is { } applied)
            {
                return ClaimReading.Found(applied, applied.At);
            }

            // A Composition renders its child; a Uses (whose vocabulary binds what is Used) can also import it for its value.
            if (used.Kind == "component" && !(UsesByImport && context.Kind == "intent.uses" && UiCode.Bound(context, "Used") is not null))
            {
                return ClaimReading.Absent(start);
            }

            return file.Imports.FirstOrDefault(x => !x.TypeOnly && x.File is { } imported && used.Files.Contains(imported) && x.File != file.Path) is { } import
                ? ClaimReading.Found(import, import.At)
                : Held(code, units, used) is { } held ? ClaimReading.Found(held.Value, held.At)
                : Created(code, units, used) is { } created ? ClaimReading.Found(created, created.At)
                : Handed(code, type, used) is { } handed ? ClaimReading.Found(handed, handed.At)
                : Injected(code, type, used) is { } injected ? ClaimReading.Found(injected.Value, injected.At)
                : ClaimReading.Absent(start);
        }
    }

    /// <summary>
    /// A request the code sends straight to the target operation's endpoint, with no proxy in between: a <c>fetch</c> or an HTTP
    /// client's call (<see cref="Requests.Sends"/>) of the operation's verb, to its route (its Http Settings Route under its
    /// service's Http Service Settings Route, unless it starts with <c>/</c> or <c>~/</c>). A board script's
    /// <c>fetch(`/api/tasks/${id}`, { method: "PATCH" })</c> calls the Services operation answering <c>PATCH api/tasks/{id}</c>.
    /// </summary>
    private static (CallNode Call, Span At)? Request(ClaimContext context, CodeGraph code, IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> units, IElement operation)
    {
        if (context.Model.Stereotype(operation, "Http Settings", "Verb") is not { Length: > 0 } verb
            || context.Model.Stereotype(operation, "Http Settings", "Route") is not { } route)
        {
            return null;
        }

        var service = operation.ParentElement is { } parent ? context.Model.Stereotype(parent, "Http Service Settings", "Route") : null;
        var full = route.StartsWith('/') || route.StartsWith("~/", StringComparison.Ordinal) || string.IsNullOrEmpty(service)
            ? route.TrimStart('~')
            : $"{service.TrimEnd('/')}/{route}";

        var seen = new HashSet<FunctionNode>();
        var queue = new Queue<(TypeNode Type, FunctionNode Unit, IReadOnlyList<CallNode> Through)>(units.Where(x => seen.Add(x.Unit)).Select(x => (x.Type, x.Unit, (IReadOnlyList<CallNode>)[])));
        while (queue.TryDequeue(out var current))
        {
            foreach (var call in current.Unit.Calls)
            {
                if (Requests.Sends(code, call, current.Through) is { Verb: { } sent, Url: { } url }
                    && string.Equals(sent, verb, StringComparison.OrdinalIgnoreCase)
                    && Requests.Route(url) is { } path && UiCode.Matches(path.Path, full))
                {
                    return (current.Through.Count > 0 ? current.Through[0] : call, current.Through.Count > 0 ? current.Through[0].At : call.At);
                }

                foreach (var (type, member) in UiCode.Reached(code, current.Type, call))
                {
                    if (member.Body is { } body && seen.Add(body))
                    {
                        queue.Enqueue((type, body, [.. current.Through, call]));
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Where the code reaches an instance of the used type without importing its file: a value it reads that is typed so (a store
    /// a React context gives, <c>const { loadActivities } = useContext(RootStoreContext).activityStore</c>; another store through
    /// its own field, <c>this.rootStore.userStore</c>), or a call made on one. Typed by an interface whose one implementation in
    /// the code is the used type is typed so too: a tree node's <c>this.manager.stereotypeDialog.open(...)</c>, an
    /// <c>ITreeViewStereotypeDialog</c> only the dialog implements.
    /// </summary>
    private static (object Value, Span At)? Held(CodeGraph code, IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> units, TypeNode used)
    {
        bool Is(TypeNode? held) =>
            held == used || held is { Kind: "interface" } && code.ImplementationsOf(held).Where(x => x.Kind != "interface").ToList() is [var only] && only == used;

        foreach (var (type, _, unit) in units)
        {
            if (unit.Reads.FirstOrDefault(x => x.Types is [var read] && Is(code.TypeFor(read, type))) is { } value)
            {
                return (value, value.At);
            }

            if (unit.Calls.FirstOrDefault(x => Is(x.Target?.Type) || x.ReceiverType is { } on && Is(code.TypeFor(on, type))) is { } call)
            {
                return (call, call.At);
            }

            // Made through the used type's own static member (AdvancedMappingDialog.instance.open(...), code of namespaces reaching
            // a singleton the injector holds): the call names the type, as the code may write it qualified.
            if (unit.Calls.FirstOrDefault(x => x.Receiver?.Split('.') is { Length: > 1 } chain && NamesType(code, type, chain, used)) is { } viaStatic)
            {
                return (viaStatic, viaStatic.At);
            }
        }

        return null;
    }

    /// <summary>Whether a receiver's chain starts with the used type's name, as written or qualified (<c>Common.Model.Clipboard</c>).</summary>
    private static bool NamesType(CodeGraph code, TypeNode from, string[] chain, TypeNode used)
    {
        for (var i = 1; i < chain.Length; i++)
        {
            if (chain[i - 1] != used.Name)
            {
                continue;
            }

            var written = string.Join(".", chain[..i]);
            return code.TypeFor(new TypeRefNode { Text = written, Name = used.Name, QualifiedName = written }, from) == used;
        }

        return false;
    }

    /// <summary>
    /// An instance of the used type the code creates (<c>new IdeSolutionPickerViewModel(...)</c>): an instance an element creates
    /// for its own use is one it uses, as the designer's Uses says, also where no import names its file (code of namespaces).
    /// </summary>
    private static CreationNode? Created(CodeGraph code, IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> units, TypeNode used) =>
        units.SelectMany(x => x.Unit.Creations.Select(c => (x.Type, Creation: c)))
            .FirstOrDefault(x => x.Creation.Type is { } created && code.TypeFor(created, x.Type) == used).Creation;

    /// <summary>
    /// A constructor parameter written for the used type, so whatever creates the type hands it one: it, as the code names it
    /// (<c>App.FileTypeIconService</c>), in a union or as a type argument (<c>UserService | null</c>, <c>Pick&lt;UserService, 'name'&gt;</c>).
    /// </summary>
    private static ParameterNode? Handed(CodeGraph code, TypeNode type, TypeNode used) =>
        type.Members.Where(x => x.Kind == "constructor").SelectMany(x => x.Parameters).FirstOrDefault(x => x.Type is { } written && Mentions(code, type, written, used));

    /// <summary>A type written for the used type: it, as the code names it, in a union or as a type argument.</summary>
    protected static bool Mentions(CodeGraph code, TypeNode from, TypeRefNode written, TypeNode used) =>
        code.TypeFor(written, from) == used || written.Union.Any(x => Mentions(code, from, x, used)) || written.Arguments.Any(x => Mentions(code, from, x, used));

    /// <summary>A component the code doesn't render is used, though not composed or opened, when its file is imported for its value (a route's element, a prop).</summary>
    protected virtual bool UsesByImport => false;

    /// <summary>A tag in the markup that renders the component: one resolving to its type, else one of its name.</summary>
    private MarkupNode? Rendered(CodeGraph code, IReadOnlyList<MarkupNode> markup, TypeNode from, TypeNode component) =>
        markup.FirstOrDefault(x => x.Component is { } named && UiCode.ComponentOf(code, named, from) == component)
        ?? (UiCode.Registered(code, component) ? null : markup.FirstOrDefault(x => Tagged(x, component.Name)));

    /// <summary>
    /// What a link reaches is the element the model names, not another of its name: a child's tag resolves to the component
    /// the child is located as, and a proxy operation's call is made on the proxy the operation's owner is located as.
    /// </summary>
    private ClaimReading? Target(ClaimContext context, CodeGraph code, FileNode file, TypeNode type, IReadOnlyList<MarkupNode> markup,
        IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> units, IElement target)
    {
        var expected = context.ExpectedValue as IElement ?? target;
        var located = context.TypeOf(expected);
        if (located is { Kind: "component" })
        {
            // The tag that renders it, also under another name (a default import: <ProfileActivities /> for ProfileEvents), else one of its name.
            if ((Rendered(code, markup, type, located) ?? markup.FirstOrDefault(x => x.Component?.Name == located.Name)) is not { } tag)
            {
                return null;
            }

            return tag.Component is { } named && UiCode.ComponentOf(code, named, type) is { } resolved
                ? ClaimReading.Compared(resolved.Name, tag.At, resolved == located)
                : ClaimReading.CantVerify("unresolved", "The tag doesn't resolve to a component in scope.", tag.At);
        }

        // What the markup applies is the behaviour it names (an AngularJS attribute directive).
        if (located is not null && Applied(code, markup, located) is { } applied)
        {
            return ClaimReading.Compared(located.Name, applied.At, true);
        }

        if (Invocation(context, code, file, markup, units, target) is not { Value: CallNode call })
        {
            // A request straight to the operation's endpoint reaches the operation's own service.
            return Invocation(context, code, file, markup, units, target) is null && Request(context, code, units, target) is { } request
                ? ClaimReading.Compared(located?.Name ?? expected.Name, request.At, true)
                : null;
        }

        var on = call.Target?.Type;
        return ClaimReading.Compared(on?.Name ?? call.Receiver ?? call.Text, call.At, located is null || on == located || on is null && call.Receiver == located.Name);
    }

    /// <summary>
    /// A link in the markup, or a navigation in the code, to one of the target page's routes: its <c>page.route</c> claim's,
    /// else the vocabulary's <c>Route</c>. The code navigates with a router's or history's <c>push</c> or <c>replace</c>
    /// (vue-router, react-router 5), <c>navigate(...)</c> (react-router's <c>useNavigate()</c>, a data router's) or
    /// <c>redirect(...)</c>. A computed part of a link stands for a parameter; a link the code computes whole, where none
    /// matches, can't be verified.
    /// </summary>
    private ClaimReading Navigates(ClaimContext context, CodeGraph code, FileNode file, TypeNode type, IReadOnlyList<MarkupNode> markup, IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> units, IElement target, Span start)
    {
        // A route is shown without its slashes, so the root route is the empty one.
        var claimed = context.ClaimOn(target, "page.route")?.Expected ?? context.Claim.Bindings?.GetValueOrDefault("Route");
        if (claimed is null)
        {
            return ClaimReading.CantVerify("unresolved", $"`{target.Name}` has no route to link to.");
        }

        var routes = claimed.Split(',', StringSplitOptions.TrimEntries) is var split && split.All(x => x.Length > 0) ? split : [.. split.Where(x => x.Length > 0), ""];

        var links = MarkupLinks(code, type, markup).ToList();

        // A link by a route's name is to that route itself, so it is compared as one, its parameters' names aside.
        var named = MarkupRouteNames(markup).SelectMany(x => NamedRoute(code, x.Name).Select(path => (Path: path, x.At))).ToList();

        // A function the markup calls by name is the type's code too (:to="getStatusRoute(status)"), its links made where the
        // markup calls it.
        var called = new Dictionary<FunctionNode, (TypeNode Type, MemberNode Member, Span At)>();
        foreach (var (name, calledAt) in MarkupCalled(markup))
        {
            if (UiCode.FunctionNamed(code, file, type, name) is ({ } owner, { Body: { } body } function))
            {
                called.TryAdd(body, (owner, function, calledAt));
            }
        }

        // A link the markup binds to such a call (:to="getStatusRoute(status)") is read through the function, not computed.
        var followed = called.Values.Select(x => x.At).ToHashSet();
        links.RemoveAll(x => x.Path is null && followed.Contains(x.At));
        var reach = units.Concat(called.Select(x => (x.Value.Type, (MemberNode?)x.Value.Member, x.Key))).ToList();
        foreach (var (call, through, root) in Navigations(code, reach))
        {
            // A navigation in the code's own helper it calls (languageService.navigateWithUserLanguage(language, AUTH_URLS.logIn)
            // into router.navigate([pathToRedirect])) is read with the helper's parameters bound, at the call that leads there.
            var at = called.TryGetValue(root, out var marked) ? marked.At : through.Count > 0 ? through[0].At : call.At;
            // A navigation by a route's name is to the routes of that name; one whose name is computed can't be read.
            if (NamedNavigation(call) is { } routeNamed)
            {
                if (UiCode.Text(code.StringOf(routeNamed, through)) is { } routeName && !routeName.Contains(UiCode.Hole))
                {
                    named.AddRange(NamedRoute(code, routeName).Select(x => (Path: x, At: at)));
                }
                else
                {
                    links.Add((null, at));
                }

                continue;
            }

            // Each value a conditional or a local stands for is a link of its own: navigate(admin ? ['/admin'] : ['/']).
            var given = call.Arguments[0];
            foreach (var argument in given.Items.Count == 0 && given.Literal is null && given.Given.Count > 0 ? given.Given : [given])
            {
                // A router's commands, Angular's navigate(['/orders', id]): its segments, each value a hole.
                if (argument.Items.Count > 0)
                {
                    links.Add((UiCode.Commands(code, argument.Items, through), at));
                    continue;
                }

                var path = argument.Members.FirstOrDefault(x => x.Member is "path" or "pathname")?.Value;

                // A named route (vue-router's { name: 'status', params }) links to the routes of that name.
                if (path is null && argument.Members.FirstOrDefault(x => x.Member == "name")?.Value is { } nameValue
                    && UiCode.Text(code.StringOf(nameValue, through)) is { } routeName && !routeName.Contains(UiCode.Hole))
                {
                    named.AddRange(NamedRoute(code, routeName).Select(x => (Path: x, At: at)));
                    continue;
                }

                links.Add((UiCode.Text(code.StringOf(path ?? argument, through)), at));
            }
        }

        // Every link to the page is the Navigation's, by name first: two methods navigating there are both stated by it.
        var found = named.Where(x => x.Path is not null && routes.Any(route => UiCode.SameRoute(x.Path, route))).Select(x => x.At).ToList();
        Span? computed = null;
        foreach (var (written, at) in links)
        {
            var path = written is null ? null : Resolve(code, type, written);
            // A link the code computes whole (:to="target") can't be read; one with values in it (`/orders/${id}`) can.
            if (path is null || path.Contains(UiCode.Hole) && path.Replace("/", "").All(x => x == UiCode.Hole))
            {
                computed ??= at;
                continue;
            }

            if (routes.Any(route => UiCode.Matches(path, route)))
            {
                found.Add(at);
            }
        }

        if (found.Count > 0)
        {
            return ClaimReading.Found(target, found[0]).Through(found.Skip(1).Distinct().Where(x => x != found[0]));
        }

        return computed is { } unreadable ? ClaimReading.CantVerify("unreadable", "A link's path is computed.", unreadable) : ClaimReading.Absent(start);
    }

    /// <summary>
    /// The navigations the units make, nearest first: their own, then those of the code's own functions they call, each with the
    /// calls that lead to it, outermost first, and the unit it was reached from.
    /// </summary>
    private IEnumerable<(CallNode Call, IReadOnlyList<CallNode> Through, FunctionNode Root)> Navigations(CodeGraph code, IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> units)
    {
        var seen = new HashSet<FunctionNode>();
        var queue = new Queue<(TypeNode Type, FunctionNode Unit, IReadOnlyList<CallNode> Through, FunctionNode Root)>(units.Where(x => seen.Add(x.Unit)).Select(x => (x.Type, x.Unit, (IReadOnlyList<CallNode>)[], x.Unit)));
        while (queue.TryDequeue(out var current))
        {
            foreach (var call in current.Unit.Calls)
            {
                if (IsNavigation(call) || call.Arguments.Count > 0 && (PathNavigation(call) || NamedNavigation(call) is not null))
                {
                    yield return (call, current.Through, current.Root);
                    continue;
                }

                foreach (var (type, member) in UiCode.Reached(code, current.Type, call))
                {
                    if (member.Body is { } body && seen.Add(body))
                    {
                        queue.Enqueue((type, body, [.. current.Through, call], current.Root));
                    }
                }
            }
        }
    }

    private static readonly Regex Router = new(@"(?i)(router|history)$");

    /// <summary>
    /// A router's or history's <c>push</c>, <c>replace</c> or <c>resolve</c> (the route a link goes to, vue-router's
    /// <c>useRouter().resolve({ name })</c>), react-router's and data routers' <c>navigate</c> and <c>redirect</c>, Nuxt's
    /// <c>navigateTo</c>, Angular's <c>navigate</c> and <c>navigateByUrl</c>.
    /// </summary>
    private static bool IsNavigation(CallNode call) => call.Arguments.Count > 0 && (
        call.Name is "push" or "replace" or "resolve" && (call.Receiver is { } receiver && Router.IsMatch(receiver) || call.On is { Name: "useRouter" })
        || call is { Name: "navigate" or "redirect" or "navigateTo", Receiver: null }
        || call is { Name: "navigate" or "navigateByUrl", Receiver: { } on } && Router.IsMatch(on));

    /// <summary>
    /// The calls of the target operation the code makes, nearest first: in its own code, then in the code's own functions it
    /// calls, on the operation's located method or one of its name on the proxy's located type; or a call of it written in
    /// markup, with the proxy's file imported. The first is the reading; the others (<c>Also</c>) are the link's too, so every
    /// method making the call is located by it.
    /// </summary>
    private (object Value, Span At, IReadOnlyList<Span> Also)? Invocation(ClaimContext context, CodeGraph code, FileNode file, IReadOnlyList<MarkupNode> markup,
        IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> units, IElement operation)
    {
        var method = context.MemberOf(operation);
        var proxy = operation.ParentElement is { } parent ? context.TypeOf(parent) : null;
        var name = method?.Name ?? UiCode.Camel(operation.Name);
        bool IsOperation(CallNode call) => call.Target?.Member is { } reached && method is not null
            ? reached == method
            : call.Name == name && (proxy is null ? call.Receiver is not null : call.Target?.Type == proxy || call.Receiver == proxy.Name || call.ReceiverType?.Name == proxy.Name);

        var found = new List<CallNode>();
        var seen = new HashSet<FunctionNode>();
        var queue = new Queue<(TypeNode Type, FunctionNode Unit)>(units.Select(x => (x.Type, x.Unit)).Where(x => seen.Add(x.Unit)));
        while (queue.TryDequeue(out var current))
        {
            foreach (var call in current.Unit.Calls)
            {
                if (IsOperation(call))
                {
                    found.Add(call);
                    continue;
                }

                foreach (var (type, member) in UiCode.Reached(code, current.Type, call))
                {
                    if (member.Body is { } body && seen.Add(body))
                    {
                        queue.Enqueue((type, body));
                    }
                }
            }
        }

        if (found.Count > 0)
        {
            return (found[0], found[0].At, found.Skip(1).Select(x => x.At).ToList());
        }

        if (proxy is not null && file.Imports.Any(x => !x.TypeOnly && x.File is { } imported && proxy.Files.Contains(imported)) && MarkupCall(markup, name) is { } attribute)
        {
            return (attribute, attribute.At, []);
        }

        return null;
    }
}

/// <summary>
/// The links of TypeScript code that isn't a component: a store, service, utility or proxy, read from its code alone, so any
/// framework's modules are read alike.
/// </summary>
internal sealed class ModuleLinks : ScriptLinks
{
    protected override bool Answers(TypeNode type) => type.Kind != "component";
}
