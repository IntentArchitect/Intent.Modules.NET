using System.Text.RegularExpressions;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScriptUi;

namespace Intent.Modules.Common.DriftEngine.Stacks.AngularJs;

/// <summary>
/// Reads the User Interface claims (the <c>intent.ui</c> pack's kinds) of an AngularJS (1.x) front end: the components and
/// directives an <c>angular.module(...)</c> registers (<c>.component('orderLine', { bindings, templateUrl })</c>,
/// <c>.directive('orderLine', [() =&gt; ({ scope, templateUrl })])</c>), each a component of the registered name with its bindings
/// as members; the templates their <c>templateUrl</c>s name, claimed for AngularJS file by file; the pages ui-router's
/// <c>$stateProvider.state(...)</c> and ngRoute's <c>$routeProvider.when(...)</c> show; and the dialogs ui-bootstrap's
/// <c>$uibModal.open(...)</c> and Angular Material's <c>$mdDialog.show(...)</c> open. It reads the claims, never the designer,
/// and answers only for that code; stores, services and proxies, which any TypeScript front end writes alike, are
/// <c>intent.typescript.ui</c>'s. AngularJS has no standard route guard, page title or dialog state: a house reader reads them.
/// </summary>
public sealed class AngularJsExtension : IDriftExtension
{
    public string Id => "intent.angularjs";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["typescript", "angularjs"];

    public IEnumerable<ILanguage> Languages { get; } = [new AngularJsTemplates()];

    public IEnumerable<ICodeReader> Readers { get; } = [new AngularJsComponents(), new AngularJsMembers()];

    // Asked from the end: dialogs before the shared links, which read a Show Dialog as a tag.
    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new AngularJsLinks(), new AngularJsDialogs(), new AngularJsKinds(), new AngularJsInputs(), new AngularJsRegions()];
}

/// <summary>A binding a component or directive declares: <c>quantity: '='</c>, <c>label: '@title'</c>, <c>onSave: '&amp;'</c>.</summary>
/// <param name="Mode">The binding's symbol, <c>=</c>, <c>&lt;</c>, <c>@</c> or <c>&amp;</c>.</param>
/// <param name="Optional">Written with <c>?</c>: the parent may leave it out.</param>
/// <param name="Attribute">The attribute a parent binds it with, when another than its name (<c>'@title'</c>).</param>
public sealed record AngularJsBinding(string Name, string Mode, bool Optional, string? Attribute, Span At);

/// <summary>A component or directive an AngularJS module registers.</summary>
/// <param name="Name">The name it registers, the tag or attribute a template renders it with in kebab case: <c>orderLine</c>, <c>&lt;order-line&gt;</c>.</param>
/// <param name="Kind"><c>component</c> or <c>directive</c>.</param>
/// <param name="Given">What it is registered with: the component's definition, or the directive's factory.</param>
/// <param name="Definition">Its definition object's members: <c>restrict</c>, <c>scope</c>, <c>bindings</c>, <c>templateUrl</c>, <c>controller</c>.</param>
/// <param name="Element">A template renders it as an element (<c>restrict</c> holds <c>E</c>, as a component's always does).</param>
/// <param name="Attribute">A template renders it as an attribute (<c>restrict</c> holds <c>A</c>).</param>
/// <param name="Controller">The class its <c>controller</c> names, whose code is its code too.</param>
/// <param name="TemplateUrl">Its <c>templateUrl</c>, as written.</param>
/// <param name="Template">Its inline <c>template</c>, and where its text starts.</param>
public sealed record AngularJsRegistration(string Name, string Kind, CallNode Call, string File, ValueNode Given, IReadOnlyList<InitializerNode> Definition, bool Element, bool Attribute,
    IReadOnlyList<AngularJsBinding> Bindings, TypeNode? Controller, string? TemplateUrl, (string Text, Span At)? Template)
{
    /// <summary>
    /// It is a component: it renders a template of its own, or is only ever an element. A directive a template applies as an
    /// attribute with no template of its own (<c>restrict: 'A'</c>, a <c>link</c> function) adds behaviour to the element it is
    /// on: the designer's Behaviour. A definition the code doesn't give readably says neither, so it stays a component.
    /// </summary>
    public bool IsComponent => Definition.Count == 0 || TemplateUrl is not null || Template is not null || !Attribute;

    /// <summary>The component the graph has for it, once <see cref="AngularJsComponents"/> has read it.</summary>
    public TypeNode? Type { get; internal set; }
}

/// <summary>A page a router shows: a ui-router state, or an ngRoute route.</summary>
/// <param name="Name">Its name, which a link can name it by (ui-router's <c>orders.detail</c>); null for an ngRoute route.</param>
/// <param name="Path">
/// Its full URL path without its query, its parents' URLs before it as ui-router appends them: <c>/orders/{id}</c>, or
/// <c>/tabs/{tabId}settings</c> for <c>settings/</c> under <c>/tabs/{tabId}</c>; null for a state with no URL.
/// </param>
/// <param name="Query">The query parameters its URL declares, its parents' included: <c>loggedOut</c> of <c>/login?loggedOut</c>.</param>
/// <param name="Params">The parameters its <c>params</c> declares besides its URL's, which the URL doesn't carry.</param>
/// <param name="Page">The class it shows: its controller's, else the class whose static member gives its definition (<c>LoginState.state()</c>).</param>
/// <param name="TemplateUrl">Its <c>templateUrl</c>, as written.</param>
/// <param name="From">The file its definition is in.</param>
/// <param name="At">Where its definition is.</param>
public sealed record AngularJsState(string? Name, string? Path, IReadOnlyList<string> Query, IReadOnlyList<string> Params, TypeNode? Page, string? TemplateUrl,
    (string Text, Span At)? Template, string From, bool Abstract, Span At)
{
    /// <summary>The states above it whose URLs its URL joins, outermost first.</summary>
    public IReadOnlyList<Span> Parents { get; init; } = [];

    /// <summary>Other states name it as their parent, so what it shows hosts theirs in its <c>ui-view</c>.</summary>
    public bool Parent { get; init; }

    /// <summary>
    /// The services its definition has AngularJS inject, by name: what its <c>resolve</c> functions and an inline
    /// <c>controller</c> take, by their parameters' names or their injection array's (<c>['OrderService', (orders) =&gt; ...]</c>).
    /// </summary>
    public IReadOnlyList<(string Name, Span At)> Injects { get; init; } = [];
}

/// <summary>
/// An AngularJS application's components, pages and dialogs as its code states them, read once per run. Public, so a house
/// reader can read what its own services make of them: a state its dialog service opens, the guard its <c>data</c> names.
/// </summary>
public sealed class AngularJsSite
{
    public List<AngularJsRegistration> Registrations { get; } = [];

    public List<AngularJsState> States { get; } = [];

    /// <summary>Each class or component a dialog service opens (<c>$uibModal.open({ controller: ConfirmController })</c>), with the calls that open it.</summary>
    public Dictionary<TypeNode, List<CallNode>> Opened { get; } = new(ReferenceEqualityComparer.Instance);

    /// <summary>The template a dialog's opening names, by the class or component it opens.</summary>
    public Dictionary<TypeNode, (string TemplateUrl, string From)> DialogTemplates { get; } = new(ReferenceEqualityComparer.Instance);

