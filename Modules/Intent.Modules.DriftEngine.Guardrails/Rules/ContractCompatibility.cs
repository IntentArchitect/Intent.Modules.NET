#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Contract Compatibility (guardrails plan, decisions 8 and 25 to 27): a rule element on a folder or project whose HTTP
    /// endpoints and messages change only additively since the base. It covers the Services designer's endpoints and messages
    /// whose code is under its folder: the code their claims read, or, for one gone from the model, the code it had there at
    /// the base. They are compared as modelled, the model at the merge-base with the model now. The claims hold each stack's
    /// code to the model, so a break made in the code alone is drift already, and this covers every HTTP stack the engine reads.
    /// <list type="bullet">
    /// <item>An endpoint the base had (its verb, route and each API version) is still there, unless its version was
    /// deprecated at the base (Version Settings' Is Deprecated). Its route is compared without parameter names or
    /// constraints.</item>
    /// <item>A request may gain optional fields and a required field may become optional; it may not lose a field, change a
    /// field's type, where it is sent (route, query, header, body) or its name on the wire, or gain a required field.</item>
    /// <item>A response may gain any field and a nullable field may become required; it may not lose a field, change a
    /// field's type, or make a field nullable.</item>
    /// <item>A field's name on the wire is its Serialization Settings' custom name, its query string or header name, or its
    /// name in the naming convention, compared without case.</item>
    /// <item>An endpoint whose every version at the base was a preview (<c>2.0-preview</c>, <c>3.0-beta</c>) changes freely.</item>
    /// <item>A message's removed or changed field breaks it only where a subscriber in the solution reads it (decision 26).</item>
    /// </list>
    /// </summary>
    public sealed class ContractCompatibility : IPolicyRule
    {
        public const string RuleTypeName = "Contract Compatibility";

        public const string ServicesDesigner = "Services";

        private const string HttpSettings = "Http Settings";

        public string Id => "guardrails/contractCompatibility";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.ContractsAndSecurity;

        public bool NeedsBase(PolicyRuleElement rule) => true;

        /// <summary>A break the user accepts is an approval, which stays (user, 2026-12-07).</summary>
        public bool AcceptedByApproval => true;

        public string Guidance(PolicyRuleElement rule) =>
            "The endpoints and messages defined here change only additively: a request may gain optional fields, a response or message any field. " +
            "To change or remove one, add a new API version, or deprecate it first; preview versions may change freely.";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var changeBase = context.Base!;
            var now = context.ModelOf(ServicesDesigner);
            var then = changeBase.ModelOf(ServicesDesigner);
            var at = changeBase.Ref;
            var located = context.Claims
                .Where(x => x.Designer == ServicesDesigner && x.Reading?.At is { File.Length: > 0 } span && rule.Covers(span.File))
                .Select(x => x.Element)
                .ToHashSet(StringComparer.Ordinal);
            CodeGraph? gone = null;

            // An element still in the model is covered where its claims read its code; one gone from it where a type of its
            // name (a service's, for an operation) is under the folder now, or was at the base in a file changed since.
            bool Covered(ModelNode was)
            {
                if (now.Find(was.Id) is not null)
                {
                    return located.Contains(was.Id);
                }

                var names = new[] { was.Name, was.Parent is { Type: "Service" } service ? service.Name : null }.OfType<string>().ToList();
                gone ??= changeBase.Read(changeBase.Changes.Where(x => x.Kind != "added").Select(x => x.From ?? x.Path).Where(rule.Covers));
                return names.Any(name => context.Code.TypesNamed(name).Any(x => x.Files.Any(rule.Covers)) || gone.TypesNamed(name).Count > 0);
            }

            // A gone element's finding names the nearest element still there, or the rule.
            string AnchorOf(ModelNode was) => now.Find(was.Id)?.Id ?? was.AndAncestors.Select(x => now.Find(x.Id)).FirstOrDefault(x => x is not null)?.Id ?? rule.Id;

            var violations = new List<RuleViolation>();
            foreach (var was in then.All.Where(x => x.Has(HttpSettings)).Where(Covered).ToList())
            {
                Endpoint(now, then, was, AnchorOf(was), at, violations);
            }

            foreach (var was in then.All.Where(x => x.Type == "Message").Where(Covered).ToList())
            {
                Message(context, now, then, was, AnchorOf(was), at, violations);
            }

            return violations;
        }

        /// <summary>An endpoint as a finding names it: its verb and route, with its service's route prefix (<c>`GET api/orders/{}`</c>).</summary>
        internal static string LabelOf(DesignerModel model, ModelNode endpoint) => EndpointShape.Of(model, endpoint).Label;

        /// <summary>The model elements whose claims read code a rule covers, by id: the endpoints and messages served from its folder.</summary>
        internal static IReadOnlySet<string> Served(RuleContext context, PolicyRuleElement rule) =>
            context.Claims
                .Where(x => x.Designer == ServicesDesigner && x.Reading?.At is { File.Length: > 0 } span && rule.Covers(span.File))
                .Select(x => x.Element)
                .ToHashSet(StringComparer.Ordinal);

        private static void Endpoint(DesignerModel now, DesignerModel then, ModelNode was, string anchor, string at, List<RuleViolation> violations)
        {
            var before = EndpointShape.Of(then, was);
            if (before.Versions.Count > 0 && before.Versions.All(x => x.Preview))
            {
                return;
            }

            var current = now.Find(was.Id) is { } found && found.Has(HttpSettings) ? found : null;
            var after = current is null ? null : EndpointShape.Of(now, current);
            var moved = after is null || after.Verb != before.Verb || after.Route != before.Route;
            void Report(string key, string message, string did) => violations.Add(Break(anchor, was.Name, key, message, did));

            IEnumerable<Version> versions = before.Versions.Count == 0 ? new[] { Version.None } : before.Versions.Where(x => !x.Preview);
            foreach (var version in versions)
            {
                if (!moved && (version == Version.None || after!.Versions.Any(x => x.Key == version.Key)) || version.Deprecated)
                {
                    continue;
                }

                var label = version == Version.None ? before.Label : $"{before.Label} (version {version.Name})";
                var where = after is null ? "is gone" : $"is now `{after.Verb} {after.Shown}`" + (moved ? "" : $" without version {version.Name}");
                var endpoint = $"the endpoint {before.Label}{(version == Version.None ? "" : $" version {version.Name}")} ({was.Name})";
                Report($"removed {before.Verb} {before.Route}{(version == Version.None ? "" : " v" + version.Key)}",
                    $"{label} ({was.Name}) was there at `{at}` and {where}, so a client calling it breaks. Put it back; to retire it, mark its version deprecated first and remove it once that has shipped.",
                    after is null ? $"Removed {endpoint}." : moved ? $"Moved {endpoint} to `{after.Verb} {after.Shown}`." : $"Dropped version {version.Name} of the endpoint {before.Label} ({was.Name}).");
            }

            if (moved)
            {
                return;
            }

            var name = $"{before.Label} ({current!.Name})";
            var key = $"{before.Verb} {before.Route}";
            foreach (var (field, old) in before.Request)
            {
                if (!after!.Request.TryGetValue(field, out var neu))
                {
                    Report($"{key} request {field} removed", $"{name} no longer takes `{old.Wire}` ({old.Source}), which it took at `{at}`, so a client sending it breaks. Put it back.",
                        $"Removed `{old.Wire}` ({old.Source}) from the request of {name}.");
                    continue;
                }

                Compare(old, neu, true, $"{key} request {field}", $"{name}'s `{old.Wire}` ({old.Source})", at, Report);
            }

            foreach (var (field, added) in after!.Request.Where(x => !before.Request.ContainsKey(x.Key) && x.Value.Required))
            {
                Report($"{key} request {field} required", $"{name} now requires `{added.Wire}` ({added.Source}), so a client that doesn't send it breaks. Make it optional (nullable).",
                    $"Added the required field `{added.Wire}` ({added.Source}) to the request of {name}.");
            }

            if (before.Response is { } response)
            {
                Compare(response, after.Response ?? Field.Nothing, false, $"{key} response", $"{name}'s response", at, Report);
            }
        }

        /// <summary>
        /// A field or value as it was and as it is: what may change depends on the direction (decision 8). A request may gain
        /// optional fields, and a field may become optional; a response may gain any field, and a field may become required.
        /// </summary>
        private static void Compare(Field old, Field neu, bool request, string key, string what, string at, Action<string, string, string> report)
        {
            void Break(string change, string message, string did) => report($"{key} {change}", $"{what} {message}", did);

            if (request && old.Source != neu.Source)
            {
                Break("source", $"is sent in the {neu.Source} now, and in the {old.Source} at `{at}`, so a client sending it as before breaks. Send it where it was.",
                    $"Moved {what} from the {old.Source} to the {neu.Source}.");
                return;
            }

            if (old.Type.Describe() != neu.Type.Describe())
            {
                Break("type", $"is `{neu.Type.Describe()}` now, and was `{old.Type.Describe()}` at `{at}`, so a client using it as before breaks. Keep its type, and add a new field for the new one.",
                    $"Changed the type of {what} from `{old.Type.Describe()}` to `{neu.Type.Describe()}`.");
                return;
            }

            if (request && !old.Required && neu.Required)
            {
                Break("required", $"is required now, and was optional at `{at}`, so a client that doesn't send it breaks. Keep it optional (nullable).", $"Made {what} required.");
            }
            else if (!request && old.Required && !neu.Required)
            {
                Break("nullable", $"may be null now, and never was at `{at}`, so a client reading it as before breaks. Keep it required.", $"Made {what} nullable.");
            }

            foreach (var (name, field) in old.Type.Fields)
            {
                if (!neu.Type.Fields.TryGetValue(name, out var now))
                {
                    Break($"{name} removed", $"has no `{field.Wire}` now, which it had at `{at}`, so a client {(request ? "sending" : "reading")} it breaks. Put it back.",
                        $"Removed `{field.Wire}` from {what}.");
                    continue;
                }

                Compare(field, now, request, $"{key}.{name}", $"{what}'s `{field.Wire}`", at, report);
            }

            if (request)
            {
                foreach (var (name, field) in neu.Type.Fields.Where(x => !old.Type.Fields.ContainsKey(x.Key) && x.Value.Required))
                {
                    Break($"{name} required", $"requires `{field.Wire}` now, so a client that doesn't send it breaks. Make it optional (nullable).",
                        $"Added the required field `{field.Wire}` to {what}.");
                }

                foreach (var literal in old.Type.Literals.Where(x => !neu.Type.Literals.Contains(x)))
                {
                    Break($"{literal} removed", $"no longer takes `{literal}`, so a client sending it breaks. Put the value back.", $"Removed the value `{literal}` from {what}.");
                }
            }
        }

        /// <summary>
        /// A break of a contract, as a violation of its model element: its message for whoever fixes it, and, for the approval
        /// once the user accepts it, what the person did, as a log of decisions reads ("Removed `Total` from `GET
        /// api/orders/{id}` (GetOrder)'s response."), with no branch or base, which only say how the run found it.
        /// </summary>
        private static RuleViolation Break(string anchor, string name, string key, string message, string did) =>
            RuleViolation.Of(ServicesDesigner, anchor, name, key, message) with { Description = did };

        /// <summary>
        /// A message (decision 26): a removed or changed field breaks it only where a subscriber in the solution reads it, which
        /// its own copy of the message says; one whose copy isn't found reads every field. A subscriber outside the solution
        /// isn't known, and a field added never breaks one.
        /// </summary>
        private static void Message(RuleContext context, DesignerModel now, DesignerModel then, ModelNode was, string anchor, string at, List<RuleViolation> violations)
        {
            var subscribers = context.Applications
                .Where(x => context.ModelOf(x, ServicesDesigner).Associations.Any(a => a.Target == was.Id && a.Type.StartsWith("Subscribe", StringComparison.Ordinal)))
                .Select(x => new Subscriber(context, x))
                .ToList();
            if (subscribers.Count == 0)
            {
                return;
            }

            void Report(string key, string message, string did) => violations.Add(Break(anchor, was.Name, key, message, did));
            if (now.Find(was.Id) is not { } current)
            {
                Report($"removed message {was.Name}",
                    $"`{was.Name}` was there at `{at}` and is gone, and {Names(subscribers)} {(subscribers.Count == 1 ? "subscribes" : "subscribe")} to it, so {(subscribers.Count == 1 ? "its" : "their")} handling breaks. Put it back, or take the subscriptions out first.",
                    $"Removed the message `{was.Name}`, which {Plain(subscribers)} {(subscribers.Count == 1 ? "subscribes" : "subscribe")} to.");
                return;
            }

            Message(Shape.Of(then, new ModelType(was.Id, was.Name, false, false, [])), Shape.Of(now, new ModelType(current.Id, current.Name, false, false, [])),
                $"message {was.Name}", $"`{was.Name}`", subscribers, at, Report);
        }

        private static void Message(Shape old, Shape neu, string key, string what, IReadOnlyList<Subscriber> subscribers, string at, Action<string, string, string> report)
        {
            foreach (var (name, field) in old.Fields)
            {
                var readers = subscribers.Where(x => x.Reads(old.Name, field.Wire)).ToList();
                if (!neu.Fields.TryGetValue(name, out var now))
                {
                    if (readers.Count > 0)
                    {
                        report($"{key} {name} removed",
                            $"{what} has no `{field.Wire}` now, which it had at `{at}`, and {Names(readers)} {(readers.Count == 1 ? "reads" : "read")} it, so {(readers.Count == 1 ? "its" : "their")} handling breaks. Put it back, or take it out of {(readers.Count == 1 ? "that subscriber's copy" : "those subscribers' copies")} first.",
                            $"Removed `{field.Wire}` from {what}, which {Plain(readers)} {(readers.Count == 1 ? "reads" : "read")}.");
                    }

                    continue;
                }

                if (field.Type.Describe() != now.Type.Describe() || field.Required && !now.Required)
                {
                    if (readers.Count > 0)
                    {
                        var retyped = field.Type.Describe() != now.Type.Describe();
                        var change = retyped ? $"is `{now.Type.Describe()}` now, and was `{field.Type.Describe()}`" : "may be null now, and never was";
                        var did = retyped
                            ? $"Changed the type of {what}'s `{field.Wire}` from `{field.Type.Describe()}` to `{now.Type.Describe()}`"
                            : $"Made {what}'s `{field.Wire}` nullable";
                        report($"{key} {name} changed",
                            $"{what}'s `{field.Wire}` {change} at `{at}`, and {Names(readers)} {(readers.Count == 1 ? "reads" : "read")} it, so {(readers.Count == 1 ? "its" : "their")} handling breaks. Keep it as it was, and add a new field for the new one.",
                            $"{did}, which {Plain(readers)} {(readers.Count == 1 ? "reads" : "read")}.");
                    }

                    continue;
                }

                if (field.Type.IsObject)
                {
                    Message(field.Type, now.Type, $"{key}.{name}", $"{what}'s `{field.Wire}`", readers, at, report);
                }
            }
        }

        private static string Names(IReadOnlyList<Subscriber> subscribers) => Join(subscribers.Select(x => x.Shown).ToList());

        /// <summary>The subscribers by name alone, as a decision records them: how the run read each says nothing of what was decided.</summary>
        private static string Plain(IReadOnlyList<Subscriber> subscribers) => Join(subscribers.Select(x => x.Name).ToList());

        private static string Join(IReadOnlyList<string> names) =>
            names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";

        /// <summary>An application of the solution that subscribes to a message, and the types its own copy of the message holds.</summary>
        private sealed class Subscriber(RuleContext context, SolutionApplication application)
        {
            private bool _uncopied;

            /// <summary>Its name, saying when no copy of what it subscribes to was found, so every field counted.</summary>
            public string Shown => _uncopied ? $"`{application.Name}` (no copy of it was found in its code, so every field counts)" : Name;

            /// <summary>Its name.</summary>
            public string Name => $"`{application.Name}`";

            /// <summary>Its copy of the type has the field, by its name without case; with no copy found, it reads every field.</summary>
            public bool Reads(string type, string field)
            {
                var copies = context.ReadMentioning(application, type).TypesNamed(type);
                if (copies.Count == 0)
                {
                    _uncopied = true;
                    return true;
                }

                return copies.Any(x => x.Members.Any(m => string.Equals(m.Name, field, StringComparison.OrdinalIgnoreCase)));
            }
        }

        /// <summary>An endpoint as the model has it: its verb, route and API versions, its request's fields and its response.</summary>
        private sealed record EndpointShape(string Verb, string Route, string Shown, IReadOnlyList<Version> Versions, IReadOnlyDictionary<string, Field> Request, Field? Response)
        {
            public string Label => $"`{Verb} {Shown}`";

            public static EndpointShape Of(DesignerModel model, ModelNode endpoint)
            {
                var verb = (endpoint.Property(HttpSettings, "Verb") ?? "GET").ToUpperInvariant();
                var route = WithoutQuery(endpoint.Property(HttpSettings, "Route") ?? "");
                var service = endpoint.Parent is { Type: "Service" } parent ? parent : null;
                // A query string isn't part of the route (api/orders?api-version={version} versions api/orders).
                var shown = service?.Property("Http Service Settings", "Route") is { } prefix && !route.StartsWith('/') && !route.StartsWith("~/")
                    ? $"{WithoutQuery(prefix).TrimEnd('/')}/{route.TrimStart('/')}".TrimEnd('/')
                    : route.TrimStart('~');
                var versions = Version.Of(model, endpoint.Property("Api Version Settings", "Applicable Versions") ?? service?.Property("Api Version Settings", "Applicable Versions"));
                var request = new Dictionary<string, Field>(StringComparer.Ordinal);
                var routeParameters = Regex.Matches(shown, @"\{\*?(\w+)").Select(x => x.Groups[1].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var input in endpoint.Children.Where(x => x.Type is "DTO-Field" or "Parameter"))
                {
                    var source = Source(input, verb, routeParameters);
                    var type = Shape.Of(model, input.TypeReference);
                    // A body parameter of a DTO is the body: its fields are the request's.
                    if (input.Type == "Parameter" && source == "body" && type.Fields.Count > 0)
                    {
                        foreach (var (name, field) in type.Fields)
                        {
                            request[$"body:{name}"] = field;
                        }

                        continue;
                    }

                    var wire = source switch
                    {
                        "query" => input.Property("Parameter Settings", "Query String Name") ?? Wire(input),
                        "header" => input.Property("Parameter Settings", "Header Name") ?? input.Name,
                        _ => Wire(input)
                    };
                    request[$"{source}:{wire.ToLowerInvariant()}"] = new Field(wire, source, type, input.TypeReference is { IsNullable: false });
                }

                var response = endpoint.TypeReference is null ? null : new Field("", "body", Shape.Of(model, endpoint.TypeReference), !endpoint.TypeReference.IsNullable);
                return new EndpointShape(verb, Normalize(shown), shown, versions, request, response);
            }

            /// <summary>Where a field is sent: as its Parameter Settings say, else the route where it names a route parameter, else the query for a GET or DELETE, else the body.</summary>
            private static string Source(ModelNode input, string verb, IReadOnlySet<string> routeParameters) =>
                input.Property("Parameter Settings", "Source") switch
                {
                    "From Route" => "route",
                    "From Query" => "query",
                    "From Header" => "header",
                    "From Form" => "form",
                    "From Body" => "body",
                    _ when routeParameters.Contains(input.Name) => "route",
                    _ when verb is "GET" or "DELETE" => "query",
                    _ => "body"
                };

            /// <summary>A route before its query string: the first <c>?</c> outside a parameter, which an optional one (<c>{id?}</c>) has inside.</summary>
            private static string WithoutQuery(string route)
            {
                var depth = 0;
                for (var i = 0; i < route.Length; i++)
                {
                    depth += route[i] switch { '{' => 1, '}' => -1, _ => 0 };
                    if (route[i] == '?' && depth == 0)
                    {
                        return route[..i];
                    }
                }

                return route;
            }

            /// <summary>A route without its parameters' names or constraints, without case: <c>api/orders/{}</c>.</summary>
            private static string Normalize(string route) =>
                Regex.Replace(route.Trim().Trim('/').ToLowerInvariant(), @"\{\*?[^}:?]*(?::[^}?]*)?(\?)?\}", "{$1}");
        }

        /// <summary>An API version an endpoint is in: its name, and whether the base marked it deprecated or a preview.</summary>
        private sealed record Version(string Name, bool Deprecated, bool Preview)
        {
            public static readonly Version None = new("", false, false);

            /// <summary>The version as compared: without a leading <c>v</c> or trailing <c>.0</c> parts.</summary>
            public string Key
            {
                get
                {
                    var key = Name.Trim().TrimStart('v', 'V');
                    while (key.EndsWith(".0", StringComparison.Ordinal))
                    {
                        key = key[..^2];
                    }

                    return key.ToLowerInvariant();
                }
            }

            /// <summary>The versions an Applicable Versions value names: element ids, as a JSON array or comma separated.</summary>
            public static IReadOnlyList<Version> Of(DesignerModel model, string? applicable)
            {
                if (applicable is null)
                {
                    return [];
                }

                IEnumerable<string> ids;
                try
                {
                    ids = applicable.StartsWith('[') ? JsonSerializer.Deserialize<string[]>(applicable) ?? [] : applicable.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                }
                catch (JsonException)
                {
                    return [];
                }

                return ids.Select(model.Find).OfType<ModelNode>()
                    .Select(x => new Version(x.Name, string.Equals(x.Property("Version Settings", "Is Deprecated"), "true", StringComparison.OrdinalIgnoreCase),
                        x.Name.Contains("preview", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(x.Name, @"-[A-Za-z]")))
                    .ToList();
            }
        }

        /// <summary>A field of a request or response, or the response's value: its name on the wire, where it is sent, its type and whether it is required.</summary>
        private sealed record Field(string Wire, string Source, Shape Type, bool Required)
        {
            public static readonly Field Nothing = new("", "body", Shape.Void, false);
        }

        /// <summary>A type as it goes over the wire: a value, an object of fields by wire name, or an enum's values, and whether it is a collection.</summary>
        private sealed class Shape
        {
            public static readonly Shape Void = new() { Name = "nothing" };

            private const int Depth = 8;

            public string Name { get; private init; } = "";

            public bool Collection { get; private init; }

            public IReadOnlyDictionary<string, Field> Fields { get; private init; } = new Dictionary<string, Field>();

            public IReadOnlySet<string> Literals { get; private init; } = new HashSet<string>();

            public bool IsObject { get; private init; }

            public bool IsEnum { get; private init; }

            /// <summary>What it is, compared between the base and now: a value's type name, <c>object</c>, <c>enum</c>, a collection's <c>[]</c>.</summary>
            public string Describe() => (IsObject ? "object" : IsEnum ? "enum" : Name) + (Collection ? "[]" : "");

            public static Shape Of(DesignerModel model, ModelType? type, int depth = 0)
            {
                if (type is null)
                {
                    return Void;
                }

                var element = model.TypeOf(type);
                var fields = element?.Children.Where(x => x.Type is "DTO-Field" or "Eventing DTO-Field" or "Property" or "Attribute").ToList() ?? [];
                if (element is not null && fields.Count > 0 && depth < Depth)
                {
                    return new Shape
                    {
                        Name = element.Name,
                        IsObject = true,
                        Collection = type.IsCollection,
                        Fields = fields.GroupBy(x => Wire(x).ToLowerInvariant(), StringComparer.Ordinal).ToDictionary(
                            x => x.Key,
                            x => new Field(Wire(x.First()), "body", Of(model, x.First().TypeReference, depth + 1), x.First().TypeReference is { IsNullable: false }),
                            StringComparer.Ordinal)
                    };
                }

                if (element is { Type: "Enum" })
                {
                    return new Shape
                    {
                        Name = element.Name,
                        IsEnum = true,
                        Collection = type.IsCollection,
                        Literals = element.Children.Select(x => x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase)
                    };
                }

                var arguments = type.Arguments.Count == 0 ? "" : $"<{string.Join(", ", type.Arguments.Select(x => Of(model, x, depth + 1).Describe()))}>";
                return new Shape { Name = type.Name.ToLowerInvariant() + arguments, Collection = type.IsCollection };
            }
        }

        /// <summary>
        /// A field's name on the wire: its Serialization Settings' custom name, or its name in its own or its DTO's naming
        /// convention (snake or kebab case changes it; camel and Pascal case only its case, which isn't compared).
        /// </summary>
        private static string Wire(ModelNode field)
        {
            var convention = field.Property("Serialization Settings", "Naming Convention") ?? field.Parent?.Property("Serialization Settings", "Field Naming Convention");
            return convention switch
            {
                "Custom" when field.Property("Serialization Settings", "Custom Name") is { } custom => custom,
                "Snake Case" => Separated(field.Name, '_'),
                "Kebab Case" => Separated(field.Name, '-'),
                _ => field.Name
            };
        }

        private static string Separated(string name, char separator)
        {
            var text = new StringBuilder();
            for (var i = 0; i < name.Length; i++)
            {
                if (char.IsUpper(name[i]) && i > 0 && (char.IsLower(name[i - 1]) || i + 1 < name.Length && char.IsLower(name[i + 1])))
                {
                    text.Append(separator);
                }

                text.Append(char.ToLowerInvariant(name[i]));
            }

            return text.ToString();
        }
    }
}