    /// <summary>The controllers a module registers by name (<c>.controller('OrderController', OrderController)</c>).</summary>
    public Dictionary<string, TypeNode> Controllers { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// The services, factories, providers and filters a module registers by name, which AngularJS injects by that name: a class
    /// (<c>.service('orderService', OrderService)</c>), or the type an inline function's registration declares
    /// (<c>.service('ElectronIpcRenderer', () =&gt; ...)</c>), once <see cref="AngularJsComponents"/> has read it.
    /// </summary>
    public Dictionary<string, TypeNode> Services { get; } = new(StringComparer.Ordinal);

    /// <summary>The registrations made with an inline function, each of which declares the element its name is.</summary>
    internal List<(string Name, CallNode Call, string File, ValueNode Given)> InlineServices { get; } = [];

    /// <summary>The names AngularJS injects a type by: its own, and each a module registers it under.</summary>
    public IReadOnlySet<string> NamesOf(TypeNode type) =>
        Services.Where(x => x.Value == type).Select(x => x.Key)
            .Concat(Controllers.Where(x => x.Value == type).Select(x => x.Key))
            .Append(type.Name).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Every <c>templateUrl</c> the code writes, wherever (a popover's or a house dialog service's definition too), with the
    /// file it is written in and the code it is written in: AngularJS's own key for a template, so the file it names is
    /// AngularJS's, whatever renders it. A part the code computes is a hole (<c>`${__dirname}/splash.html`</c>); one a helper
    /// is given (<c>form(templateUrl, ...)</c> returning <c>{ templateUrl }</c>) is each URL its callers give it.
    /// </summary>
    public List<(string Url, string From, Span At, TypeNode? In)> TemplateUrls { get; } = [];

    public static AngularJsSite Of(CodeGraph code)
    {
        if (code.Get<AngularJsSite>() is { } cached)
        {
            return cached;
        }

        var site = Read(code);
        code.Set(site);
        return site;
    }

    /// <summary>The code is AngularJS's to read: a component a module registers, a page a router shows, or a dialog a dialog service opens.</summary>
    public bool Owns(TypeNode? type) =>
        type is not null && (AngularJsCode.IsRegistered(type) || States.Any(x => x.Page == type) || Opened.ContainsKey(type));

    public AngularJsRegistration? RegistrationOf(TypeNode type) => Registrations.FirstOrDefault(x => x.Type == type);

    public IReadOnlyList<AngularJsState> StatesOf(TypeNode type) => States.Where(x => x.Page == type).ToList();

    private static AngularJsSite Read(CodeGraph code)
    {
        var site = new AngularJsSite();
        var (calls, templateUrls) = AngularJsCode.Walk(code);
        var parameters = new Dictionary<ParameterNode, (TypeNode Type, MemberNode Member, int Index)>();
        foreach (var url in templateUrls)
        {
            if (url.Parameter is { } parameter)
            {
                if (parameters.Count == 0)
                {
                    foreach (var type in code.Types.Where(UiCode.IsTypeScript))
                    {
                        foreach (var member in type.Members)
                        {
                            for (var i = 0; i < member.Parameters.Count; i++)
                            {
                                parameters.TryAdd(member.Parameters[i], (type, member, i));
                            }
                        }
                    }
                }

                // A helper given the URL: each of its callers' arguments, written in the caller's code.
                if (parameters.TryGetValue(parameter, out var helper))
                {
                    foreach (var call in calls.Where(x => x.Arguments.Count > helper.Index && (x.Target?.Member == helper.Member
                                 || x.Target is null && x.Name == helper.Member.Name && (x.Receiver == "this" || x.Receiver?.Split('.')[^1] == helper.Type.Name))))
                    {
                        site.Add(code, call.Arguments[helper.Index]);
                    }
                }

                continue;
            }

            site.Add(code, url);
        }

        var raw = new List<(string? Name, IReadOnlyList<InitializerNode> Config, TypeNode? Owner, string From, Span At, string? Url)>();
        foreach (var call in calls)
        {
            if (call is { Name: "controller", Arguments.Count: >= 2 } && AngularJsCode.OnModule(code, call)
                && AngularJsCode.Named(code, call.Arguments[0]) is { } controllerName && AngularJsCode.ClassOf(code, call.Arguments[1]) is { } controller)
            {
                site.Controllers.TryAdd(controllerName, controller);
            }
            else if (call is { Name: "service" or "factory" or "provider" or "filter", Arguments.Count: >= 2 } && AngularJsCode.OnModule(code, call)
                     && AngularJsCode.Named(code, call.Arguments[0]) is { } serviceName)
            {
                // A class it names is the service, as is one its inline function gives an instance of, since AngularJS injects
                // what a factory returns; any other function, inline or named (or an injection array ending in one), declares it.
                if ((AngularJsCode.ClassOf(code, call.Arguments[1])
                     ?? (call.Name is "service" or "factory" ? AngularJsCode.InstanceOf(code, call.Arguments[1]) : null)) is { } service)
                {
                    site.Services.TryAdd(serviceName, service);
                }
                else if (AngularJsCode.InlineFunction(call.Arguments[1]) is not null || AngularJsCode.NamesFunction(call.Arguments[1]))
                {
                    site.InlineServices.Add((serviceName, call, call.At.File, call.Arguments[1]));
                }
            }
        }

        foreach (var call in calls)
        {
            var from = call.At.File;
            if (call is { Name: "directive" or "component", Arguments.Count: >= 2 } && AngularJsCode.OnModule(code, call)
                && AngularJsCode.Named(code, call.Arguments[0]) is { } name)
            {
                site.Registrations.Add(Registration(code, site, call, name, from));
            }
            else if (call is { Name: "state", Arguments.Count: >= 1 } && AngularJsCode.On(call, "$stateProvider", "IStateProvider", "StateProvider"))
            {
                var named = call.Arguments.Count >= 2 ? AngularJsCode.Named(code, call.Arguments[0]) : null;
                var (config, owner) = AngularJsCode.Config(code, call.Arguments[^1]);
                if (config.Count > 0)
                {
                    raw.Add((named ?? Text(code, config, "name"), config, owner, from, call.At, Text(code, config, "url")));
                }
            }
            else if (call is { Name: "when", Arguments.Count: >= 2 } && AngularJsCode.On(call, "$routeProvider", "IRouteProvider", "RouteProvider")
                     && AngularJsCode.Named(code, call.Arguments[0]) is { } route)
            {
                var (config, owner) = AngularJsCode.Config(code, call.Arguments[1]);
                raw.Add((null, config, owner, from, call.At, route));
            }
            else if (call is { Name: "open", Arguments.Count: >= 1 } && AngularJsCode.On(call, "$uibModal", "$modal", "IModalService")
                     || call is { Name: "show", Arguments.Count: >= 1 } && AngularJsCode.On(call, "$mdDialog", "IDialogService"))
            {
                var (config, _) = AngularJsCode.Config(code, call.Arguments[0]);
                var opened = Member(config, "controller") is { } controller ? AngularJsCode.ControllerOf(code, site, controller) : null;
                if (opened is null && Member(config, "component") is { } component && AngularJsCode.Named(code, component) is { } componentName)
                {
                    opened = site.Registrations.FirstOrDefault(x => x.Name == componentName)?.Type;
                    site._pendingDialogs.Add((componentName, call, Text(code, config, "templateUrl"), from));
                }

                if (opened is not null)
                {
                    (site.Opened.TryGetValue(opened, out var list) ? list : site.Opened[opened] = []).Add(call);
                    if (Text(code, config, "templateUrl") is { } template)
                    {
                        site.DialogTemplates.TryAdd(opened, (template, from));
                    }
                }
            }
        }

        site.ReadStates(code, raw);
        return site;
    }

    /// <summary>A template URL the code gives, with the innermost type its code is in (a class's member, else its file's module).</summary>
    private void Add(CodeGraph code, ValueNode url)
    {
        if (UiCode.Text(code.StringOf(url)) is not { Length: > 0 } text || text.Replace(UiCode.Hole.ToString(), "").Trim('/').Length == 0)
        {
            return;
        }

        var file = url.At.File;
        var holder = code.Types.Where(x => x.Files.Contains(file) && x.Declarations.Any(d => d.File == file && d.Contains(url.At)))
                         .MinBy(x => x.Declarations.Where(d => d.File == file).Min(d => (d.EndLine ?? d.Line) - d.Line))
                     ?? code.Types.FirstOrDefault(x => x.Kind == "module" && x.Files.Contains(file));
        TemplateUrls.Add((text, file, url.At, holder));
    }

    /// <summary>Dialogs a dialog service opens by a registered component's name, joined once the components are read.</summary>
    private readonly List<(string Component, CallNode Call, string? TemplateUrl, string From)> _pendingDialogs = [];

    /// <summary>Joins the dialogs opened by a component's name to the component the graph now has for it.</summary>
    internal void JoinDialogs()
    {
        foreach (var (component, call, _, _) in _pendingDialogs)
        {
            if (Registrations.FirstOrDefault(x => x.Name == component)?.Type is { } type)
            {
                (Opened.TryGetValue(type, out var list) ? list : Opened[type] = []).Add(call);
            }
        }

        _pendingDialogs.Clear();
    }

    private static AngularJsRegistration Registration(CodeGraph code, AngularJsSite site, CallNode call, string name, string from)
    {
        var kind = call.Name;
        var given = call.Arguments[1];
        var definition = kind == "component" ? AngularJsCode.ObjectOf(code, given) : AngularJsCode.Directive(code, given);
        var restrict = Text(code, definition, "restrict") ?? (kind == "component" ? "E" : "EA");
        var bindings = kind == "component"
            ? Member(definition, "bindings")
            : Member(definition, "bindToController") is { Members.Count: > 0 } toController ? toController : Member(definition, "scope");
        var controller = Member(definition, "controller") is { } named ? AngularJsCode.ControllerOf(code, site, named) : null;
        var template = Member(definition, "template") is { } inline && UiCode.Text(code.StringOf(inline)) is { } text && !text.Contains(UiCode.Hole) ? (text, inline.At) : ((string, Span)?)null;
        return new AngularJsRegistration(name, kind, call, from, given, definition, restrict.Contains('E'), restrict.Contains('A'),
            bindings is null ? [] : AngularJsCode.ObjectOf(code, bindings).Select(x => Binding(code, x)).OfType<AngularJsBinding>().ToList(),
            controller, Text(code, definition, "templateUrl"), template);
    }

    private static readonly Regex BindingSyntax = new(@"^\s*([@=<&])\s*(\??)\s*([\w-]*)\s*$", RegexOptions.Compiled);

    private static AngularJsBinding? Binding(CodeGraph code, InitializerNode member) =>
        UiCode.Text(code.StringOf(member.Value)) is { } written && BindingSyntax.Match(written) is { Success: true } match
            ? new AngularJsBinding(member.Member, match.Groups[1].Value, match.Groups[2].Value == "?", match.Groups[3].Value is { Length: > 0 } attribute ? attribute : null, member.Value.At)
            : null;

    /// <summary>
    /// The states and routes with their full paths: a ui-router state's URL joins its parent's (named by <c>parent</c>, or by its
    /// name's dotted prefix), unless it starts with <c>^</c>; its query parameters are its parents' and its own.
    /// </summary>
    private void ReadStates(CodeGraph code, IReadOnlyList<(string? Name, IReadOnlyList<InitializerNode> Config, TypeNode? Owner, string From, Span At, string? Url)> raw)
    {
        var byName = raw.Where(x => x.Name is not null).GroupBy(x => x.Name!).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);
        string? ParentOf((string? Name, IReadOnlyList<InitializerNode> Config, TypeNode? Owner, string From, Span At, string? Url) state) =>
            Text(code, state.Config, "parent") ?? (state.Name is { } name && name.LastIndexOf('.') is > 0 and var dot ? name[..dot] : null);

        (string? Path, List<string> Query, List<Span> Parents) Full((string? Name, IReadOnlyList<InitializerNode> Config, TypeNode? Owner, string From, Span At, string? Url) state, int depth)
        {
            var (path, query) = Split(state.Url);
            if (depth > 12 || state.Url?.StartsWith('^') == true || ParentOf(state) is not { } parent || !byName.TryGetValue(parent, out var above))
            {
                return (state.Url is null ? null : path.TrimStart('^'), query, []);
            }

            // ui-router appends a child's URL to its parent's as written: /tabs/{tabId} and configuration/ are /tabs/{tabId}configuration/.
            var (abovePath, aboveQuery, parents) = Full(above, depth + 1);
            return (abovePath is null && state.Url is null ? null : (abovePath ?? "") + path, [.. aboveQuery, .. query], [.. parents, above.At]);
        }

        var parentNames = raw.Select(ParentOf).OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var state in raw)
        {
            var (full, query, parents) = Full(state, 0);
            var path = full is null ? null : Normal(full);
            var parameters = Member(state.Config, "params")?.Members.Select(x => x.Member).ToList() ?? [];
            var isAbstract = Member(state.Config, "abstract")?.Literal is { Kind: "boolean", Value: "true" };
            var isParent = state.Name is { } name && parentNames.Contains(name);
            // A state's views each show a controller of their own, with the state's URL.
            IReadOnlyList<IReadOnlyList<InitializerNode>> views = Member(state.Config, "views")?.Members.Select(x => AngularJsCode.ObjectOf(code, x.Value)).Where(x => x.Count > 0).ToList() ?? [];
            if (views.Count == 0)
            {
                views = [state.Config];
            }

            // What the state's resolve functions have AngularJS inject, by name.
            var resolved = (Member(state.Config, "resolve") is { } resolve ? AngularJsCode.ObjectOf(code, resolve) : [])
                .SelectMany(x => AngularJsCode.Injected(x.Value)).ToList();
            foreach (var shown in views)
            {
                var page = Member(shown, "controller") is { } controller ? AngularJsCode.ControllerOf(code, this, controller) : null;
                page ??= state.Owner;
                var template = Member(shown, "template") is { } inline && UiCode.Text(code.StringOf(inline)) is { } text && !text.Contains(UiCode.Hole) ? (text, inline.At) : ((string, Span)?)null;
                // An inline controller (a function, or an injection array ending in one) is given what it names, as resolve's are.
                var injects = Member(shown, "controller") is { } given && AngularJsCode.InlineFunction(given) is not null
                    ? [.. resolved, .. AngularJsCode.Injected(given)]
                    : resolved;
                States.Add(new AngularJsState(state.Name, path, query, parameters.Except(query).ToList(), page, Text(code, shown, "templateUrl"), template, state.From, isAbstract, state.At)
                {
                    Parents = parents,
                    Parent = isParent,
                    Injects = injects
                });
            }
        }
    }

    /// <summary>A URL's path and its query parameters' names: <c>/orders/{id}</c> and <c>tab</c> for <c>/orders/{id:int}?tab</c>, <c>{page:int}</c> as <c>page</c>.</summary>
    private static (string Path, List<string> Query) Split(string? url)
    {
        if (url is null)
        {
            return ("", []);
        }

        var question = url.IndexOf('?');
        var path = question < 0 ? url : url[..question];
        var query = question < 0
            ? []
            : url[(question + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => Regex.Match(x, @"^\{?(\w+)").Groups[1].Value).Where(x => x.Length > 0).ToList();
        // ui-router's typed parameters, {id:int} or {id:[0-9]+}, are {id} as the model's routes write them.
        return (Regex.Replace(path, @"\{(\w+):[^}]*\}", "{$1}"), query);
    }

    /// <summary>A full URL path as a route: one leading slash, none trailing, no empty segment.</summary>
    private static string Normal(string path) => "/" + string.Join("/", path.Split('/', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The parameters a path declares: ngRoute's and ui-router's <c>:id</c>, ui-router's <c>{id}</c>.</summary>
    internal static IEnumerable<string> Parameters(string path) =>
        Regex.Matches(path, @":(\w+)|\{(\w+)\}").Select(x => x.Groups[1].Success ? x.Groups[1].Value : x.Groups[2].Value);

    private static ValueNode? Member(IReadOnlyList<InitializerNode> members, string name) => members.FirstOrDefault(x => x.Member == name)?.Value;

    private static string? Text(CodeGraph code, IReadOnlyList<InitializerNode> members, string name) =>
        Member(members, name) is { } value && UiCode.Text(code.StringOf(value)) is { } text && !text.Contains(UiCode.Hole) ? text : null;
}

/// <summary>What AngularJS's readers share: what its code registers, configures and opens, read from the TypeScript language's graph.</summary>
public static class AngularJsCode
{
    /// <summary>A component an AngularJS module registers (<see cref="AngularJsComponents"/>): it carries its registration as an attribute.</summary>
    public static bool IsRegistered(TypeNode? type) => type is not null && type.Attributes.Any(x => x.Name is RegisteredDirective or RegisteredComponent);

    internal const string RegisteredDirective = "angular.directive";

    internal const string RegisteredComponent = "angular.component";

    /// <summary>The calls an AngularJS module's registration chain is made of: <c>angular.module('app').component(...).directive(...)</c>.</summary>
    private static readonly HashSet<string> ModuleMethods =
        ["component", "directive", "controller", "service", "factory", "provider", "filter", "constant", "value", "config", "run", "decorator", "animation"];

    /// <summary>
    /// The call is made on an AngularJS module: on <c>angular.module(...)</c>, through a chain of its registrations, or on a
    /// variable or field holding one (<c>const app = angular.module('app', [])</c>), or typed as one (<c>ng.IModule</c>).
    /// </summary>
    public static bool OnModule(CodeGraph code, CallNode call)
    {
        for (var current = call; current is not null; current = current.On)
        {
            if (current != call && current is { Name: "module", Receiver: "angular" })
            {
                return true;
            }

            if (current != call && !ModuleMethods.Contains(current.Name))
            {
                return false;
            }

            if (current.ReceiverType?.Name is "IModule" || current.Receiver is { } receiver && HoldsModule(code, current.At.File, receiver))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HoldsModule(CodeGraph code, string file, string receiver) =>
        Regex.IsMatch(receiver, @"^\w+$")
        && code.Types.Where(x => x.Files.Contains(file)).SelectMany(x => x.Members)
            .Any(x => x.Name == receiver && x.Value?.Call is { Name: "module", Receiver: "angular" });

    /// <summary>
    /// The call is made on an injected AngularJS service of a name (<c>$stateProvider.state(...)</c>, <c>this.$uibModal.open(...)</c>,
    /// a chain of its calls), or on one typed as its interface (<c>stateProvider: ng.ui.IStateProvider</c>). AngularJS injects by
    /// these names, so they are the service.
    /// </summary>
    public static bool On(CallNode call, string service, params string[] types)
    {
        for (var current = call; current is not null; current = current.On)
        {
            if (current.Receiver is { } receiver && (receiver == service || receiver.EndsWith("." + service, StringComparison.Ordinal))
                || current.ReceiverType?.Name is { } typed && types.Contains(typed))
            {
                return true;
            }

            if (current.On is { } on && on.Name != call.Name)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>The text a value gives, when the code gives it whole: a registration's name, a state's.</summary>
    public static string? Named(CodeGraph code, ValueNode value) => UiCode.Text(code.StringOf(value)) is { } text && !text.Contains(UiCode.Hole) ? text : null;

    /// <summary>
    /// An object's members: written in place, a constant or field holding one, what a function given it returns, or, for
    /// <c>new X()</c>, the class's fields' initializers (a directive written as a class).
    /// </summary>
    public static IReadOnlyList<InitializerNode> ObjectOf(CodeGraph code, ValueNode value, int depth = 0)
    {
        if (value.Members.Count > 0)
        {
            return value.Members;
        }

        if (depth > 4)
        {
            return [];
        }

        if (value.Field?.Member.Value is { } held && !ReferenceEquals(held, value))
        {
            return ObjectOf(code, held, depth + 1);
        }

        if (value.Creations.FirstOrDefault() is { } creation && code.TypesNamed(creation.Type.Name).FirstOrDefault(x => x.Kind == "class") is { } made)
        {
            return Fields(made);
        }

        if (value.Call is { } call && Returned(code, call) is { } returned)
        {
            return ObjectOf(code, returned, depth + 1);
        }

        return [];
    }

    /// <summary>
    /// A directive's definition: what its factory returns, the factory given as itself, as the last item of an injection array,
    /// or as a call that makes it; else the class a call making the factory is given (<c>DirectiveHelper.factory(OrderLineDirective)</c>),
    /// whose fields are the definition.
    /// </summary>
    public static IReadOnlyList<InitializerNode> Directive(CodeGraph code, ValueNode given)
    {
        var factory = given.Items.Count > 0 ? given.Items[^1] : given;
        foreach (var function in Functions(code, factory))
        {
            foreach (var returned in function.Returns)
            {
                if (ObjectOf(code, returned) is { Count: > 0 } definition)
                {
                    return definition;
                }

                // A factory returning a function returns the directive's link function, AngularJS's shorthand for { link }.
                if (returned.Function is not null)
                {
                    return [new InitializerNode("link", returned)];
                }
            }
        }

        return GivenClass(code, factory) is { } written ? Fields(written) : [];
    }

    /// <summary>
    /// The class a directive's definition is (<c>() =&gt; new App.OrderLineDirective()</c>, or one a call making the factory is
    /// given); null for a definition written as an object.
    /// </summary>
    public static TypeNode? DefinitionClass(CodeGraph code, ValueNode given)
    {
        var factory = given.Items.Count > 0 ? given.Items[^1] : given;
        return Functions(code, factory).SelectMany(x => x.Returns).SelectMany(x => x.Creations)
                   .Select(x => code.TypesNamed(x.Type.Name).Where(t => t.Kind == "class" && UiCode.IsTypeScript(t)).ToList())
                   .FirstOrDefault(x => x.Count == 1)?[0]
               ?? GivenClass(code, factory);
    }

    /// <summary>
    /// The definition's members a directive's class declares: <c>restrict</c>, <c>scope</c>, <c>templateUrl</c> and the rest, as
    /// its fields give them, and its <c>link</c>, <c>compile</c> or <c>controller</c> written as a method.
    /// </summary>
    private static IReadOnlyList<InitializerNode> Fields(TypeNode type) =>
        type.Members.Where(x => x.Kind is "field" or "property" && !x.IsStatic && x.Value is not null).Select(x => new InitializerNode(x.Name, x.Value!))
            .Concat(type.Members.Where(x => x is { Kind: "method", IsStatic: false, Body: not null } && DefinitionMembers.Contains(x.Name))
                .Select(x => new InitializerNode(x.Name, new ValueNode { Text = x.Name, Function = x.Body, At = x.At })))
            .ToList();

    private static readonly HashSet<string> DefinitionMembers = ["restrict", "template", "templateUrl", "scope", "bindToController", "link", "compile", "controller", "transclude"];

    /// <summary>
    /// Every option a directive's definition object takes, as AngularJS's <c>ng.IDirective</c> declares them: the members that tell
    /// a class apart as a definition (<see cref="DefinitionMembers"/>) and the rest a definition may set.
    /// </summary>
    private static readonly HashSet<string> DefinitionOptions =
        [.. DefinitionMembers, "controllerAs", "require", "replace", "priority", "terminal", "multiElement", "templateNamespace", "name"];

    /// <summary>A directive definition's option of the name: <c>scope</c>, <c>templateUrl</c>, <c>controllerAs</c> and the rest.</summary>
    public static bool IsDefinitionOption(string name) => DefinitionOptions.Contains(name);

    /// <summary>A class a call making a directive's factory is given, whose members are a directive's definition's.</summary>
    private static TypeNode? GivenClass(CodeGraph code, ValueNode factory) =>
        factory.Call?.Arguments.Select(x => ClassOf(code, x)).OfType<TypeNode>()
            .FirstOrDefault(x => x.Members.Any(m => !m.IsStatic && DefinitionMembers.Contains(m.Name)));

    /// <summary>The functions a value is: written in place, a function a name holds, or what a call it is returns (<c>OrderLine.factory()</c>).</summary>
    private static IEnumerable<FunctionNode> Functions(CodeGraph code, ValueNode value)
    {
        if (value.Function is { } function)
        {
            yield return function;
        }

        if (value.Field?.Member is { } member)
        {
            if (member.Body is { } body)
            {
                yield return body;
            }

            if (member.Value?.Function is { } held)
            {
                yield return held;
            }
        }

        if (value.Call is { } call && Returned(code, call) is { } made)
        {
            if (made.Function is { } returned)
            {
                yield return returned;
            }
            else
            {
                // The factory a static method gives: OrderLine.factory() returning () => new OrderLine().
                yield return new FunctionNode { Returns = [made], At = made.At };
            }
        }

        // A function declared beside the registration, named by it (['InputManager', standaloneModalRoute]): its file's, else
        // the code's one function of the name.
        if (value is { Function: null, Field: null, Call: null, Literal: null } && Regex.IsMatch(value.Text, @"^[\w$.]+$"))
        {
            var name = value.Text[(value.Text.LastIndexOf('.') + 1)..];
            var named = code.Types.Where(x => x.Files.Contains(value.At.File)).SelectMany(x => x.Members).Where(x => x.Kind == "method" && x.Name == name && x.Body is not null).ToList();
            if (named.Count == 0)
            {
                named = code.TypesNamed(name).Count == 0
                    ? code.Types.Where(x => x.Kind == "module" && UiCode.IsTypeScript(x)).SelectMany(x => x.Members).Where(x => x.Kind == "method" && x.Name == name && x.Body is not null).ToList()
                    : [];
            }

            if (named is [var only])
            {
                yield return only.Body!;
            }
        }
    }

    /// <summary>What the method or function-valued property a call runs returns: <c>X.state()</c> of <c>static state = () =&gt; ({ ... })</c>.</summary>
    private static ValueNode? Returned(CodeGraph code, CallNode call)
    {
        var member = call.Target?.Member;
        if (member is null && call.Receiver is { } receiver && ClassNamed(code, receiver, call.Name) is { } owner)
        {
            member = owner.Members.FirstOrDefault(x => x.Name == call.Name);
        }

        return member?.Body?.Returns.FirstOrDefault() ?? member?.Value?.Function?.Returns.FirstOrDefault();
    }

    /// <summary>
    /// A state's or dialog's definition, and the class it comes from when a static member gives it
    /// (<c>$stateProvider.state('login', LoginState.state())</c>): an object written in place, a constant, or what the call returns.
    /// </summary>
    public static (IReadOnlyList<InitializerNode> Config, TypeNode? Owner) Config(CodeGraph code, ValueNode value)
    {
        TypeNode? owner = null;
        if (value.Call is { } call)
        {
            owner = call.Target?.Type is { Kind: "class" } target ? target : call.Receiver is { } receiver ? ClassNamed(code, receiver, call.Name) : null;
        }
        else if (value.Field is { Type.Kind: "class" } field)
        {
            owner = field.Type;
        }

        return (ObjectOf(code, value), owner);
    }

    /// <summary>The class a controller is: one named (<c>controller: OrderController</c>, as the last item of an injection array), or one a module registers by the name given (<c>controller: 'OrderController as vm'</c>).</summary>
    public static TypeNode? ControllerOf(CodeGraph code, AngularJsSite site, ValueNode value)
    {
        if (Named(code, value) is { } name)
        {
            var registered = name.Split(" as ")[0].Trim();
            return site.Controllers.GetValueOrDefault(registered) ?? ClassNamed(code, registered);
        }

        return ClassOf(code, value);
    }

    /// <summary>The function a value gives inline: a function or lambda, or the last item of an injection array; null for anything else.</summary>
    public static FunctionNode? InlineFunction(ValueNode value) =>
        value.Function ?? (value.Items.Count > 0 ? value.Items[^1].Function : null);

    /// <summary>
    /// Whether a value gives a function by its name, as AngularJS takes a registration's: <c>codeBreaks</c>, or the last item of an
    /// injection array (<c>['$showdown', stripHtmlFilter]</c>). A class it names is <see cref="ClassOf"/>'s.
    /// </summary>
    public static bool NamesFunction(ValueNode value) =>
        IsName(value.Items.Count > 0 ? value.Items[^1] : value);

    private static bool IsName(ValueNode value) =>
        value.Literal is null && value.Items.Count == 0 && value.Members.Count == 0 && value.Call is null
        && Regex.IsMatch(value.Text.Trim(), @"^[A-Za-z_$][\w$]*(\.[A-Za-z_$][\w$]*)*$");

    /// <summary>
    /// The names AngularJS injects into a function a value gives, as its injector reads them: an injection array's strings
    /// (<c>['OrderService', '$state', (orders, state) =&gt; ...]</c>), else the function's parameters' names.
    /// </summary>
    public static IEnumerable<(string Name, Span At)> Injected(ValueNode value)
    {
        var named = value.Items.Where(x => x.Literal is { Kind: "string", Value: { } }).Select(x => (x.Literal!.Value!, x.At)).ToList();
        if (named.Count > 0)
        {
            return named;
        }

        return InlineFunction(value)?.Parameters.Where(x => !x.Unnamed).Select(x => (x.Name, x.At)) ?? [];
    }

    /// <summary>
    /// The class of the code's own an inline function gives an instance of, as AngularJS injects what a factory returns: each
    /// return creates it (<c>() =&gt; new ToastService()</c>) or reads a static member of it of its type, or created as one
    /// (<c>() =&gt; ToastService.default</c>, <c>return StoreService.shared;</c>). Null when the returns give no one class.
    /// </summary>
    public static TypeNode? InstanceOf(CodeGraph code, ValueNode value)
    {
        var classes = (InlineFunction(value)?.Returns ?? []).Select(x => Instance(code, x)).Distinct().ToList();
        return classes is [{ } only] ? only : null;

        static TypeNode? Instance(CodeGraph code, ValueNode returned)
        {
            if (returned.Creations is [var creation])
            {
                return ClassNamed(code, creation.Type.Name);
            }

            var text = returned.Text.Trim();
            var dot = text.LastIndexOf('.');
            if (dot <= 0 || returned.Call is not null)
            {
                return null;
            }

            var name = text[(dot + 1)..];
            return ClassNamed(code, text[..dot], name) is { } owner
                   && owner.Members.FirstOrDefault(x => x.Name == name && x.IsStatic && x.Kind is "property" or "field") is { } member
                   && (member.Type?.Name == owner.Name || member.Type is null && member.Value?.Creations.Any(x => x.Type.Name == owner.Name) == true)
                ? owner
                : null;
        }
    }

    /// <summary>The class a value names: <c>OrderController</c>, <c>App.Orders.OrderController</c>, or the last item of an injection array.</summary>
    public static TypeNode? ClassOf(CodeGraph code, ValueNode value)
    {
        var named = value.Items.Count > 0 ? value.Items[^1] : value;
        return named.Function is null && named.Literal is null ? ClassNamed(code, named.Text) : null;
    }

    /// <param name="member">The member the code calls on it (<c>PopoverHost.state()</c>), which decides between several classes of the name.</param>
    private static TypeNode? ClassNamed(CodeGraph code, string text, string? member = null)
    {
        var name = text.Trim();
        if (!Regex.IsMatch(name, @"^[\w$.]+$"))
        {
            return null;
        }

        var last = name[(name.LastIndexOf('.') + 1)..];
        var classes = code.TypesNamed(last).Where(x => x.Kind == "class" && UiCode.IsTypeScript(x)).ToList();
        // Of several, the one with the member called on it: an Electron main process's module class `PopoverHost` has no static
        // `state()`, the renderer's `PopoverHost` that gives the popover-host state does.
        if (classes.Count > 1 && member is not null && classes.Where(x => x.Members.Any(m => m.Name == member)).ToList() is [var holding])
        {
            return holding;
        }

        return classes.Count == 1 ? classes[0] : classes.FirstOrDefault(x => $"{x.Namespace}.{x.Name}".EndsWith(name, StringComparison.Ordinal));
    }

    /// <summary>
    /// Every call in the TypeScript code, at any depth: in bodies, top-level code and the values its members are given, and in
    /// the functions and objects those calls are given (a <c>.config([..., ($stateProvider) =&gt; { ... }])</c> block's); and
    /// every value a <c>templateUrl</c> is given, in an object or as a class's field, walked once for both.
    /// </summary>
    public static (List<CallNode> Calls, List<ValueNode> TemplateUrls) Walk(CodeGraph code)
    {
        var calls = new List<CallNode>();
        var templateUrls = new List<ValueNode>();
        var seen = new HashSet<CallNode>(ReferenceEqualityComparer.Instance);
        var values = new HashSet<ValueNode>(ReferenceEqualityComparer.Instance);
        var functions = new HashSet<FunctionNode>(ReferenceEqualityComparer.Instance);
        var stack = new Stack<object>();
        foreach (var type in code.Types.Where(UiCode.IsTypeScript))
        {
            foreach (var member in type.Members)
            {
                if (member.Body is { } body)
                {
                    stack.Push(body);
                }

                if (member.Value is { } value)
                {
                    stack.Push(value);
                    if (member.Name == "templateUrl")
                    {
                        templateUrls.Add(value);
                    }
                }
            }
        }

        foreach (var file in code.Files.Where(x => UiCode.IsTypeScript(x.Path) && x.TopLevel is not null))
        {
            stack.Push(file.TopLevel!);
        }

        while (stack.TryPop(out var next))
        {
            switch (next)
            {
                case FunctionNode function when functions.Add(function):
                    foreach (var call in function.Calls)
                    {
                        stack.Push(call);
                    }

                    foreach (var returned in function.Returns)
                    {
                        stack.Push(returned);
                    }

                    break;
                case CallNode call when seen.Add(call):
                    calls.Add(call);
                    if (call.On is { } on)
                    {
                        stack.Push(on);
                    }

                    foreach (var argument in call.Arguments)
                    {
                        stack.Push(argument);
                    }

                    break;
                case ValueNode value when values.Add(value):
                    if (value.Call is { } made)
                    {
                        stack.Push(made);
                    }

                    if (value.Function is { } given)
                    {
                        stack.Push(given);
                    }

                    foreach (var item in value.Items)
                    {
                        stack.Push(item);
                    }

                    foreach (var member in value.Members)
                    {
                        stack.Push(member.Value);
                        if (member.Member == "templateUrl")
                        {
                            templateUrls.Add(member.Value);
                        }
                    }

                    break;
            }
        }

        return (calls, templateUrls);
    }

    /// <summary>
    /// The templates a template includes, as written: <c>ng-include="'App/Git/Strip.html'"</c>, <c>&lt;ng-include src="'row.html'"&gt;</c>,
    /// and ui-bootstrap's popover and tooltip templates (<c>uib-popover-template="'filters.html'"</c>), each a string the
    /// attribute's expression gives whole.
    /// </summary>
    public static IEnumerable<string> Included(string html) =>
        IncludeSyntax.Matches(html).Select(x => x.Groups["url"].Value.Trim()).Where(x => x.Length > 0);

    private static readonly Regex IncludeSyntax = new(
        @"(?:\b(?:data-)?(?:ng-include|uib-popover-template|uib-tooltip-template|popover-template)|<ng-include\b[^>]*?\bsrc)\s*=\s*(?:""\s*'(?<url>[^'""]+)'\s*""|'\s*""(?<url>[^'""]+)""\s*')",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>The attributes whose expression names a template the element renders (<see cref="Included(string)"/>).</summary>
    private static readonly HashSet<string> Including = ["ngInclude", "uibPopoverTemplate", "uibTooltipTemplate", "popoverTemplate"];

    /// <summary>The templates a template's markup includes (<see cref="Included(string)"/>), read from its parsed markup.</summary>
    public static IEnumerable<string> Included(FileNode template) =>
        UiCode.Markup(template)
            .SelectMany(x => x.Attributes.Where(a => a.Directive is null && (Including.Contains(Normalized(a.Name)) || x.Tag == "ng-include" && a.Name == "src")))
            .Select(x => x.Value?.Trim().Trim('\'', '"').Trim())
            .OfType<string>()
            .Where(x => x.Length > 0 && !x.Contains('{') && !x.Contains('+'));

    /// <summary>
    /// A template's URL as the file it names: relative to the code (<c>./order.html</c>, or after the code's folder,
    /// <c>`${__dirname}/splash.html`</c>), else, as the browser fetches it from the page, any file whose path ends with it,
    /// nearest the code first.
    /// </summary>
    public static string? TemplateFile(IEnumerable<string> files, string from, string url)
    {
        var written = url.Split('?', '#')[0].Trim().Replace('\\', '/');
        var candidates = files as IReadOnlyCollection<string> ?? files.ToList();
        // A path computed only in its start (`${__dirname}/splash.html`) is from the code's folder; one computed in its middle
        // names no one file.
        if (written.LastIndexOf(UiCode.Hole) is >= 0 and var hole)
        {
            written = written[(hole + 1)..].TrimStart('/');
            if (hole > 0 || written.Length == 0)
            {
                return null;
            }

            written = "./" + written;
        }

        if (written.StartsWith("./", StringComparison.Ordinal) || written.StartsWith("../", StringComparison.Ordinal))
        {
            var relative = UiCode.Resolve(from, written);
            if (candidates.Contains(relative))
            {
                return relative;
            }
        }

        var path = UiCode.Normalized(written);
        return candidates.Where(x => UiCode.Names(x, path))
            .OrderByDescending(x => Shared(x, from))
            .ThenBy(x => x.Length)
            .FirstOrDefault();

        static int Shared(string a, string b)
        {
            var i = 0;
            while (i < a.Length && i < b.Length && a[i] == b[i])
            {
                i++;
            }

            return i;
        }
    }

    /// <summary>A template's attribute or tag name as AngularJS normalizes it to a directive's: <c>data-order-line</c>, <c>x-order_line</c> and <c>order:line</c> are <c>orderLine</c>.</summary>
    public static string Normalized(string name)
    {
        var bare = Regex.Replace(name, "^(x|data)[:_-]", "", RegexOptions.IgnoreCase);
        return Regex.Replace(bare.ToLowerInvariant(), "[:_-]+(.)", m => m.Groups[1].Value.ToUpperInvariant());
    }

    /// <summary>The markup the code renders: its template file's, which joined its files (<see cref="AngularJsComponents"/>), or its inline template's.</summary>
    public static IReadOnlyList<MarkupNode> Markup(CodeGraph code, TypeNode type) => code.MarkupOf(type).ToList();

    /// <summary>
    /// The code a link from an AngularJS component or page reads: a registration's definition and the functions it gives (its
    /// factory, <c>link</c>, <c>controller</c>) and its controller class's members, as a file may register several; a page's or
    /// dialog's file, as any TypeScript code's is read (the view model a state's <c>resolve</c> makes is often beside it).
    /// </summary>
    public static IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> Units(CodeGraph code, TypeNode type)
    {
        var site = AngularJsSite.Of(code);
        var units = new List<(TypeNode Type, MemberNode? Member, FunctionNode Unit)>();
        if (site.RegistrationOf(type) is { } registration)
        {
            units.Add((type, null, Registered(code, registration)));
            // A factory or controller function the registration names (.directive('orderLine', orderLineDirective)) is its code too.
            foreach (var named in new[] { registration.Given }.Concat(registration.Given.Items).Select(x => x.Field?.Member.Body).OfType<FunctionNode>())
            {
                units.Add((type, null, named));
            }

            if (registration.Controller is { } controller)
            {
                units.AddRange(UiCode.MemberUnits(controller));
            }

            // The file's own functions and classes, the helpers and view models its directives share; not another registration's code.
            foreach (var declared in code.Types.Where(x => x.Files.Contains(registration.File) && x != registration.Controller && !IsRegistered(x)))
            {
                units.AddRange(UiCode.MemberUnits(declared));
            }

            return units;
        }

        if (UiCode.FileOf(code, type.At.File) is { } file)
        {
            units.AddRange(UiCode.Units(code, file));
        }

        return units;
    }

    /// <summary>
    /// A registration's own code: what the unit it is written in (its file's top-level code, or a member's body) does within the
    /// registration, its functions' included (the instances its <c>link</c> creates too), so a file registering several
    /// directives gives each only its own; else the calls it makes.
    /// </summary>
    private static FunctionNode Registered(CodeGraph code, AngularJsRegistration registration)
    {
        var at = registration.Call.At;
        var units = code.Types.Where(x => x.Files.Contains(registration.File)).SelectMany(x => x.Members).Select(x => x.Body)
            .Prepend(UiCode.FileOf(code, registration.File)?.TopLevel)
            .OfType<FunctionNode>();
        if (units.FirstOrDefault(x => x.Calls.Contains(registration.Call)) is { } unit)
        {
            return new FunctionNode
            {
                Calls = unit.Calls.Where(x => at.Contains(x.At)).ToList(),
                Creations = unit.Creations.Where(x => at.Contains(x.At)).ToList(),
                Reads = unit.Reads.Where(x => at.Contains(x.At)).ToList(),
                Assignments = unit.Assignments.Where(x => at.Contains(x.At)).ToList(),
                Text = registration.Given.Text,
                At = at
            };
        }

        return new FunctionNode { Calls = CallsIn(registration.Given).ToList(), Text = registration.Given.Text, At = at };
    }

    /// <summary>Every call a value makes, at any depth: its own, its functions' and those of what they return, its members' and items'.</summary>
    private static IEnumerable<CallNode> CallsIn(ValueNode value)
    {
        var seen = new HashSet<CallNode>(ReferenceEqualityComparer.Instance);
        var values = new HashSet<ValueNode>(ReferenceEqualityComparer.Instance);
        var stack = new Stack<ValueNode>([value]);
        while (stack.TryPop(out var next))
        {
            if (!values.Add(next))
            {
                continue;
            }

            foreach (var call in (next.Call is { } own ? [own] : Array.Empty<CallNode>()).Concat(next.Function?.Calls ?? []))
            {
                if (seen.Add(call))
                {
                    yield return call;
                }

                foreach (var argument in call.Arguments)
                {
                    stack.Push(argument);
                }
            }

            foreach (var inner in (next.Function?.Returns ?? []).Concat(next.Items).Concat(next.Members.Select(x => x.Value)))
            {
                stack.Push(inner);
            }
        }
    }
}

/// <summary>
/// AngularJS's template syntax: an element or attribute a registered component's name matches, normalized as AngularJS does
/// (<c>&lt;order-line&gt;</c>, <c>&lt;tr order-row&gt;</c>), is that component; a behaviour an attribute applies isn't a
/// component (<see cref="AngularJsRegistration.IsComponent"/>). An attribute's value interpolates <c>{{ }}</c>. Its
/// directives (<c>ng-click</c>, <c>ui-sref</c>) are plain attributes AngularJS reads by name.
/// </summary>
internal sealed class AngularJsDialect(AngularJsSite site) : VueTemplate.MarkupDialect
{
    private readonly Dictionary<string, AngularJsRegistration> _elements =
        site.Registrations.Where(x => x is { Element: true, IsComponent: true }).GroupBy(x => x.Name).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);

    private readonly Dictionary<string, AngularJsRegistration> _attributes =
        site.Registrations.Where(x => x is { Attribute: true, IsComponent: true }).GroupBy(x => x.Name).ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);

    public override bool Interpolates => true;

    // AngularJS puts an inline template in $templateCache under its id, for an ng-include or a directive's templateUrl to render.
    public override bool HoldsMarkup(string tag, string? type) => tag == "script" && string.Equals(type?.Trim(), "text/ng-template", StringComparison.OrdinalIgnoreCase);

    public override TypeRefNode? ComponentOf(MarkupNode element)
    {
        var registration = _elements.GetValueOrDefault(AngularJsCode.Normalized(element.Tag))
                           ?? element.Attributes.Select(x => _attributes.GetValueOrDefault(AngularJsCode.Normalized(x.Name))).FirstOrDefault(x => x is not null);
        return registration is null ? null : new TypeRefNode { Text = element.Tag, Name = registration.Name, QualifiedName = registration.Name, Language = TypeScriptLanguage.LanguageName };
    }

    public override (string? Directive, string? Argument, List<string> Modifiers) Split(string name) => (null, null, []);
}

/// <summary>
/// AngularJS templates: an <c>.html</c> file is AngularJS's when a registration's, state's, route's or dialog's
/// <c>templateUrl</c> names it (code-reader.md, Claimed files). Each is read as markup in AngularJS's dialect; the code reader
/// joins it to the code that renders it (<see cref="AngularJsComponents"/>).
/// </summary>
internal sealed class AngularJsTemplates : IClaimingLanguage
{
    private static readonly Regex Syntax = new(@"\b(ng-[a-z]+|ui-sref|ui-view|data-ng-[a-z]+)\s*=?|\{\{", RegexOptions.Compiled);

    public string Name => "angularjs";

    public string Title => "AngularJS";

    public bool Reads(string path) => false;

    public bool MayClaim(string path) => path.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".htm", StringComparison.OrdinalIgnoreCase);

    public bool WrittenIn(string text) => Syntax.IsMatch(text);

    /// <summary>
    /// The files the code's <c>templateUrl</c>s name, wherever it writes one (<see cref="AngularJsSite.TemplateUrls"/>), and
    /// those their templates' <c>ng-include</c>s name in turn.
    /// </summary>
    public IEnumerable<FileClaim> Claim(string root, IReadOnlyList<string> files, CodeGraph graph)
    {
        if (files.Count == 0)
        {
            yield break;
        }

        var site = AngularJsSite.Of(graph);
        var offered = files.ToHashSet(StringComparer.Ordinal);
        var claimed = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        foreach (var (url, from, at, _) in site.TemplateUrls)
        {
            if (AngularJsCode.TemplateFile(offered, from, url) is { } template && claimed.Add(template))
            {
                queue.Enqueue(template);
                yield return new FileClaim(template, ClaimEvidence.Named, $"the templateUrl at {at.File}:{at.Line}");
            }
        }

        // An inline template's includes (template: "<div ng-include=\"'panels.html'\"></div>").
        foreach (var (text, from, at) in AngularJsComponents.InlineTemplates(site))
        {
            foreach (var url in AngularJsCode.Included(text))
            {
                if (AngularJsCode.TemplateFile(offered, from, url) is { } template && claimed.Add(template))
                {
                    queue.Enqueue(template);
                    yield return new FileClaim(template, ClaimEvidence.Named, $"the ng-include in the template at {at.File}:{at.Line}");
                }
            }
        }

        while (queue.TryDequeue(out var including))
        {
            string text;
            try
            {
                text = File.ReadAllText(Path.Combine(root, including));
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var url in AngularJsCode.Included(text))
            {
                if (AngularJsCode.TemplateFile(offered, including, url) is { } template && claimed.Add(template))
                {
                    queue.Enqueue(template);
                    yield return new FileClaim(template, ClaimEvidence.Named, $"the ng-include in {including}");
                }
            }
        }
    }

    public void Read(string root, IReadOnlyList<string> files, CodeGraph graph, CancellationToken cancellationToken)
    {
        var dialect = new AngularJsDialect(AngularJsSite.Of(graph));
        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = File.ReadAllText(Path.Combine(root, file));
            graph.Files.Add(new FileNode { Path = file, Language = Name, Markup = VueTemplate.ReadDocument(file, text, dialect) });
        }
    }
}

/// <summary>
/// Each component and directive an AngularJS module registers, as a component of the registered name in the file it is
/// registered in, its bindings its members (a <c>&amp;</c> binding an event, the rest properties), and its registration an
/// attribute (<see cref="AngularJsCode.IsRegistered"/>). The template a registration's, state's or dialog's <c>templateUrl</c>
/// names joins the files of the code that renders it, as a view joins its code-behind, and an inline <c>template</c> is read
/// where it is written, so every reader of that code's markup reads it with <see cref="CodeGraph.MarkupOf"/>.
/// </summary>
internal sealed class AngularJsComponents : ICodeReader
{
    public void Read(CodeGraph graph)
    {
        if (!graph.Files.Any(x => UiCode.IsTypeScript(x.Path)))
        {
            return;
        }

        var site = AngularJsSite.Of(graph);
        if (site.Registrations.Count == 0 && site.States.Count == 0 && site.Opened.Count == 0 && site.TemplateUrls.Count == 0 && site.InlineServices.Count == 0)
        {
            return;
        }

        var read = graph.Files.Where(x => x.Language == "angularjs").ToDictionary(x => x.Path, StringComparer.Ordinal);
        var templates = read.Keys.ToHashSet(StringComparer.Ordinal);
        var dialect = new AngularJsDialect(site);
        void Join(TypeNode type, string? url, string from) => AngularJsComponents.Join(type, url, from, templates, read);
        var created = new List<TypeNode>();
        foreach (var registration in site.Registrations.Where(x => x.Type is null))
        {
            // A behaviour is its definition object, as the code declares it: the designer's Behaviour is a class, module or object.
            var type = new TypeNode { Name = registration.Name, Namespace = "", Kind = registration.IsComponent ? "component" : "object", At = registration.Call.At };
            type.Files.Add(registration.File);
            type.Attributes.Add(new AttributeNode
            {
                Name = registration.Kind == "component" ? AngularJsCode.RegisteredComponent : AngularJsCode.RegisteredDirective,
                Arguments = [registration.Name],
                At = registration.Call.At
            });
            foreach (var binding in registration.Bindings)
            {
                type.Members.Add(new MemberNode
                {
                    Name = binding.Name,
                    Kind = binding.Mode == "&" ? "event" : "property",
                    // An @ binding is the attribute's text.
                    Type = binding.Mode == "@" ? new TypeRefNode { Text = "string", Name = "string", QualifiedName = "string", Language = TypeScriptLanguage.LanguageName } : null,
                    At = binding.At
                });
            }

            Join(type, registration.TemplateUrl, registration.File);
            if (registration.TemplateUrl is null && registration.Template is var (text, at))
            {
                type.Markup.AddRange(VueTemplate.ReadDocument(registration.File, text, dialect, at.Line, (at.Column ?? 0) + 1));
                foreach (var included in AngularJsCode.Included(text))
                {
                    Join(type, included, registration.File);
                }
            }

            // A directive written as a class (() => new OrderLineDirective()) is that class's code: the model states it as the directive.
            if (AngularJsCode.DefinitionClass(graph, registration.Given) is { } definition)
            {
                graph.StatedByOwner.TryAdd(definition, $"it is the definition of the directive `{registration.Name}` registers");
                // Its definition's fields (scope, template, controller and the rest) configure the directive for AngularJS, which the
                // Component states through its bindings, template and Uses: never members of the class, where a model also describes it.
                foreach (var member in definition.Members.Where(x => !x.IsStatic && AngularJsCode.IsDefinitionOption(x.Name)))
                {
                    graph.Unmodellable.TryAdd(member, $"AngularJS reads it: the directive `{registration.Name}`'s definition, which its Component states through its bindings and template");
                }
            }

            registration.Type = type;
            created.Add(type);
        }

        // A service, factory, provider or filter registered with a function, inline or named, declares the element its name is, as
        // one registered with a class does: .service('ElectronIpcRenderer', () => ...) is ElectronIpcRenderer, an object whose
        // members are what an inline function returns (a factory's object literal); .filter('codeBreaks', codeBreaks) is codeBreaks.
        foreach (var (name, call, file, given) in site.InlineServices.Where(x => !site.Services.ContainsKey(x.Name)))
        {
            var type = new TypeNode { Name = name, Namespace = "", Kind = "object", At = call.At };
            type.Files.Add(file);
            foreach (var returned in AngularJsCode.InlineFunction(given)?.Returns ?? [])
            {
                foreach (var member in returned.Members.Where(x => type.Members.All(m => m.Name != x.Member)))
                {
                    type.Members.Add(new MemberNode
                    {
                        Name = member.Member,
                        Kind = member.Value.Function is not null ? "method" : "property",
                        Access = "public",
                        Value = member.Value.Function is null ? member.Value : null,
                        At = member.Value.At
                    });
                }
            }

            site.Services[name] = type;
            created.Add(type);
        }

        site.JoinDialogs();
        foreach (var state in site.States.Where(x => x.Page is not null))
        {
            Join(state.Page!, state.TemplateUrl, state.From);
            if (state.TemplateUrl is null && state.Template is var (text, at))
            {
                state.Page!.Markup.AddRange(VueTemplate.ReadDocument(state.From, text, dialect, at.Line, (at.Column ?? 0) + 1));
                foreach (var included in AngularJsCode.Included(text))
                {
                    Join(state.Page!, included, state.From);
                }
            }
        }

        foreach (var (dialog, (url, from)) in site.DialogTemplates)
        {
            Join(dialog, url, from);
        }

        // A template no component, page or dialog renders is the code's that names it: a popover's definition, a house
        // dialog service's, a helper's caller.
        var owned = created.Concat(site.States.Select(x => x.Page)).Concat(site.Opened.Keys).OfType<TypeNode>()
            .SelectMany(x => x.Files).Where(templates.Contains).ToHashSet(StringComparer.Ordinal);
        foreach (var (url, from, _, holder) in site.TemplateUrls)
        {
            if (holder is not null && AngularJsCode.TemplateFile(templates, from, url) is { } template && !owned.Contains(template))
            {
                Join(holder, url, from);
            }
        }

        // Added last, so the graph's lookups are built again with the files the code joined.
        graph.Types.AddRange(created);
    }

    /// <summary>Each inline template a registration or state writes, the file it is written in, and where.</summary>
    internal static IEnumerable<(string Text, string From, Span At)> InlineTemplates(AngularJsSite site) =>
        site.Registrations.Where(x => x is { TemplateUrl: null, Template: not null }).Select(x => (x.Template!.Value.Text, x.File, x.Template.Value.At))
            .Concat(site.States.Where(x => x is { TemplateUrl: null, Template: not null }).Select(x => (x.Template!.Value.Text, x.From, x.Template.Value.At)));

    /// <summary>The template a URL names joins the code's files, and the templates it includes (<c>ng-include</c>) with it, at any depth.</summary>
    private static void Join(TypeNode type, string? url, string from, IReadOnlySet<string> templates, IReadOnlyDictionary<string, FileNode> read)
    {
        if (url is null || AngularJsCode.TemplateFile(templates, from, url) is not { } first)
        {
            return;
        }

        var queue = new Queue<string>([first]);
        while (queue.TryDequeue(out var template))
        {
            if (type.Files.Contains(template))
            {
                continue;
            }

            type.Files.Add(template);
            foreach (var included in read.TryGetValue(template, out var file) ? AngularJsCode.Included(file) : [])
            {
                if (AngularJsCode.TemplateFile(templates, template, included) is { } next)
                {
                    queue.Enqueue(next);
                }
            }
        }
    }
}

/// <summary>
/// What a page's or dialog's members are to the designer, so <c>unmodelled.member</c> asks only for those it can state: the
/// <c>$inject</c> list AngularJS's injector reads and a static definition a router reads (<c>static state = () =&gt; ({ ... })</c>)
/// are AngularJS's; a field the injector gives is its <c>Uses</c> of that service; and any other property or field is the
/// page's own state, as the designer states a Page's Properties only for its route and query values.
/// </summary>
internal sealed class AngularJsMembers : ICodeReader
{
    public void Read(CodeGraph graph)
    {
        if (!graph.Files.Any(x => UiCode.IsTypeScript(x.Path)))
        {
            return;
        }

        var site = AngularJsSite.Of(graph);
        foreach (var type in site.States.Select(x => x.Page).Concat(site.Opened.Keys).OfType<TypeNode>().Where(x => !AngularJsCode.IsRegistered(x)).Distinct())
        {
            var injected = type.Members.FirstOrDefault(x => x.Kind == "constructor")?.Parameters.Select(x => x.Name).ToHashSet(StringComparer.Ordinal) ?? [];
            foreach (var member in type.Members.Where(x => x.Kind is "property" or "field"))
            {
                if (member.IsStatic && (member.Name == "$inject" || member.Value?.Function is not null || member.Value?.Members.Count > 0))
                {
                    graph.Unmodellable[member] = "AngularJS reads it: the injector's $inject list, or a definition a router or dialog service is given";
                }
                else if (injected.Contains(member.Name))
                {
                    graph.StatedByLink[member] = "Uses";
                }
                else if (!member.IsStatic && !graph.StatedByLink.ContainsKey(member))
                {
                    graph.Unmodellable[member] = "it is the page's own state, not a route or query value the router gives";
                }
            }
        }
    }
}

/// <summary>
/// What AngularJS code is (a page a router shows, a layout hosting a <c>ui-view</c> or <c>ng-view</c>, a dialog a dialog service
/// opens, a component a module registers), a page's routes, and its security as far as AngularJS states it.
/// </summary>
internal sealed class AngularJsKinds : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["component.kind", "page.route", "page.title", "security", "security.roles", "security.policy"];

    private const string Unsecured = "AngularJS has no standard way to say what secures a page; a house reader names it (AngularJsSite gives each state's definition).";

    public ClaimReading? Read(ClaimContext context)
    {
        var type = context.Type ?? context.TypeOf(context.Element);
        var code = context.Code;
        if (type is null || !UiCode.IsTypeScript(type) || !AngularJsSite.Of(code).Owns(type))
        {
            return null;
        }

        var site = AngularJsSite.Of(code);
        var states = site.StatesOf(type);
        var pages = states.Where(x => x.Path is not null).ToList();
        switch (context.Kind)
        {
            case "component.kind":
            {
                var outlet = AngularJsCode.Markup(code, type).FirstOrDefault(Hosts);
                if (site.Opened.TryGetValue(type, out var opened))
                {
                    return ClaimReading.Compared("Dialog", opened[0].At, context.Expected == "Dialog");
                }

                // A dialog a house service opens says so nowhere in AngularJS's own code, as a state shown as one doesn't.
                if (context.Expected == "Dialog")
                {
                    return ClaimReading.CantVerify("noRule",
                        "AngularJS's own code doesn't say whether a state or component is a dialog: only one a dialog service opens ($uibModal, $mdDialog) is read as one.",
                        states.FirstOrDefault()?.At ?? type.At);
                }

                // A state other states sit under shows theirs in its ui-view: a layout, as a route with child routes is.
                if (states.Count > 0)
                {
                    return outlet is not null && states.Any(x => x.Parent || x.Abstract)
                        ? ClaimReading.Compared("Layout", outlet.At, context.Expected == "Layout")
                        : ClaimReading.Compared("Page", states[0].At, context.Expected == "Page");
                }

                return outlet is not null
                    ? ClaimReading.Compared("Layout", outlet.At, context.Expected == "Layout")
                    : ClaimReading.Absent(type.At, "Component");
            }
            case "page.route":
                return pages.Count == 0
                    ? ClaimReading.Absent(states.FirstOrDefault()?.At ?? type.At)
                    : ClaimReading.Stated(string.Join(", ", pages.Select(x => UiCode.ModelRoute(x.Path!)).Distinct().Order(StringComparer.Ordinal)), pages[0].At)
                        .Through(pages.SelectMany(x => x.Parents).Distinct().ToList());
            case "page.title":
                return ClaimReading.CantVerify("noRule", "AngularJS's routers have no standard page title; a house reader names where the code sets it.", states.FirstOrDefault()?.At ?? type.At);
            case "security":
                // Code nothing secures states None by saying nothing; what secures a page is the house's to say.
                return context.Expected == "None"
                    ? ClaimReading.Absent(states.FirstOrDefault()?.At ?? type.At, "None")
                    : ClaimReading.CantVerify("noRule", Unsecured, states.FirstOrDefault()?.At ?? type.At);
            default:
                return ClaimReading.CantVerify("noRule", Unsecured, states.FirstOrDefault()?.At ?? type.At);
        }
    }

    /// <summary>A placement point a router shows a page in: ui-router's <c>ui-view</c> (an element or attribute), ngRoute's <c>ng-view</c>.</summary>
    internal static bool Hosts(MarkupNode node) =>
        node.Tag is "ui-view" or "ng-view" || node.Attributes.Any(x => x.Directive is null && AngularJsCode.Normalized(x.Name) is "uiView" or "ngView");
}

/// <summary>
/// What an AngularJS component's or page's Property is: <c>[Bindable]</c> when a two-way <c>=</c> binding; a route parameter
/// when its state's or route's URL declares it (<c>/orders/:id</c>, <c>/orders/{id:int}</c>); a query parameter when its URL's
/// query does (<c>/orders?tab</c>). A page's Property its router gives without a member of its own is where its URL declares it,
/// and its type is the <c>string</c> the router gives (<see cref="UiCode.RouterGivenType"/>).
/// </summary>
internal sealed class AngularJsInputs : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["member.exists", "member.type", "member.nullable", "property.query", "property.route", "property.bindable"];

    public ClaimReading? Read(ClaimContext context)
    {
        var owner = context.Type ?? (context.Element.ParentElement is { } parent ? context.TypeOf(parent) : null);
        var code = context.Code;
        if (owner is null || !UiCode.IsTypeScript(owner) || !AngularJsSite.Of(code).Owns(owner))
        {
            return null;
        }

        var site = AngularJsSite.Of(code);
        var words = UiCode.Words(context.Element.Name);
        // An Event Emitter is an & binding, the event a parent binds a handler to: Selected or OnSelected is onSelected.
        var emitter = UiCode.Bound(context, "Event") is not null;
        var member = context.Member ?? (emitter
            ? owner.Members.Where(x => x.Kind == "event" && (UiCode.Words(x.Name) == words || UiCode.Words(x.Name) == "on" + words)).OrderByDescending(x => UiCode.Words(x.Name) == words).FirstOrDefault()
            : owner.Members.FirstOrDefault(x => x.Kind is "property" or "field" or "event" && UiCode.Words(x.Name) == words));
        if (emitter)
        {
            return context.Kind == "member.exists" && context.Member is null && member is not null ? ClaimReading.Found(member) : null;
        }

        var name = member?.Name ?? context.Element.Name;
        var states = site.StatesOf(owner);
        var route = states.FirstOrDefault(x => x.Path is { } path && AngularJsSite.Parameters(path).Any(p => UiCode.Words(p) == words));
        var query = states.FirstOrDefault(x => x.Query.Any(q => UiCode.Words(q) == words));
        var given = route ?? query;
        switch (context.Kind)
        {
            case "member.exists":
                // A member of the Property's name is the engine's own rule to find; what it can't is a value only the router gives.
                return member is null && UiCode.Bound(context, "Property") is not null && given is not null ? ClaimReading.Found(given, given.At) : null;
            case "member.type":
                return member is null && given is not null ? UiCode.RouterGivenType(context, owner.Name, given.At) : null;
            case "member.nullable":
                return member is null && given is not null
                    ? UiCode.RouterGivenNullable(context, owner.Name, given.At, route is null, states.Where(x => x.Path is not null).Select(x => x.Path!).ToList())
                    : null;
            case "property.bindable":
            {
                var binding = site.RegistrationOf(owner)?.Bindings.FirstOrDefault(x => x.Name == name);
                return binding is { Mode: "=" }
                    ? ClaimReading.Compared("true", binding.At, context.Expected == "true")
                    : ClaimReading.Absent(binding?.At ?? member?.At ?? owner.At, "false");
            }
            case "property.route":
                return route is not null ? ClaimReading.Compared("true", route.At, context.Expected == "true") : ClaimReading.Absent(member?.At ?? owner.At, "false");
            default:
                return query is not null && route is null ? ClaimReading.Compared("true", query.At, context.Expected == "true") : ClaimReading.Absent(member?.At ?? owner.At, "false");
        }
    }
}

/// <summary>
/// An AngularJS component's or page's placement points (<see cref="MarkupRegions"/>): its template's <c>ng-transclude</c>,
/// named by its slot (<c>&lt;div ng-transclude="footer"&gt;</c>), and its <c>ui-view</c>, named by its value
/// (<c>&lt;div ui-view="sidebar"&gt;</c>). A bare <c>ng-transclude</c>, <c>ui-view</c> or <c>ng-view</c> is the one the template doesn't name.
/// </summary>
internal sealed class AngularJsRegions : MarkupRegions
{
    protected override string Written => "<div ng-transclude=\"{0}\"></div>";

    protected override bool Answers(TypeNode type) => AngularJsCode.IsRegistered(type);

    protected override bool Answers(CodeGraph code, TypeNode type) => UiCode.IsTypeScript(type) && AngularJsSite.Of(code).Owns(type);

    protected override IReadOnlyList<Outlet> Outlets(CodeGraph code, TypeNode type)
    {
        var outlets = new List<Outlet>();
        foreach (var node in AngularJsCode.Markup(code, type))
        {
            var transclude = node.Tag == "ng-transclude" ? node : null;
            var named = node.Attributes.FirstOrDefault(x => x.Directive is null && AngularJsCode.Normalized(x.Name) is "ngTransclude" or "uiView");
            if (transclude is not null)
            {
                var slot = node.Attributes.FirstOrDefault(x => x is { Directive: null } && AngularJsCode.Normalized(x.Name) == "ngTranscludeSlot")?.Value;
                outlets.Add(new Outlet(string.IsNullOrWhiteSpace(slot) ? null : slot, node.At));
            }
            else if (named is not null || node.Tag is "ui-view" or "ng-view" || node.Attributes.Any(x => AngularJsCode.Normalized(x.Name) == "ngView"))
            {
                var value = named?.Value ?? node.Attributes.FirstOrDefault(x => x is { Directive: null, Name: "name" })?.Value;
                outlets.Add(new Outlet(string.IsNullOrWhiteSpace(value) ? null : value.Contains("{{") ? UiCode.Hole.ToString() : value, node.At));
            }
        }

        return outlets;
    }
}

/// <summary>
/// A Show Dialog from AngularJS code: a call of ui-bootstrap's <c>$uibModal.open</c> or Angular Material's
/// <c>$mdDialog.show</c> naming the dialog's controller or component, in the source's own code or the code's own functions it
/// calls.
/// </summary>
internal sealed class AngularJsDialogs : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["intent.opens"];

    public ClaimReading? Read(ClaimContext context)
    {
        if (context.Element is not IAssociationEnd end || context.Owner(end) is not { } source || end.TypeReference.Target() is not IElement target
            || UiCode.CodeOf(context, source) is not { } located || !UiCode.IsTypeScript(located.Type) || context.TypeOf(target) is not { } dialog)
        {
            return null;
        }

        var site = AngularJsSite.Of(context.Code);
        if (!site.Opened.TryGetValue(dialog, out var opened))
        {
            return null;
        }

        var units = site.Owns(located.Type) ? AngularJsCode.Units(context.Code, located.Type) : UiCode.MemberUnits(located.Type).ToList();
        var own = units.SelectMany(x => x.Unit.Calls).ToHashSet(ReferenceEqualityComparer.Instance);
        // Every place the source opens it is the Show Dialog's: two methods opening it are both stated by it.
        return opened.Where(x => own.Contains(x)).ToList() is [var call, .. var others]
            ? ClaimReading.Found(call, call.At).Through(others.Select(x => x.At).Where(x => x != call.At).Distinct())
            : null;
    }
}

/// <summary>
/// What AngularJS code uses, navigates to and calls: a registered component's tag or attribute in its template, a
/// <c>ui-sref</c> naming a state, an <c>href</c> or <c>ng-href</c> to a route (<c>#!/orders</c>), ui-router's
/// <c>$state.go</c> and <c>$state.transitionTo</c>, <c>$location.path</c> and <c>$location.url</c>, and what its code calls
/// (<see cref="ScriptLinks"/>).
/// </summary>
internal sealed class AngularJsLinks : ScriptLinks
{
    private static readonly Regex StateReference = new(@"^\s*([\w.^$-]+)\s*(?:\(|$)", RegexOptions.Compiled);

    protected override bool Answers(TypeNode type) => AngularJsCode.IsRegistered(type);

    /// <summary>
    /// A component, page or dialog, and a service, factory, filter or controller a module registers: code AngularJS injects into.
    /// So is a class that names what the injector gives it (<c>static $inject</c>), and the class a directive's definition is.
    /// </summary>
    protected override bool Answers(CodeGraph code, TypeNode type) =>
        AngularJsSite.Of(code) is var site && (site.Owns(type) || site.Services.ContainsValue(type) || site.Controllers.ContainsValue(type)
                                               || type.Members.Any(x => x is { Name: "$inject", IsStatic: true }) || DefinedDirective(code, type) is not null);

    /// <summary>
    /// AngularJS's dependency injection, which gives the code a service by name: a constructor parameter (kept as a member
    /// or not) typed by it or named as it is registered, a <c>static $inject</c> list naming it, what a state's <c>resolve</c>
    /// and inline <c>controller</c> take, and what a registration's factory takes.
    /// </summary>
    protected override (object Value, Span At)? Injected(CodeGraph code, TypeNode type, TypeNode used)
    {
        var site = AngularJsSite.Of(code);
        var names = site.NamesOf(used);
        var registration = site.RegistrationOf(type);
        foreach (var source in new[] { type, registration?.Controller }.OfType<TypeNode>().Distinct())
        {
            foreach (var parameter in source.Members.Where(x => x.Kind == "constructor").SelectMany(x => x.Parameters))
            {
                if (names.Contains(parameter.Name) || parameter.Type is { } typed && Mentions(code, source, typed, used))
                {
                    return (parameter, parameter.At);
                }
            }

            if (source.Members.FirstOrDefault(x => x is { Name: "$inject", IsStatic: true })?.Value is { } inject
                && inject.Items.FirstOrDefault(x => x.Literal is { Kind: "string", Value: { } name } && names.Contains(name)) is { } listed)
            {
                return (listed, listed.At);
            }
        }

        if (registration is not null && AngularJsCode.Injected(registration.Given).FirstOrDefault(x => names.Contains(x.Name)) is { Name: not null } factory)
        {
            return (registration.Given, factory.At);
        }

        return site.StatesOf(type).SelectMany(x => x.Injects).FirstOrDefault(x => names.Contains(x.Name)) is { Name: not null } resolved
            ? (resolved.Name, resolved.At)
            : null;
    }

    protected override IReadOnlyList<(TypeNode Type, MemberNode? Member, FunctionNode Unit)> Units(CodeGraph code, FileNode file, TypeNode type) => AngularJsCode.Units(code, type);

    /// <summary>
    /// The markup the type renders: its own, or, for the class a directive's definition is (<c>() =&gt; new ComposerDirective()</c>),
    /// which the model may state as the element, the template its directive renders (the class's <c>templateUrl</c>).
    /// </summary>
    protected override IReadOnlyList<MarkupNode> Markup(CodeGraph code, FileNode file, TypeNode type)
    {
        var own = AngularJsCode.Markup(code, type);
        return own.Count == 0 && DefinedDirective(code, type) is { } directive ? AngularJsCode.Markup(code, directive) : own;
    }

    /// <summary>The directive whose definition the class is, as AngularJS reads it; null for any other class.</summary>
    private static TypeNode? DefinedDirective(CodeGraph code, TypeNode type) =>
        type.Kind == "class" ? AngularJsSite.Of(code).Registrations.FirstOrDefault(x => x.Type is not null && x.Type != type && AngularJsCode.DefinitionClass(code, x.Given) == type)?.Type : null;

    protected override Span Start(FileNode file, TypeNode type) => type.At;

    protected override bool Tagged(MarkupNode tag, string name) => tag.Component?.Name == name || AngularJsCode.Normalized(tag.Tag) == UiCode.Camel(name);

    /// <summary>
    /// A behaviour a module registers is used where the markup applies it: an attribute of its name (<c>&lt;div team-board-area&gt;</c>),
    /// or a tag. So is the class that defines it or is its controller, which the model may state as the behaviour
    /// (<c>.directive('ngCommand', () =&gt; new NgCommandDirective())</c>).
    /// </summary>
    protected override MarkupNode? Applied(CodeGraph code, IReadOnlyList<MarkupNode> markup, TypeNode used)
    {
        var name = AngularJsCode.IsRegistered(used)
            ? used.Name
            : AngularJsSite.Of(code).Registrations.FirstOrDefault(x => x.Controller == used || AngularJsCode.DefinitionClass(code, x.Given) == used)?.Name;
        return name is null
            ? null
            : markup.FirstOrDefault(x => AngularJsCode.Normalized(x.Tag) == name || x.Attributes.Any(a => a.Directive is null && AngularJsCode.Normalized(a.Name) == name));
    }

    protected override string Resolve(CodeGraph code, TypeNode type, string path) =>
        path.StartsWith("#!", StringComparison.Ordinal) ? path[2..] : path.StartsWith('#') ? path[1..] : path;

    protected override IEnumerable<(string? Path, Span At)> MarkupLinks(CodeGraph code, TypeNode type, IReadOnlyList<MarkupNode> markup)
    {
        foreach (var attribute in markup.SelectMany(x => x.Attributes).Where(x => x.Directive is null))
        {
            var name = AngularJsCode.Normalized(attribute.Name);
            if (name is "href" or "ngHref" && attribute.Value is { } value && (value.StartsWith('#') || value.StartsWith('/')))
            {
                // An interpolated part ({{ order.id }}) stands for a parameter.
                yield return (Regex.Replace(value, @"\{\{.*?\}\}", UiCode.Hole.ToString()), attribute.At);
            }
        }
    }

    protected override IEnumerable<(string Name, Span At)> MarkupRouteNames(IReadOnlyList<MarkupNode> markup)
    {
        foreach (var attribute in markup.SelectMany(x => x.Attributes).Where(x => x.Directive is null && AngularJsCode.Normalized(x.Name) == "uiSref"))
        {
            if (attribute.Value is { } value && StateReference.Match(value) is { Success: true } match)
            {
                yield return (match.Groups[1].Value, attribute.At);
            }
        }
    }

    protected override IEnumerable<string> NamedRoute(CodeGraph code, string name) =>
        AngularJsSite.Of(code).States.Where(x => x.Name == name && x.Path is not null).Select(x => UiCode.ModelRoute(x.Path!)).Distinct();

    protected override ValueNode? NamedNavigation(CallNode call) =>
        call is { Name: "go" or "transitionTo" } && AngularJsCode.On(call, "$state", "IStateService", "StateService") ? call.Arguments[0] : null;

    protected override bool PathNavigation(CallNode call) =>
        call is { Name: "path" or "url" } && AngularJsCode.On(call, "$location", "ILocationService");
}
