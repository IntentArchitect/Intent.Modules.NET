#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Banned API (guardrails catalog, generic rule types): the code a rule element covers may not use the types and members
    /// its APIs list, and each finding names what to use instead, in whichever language the code is written. A type bans its
    /// members too. The code uses an API where it names it: a type written where only a type can be, a member reached through
    /// a name (<c>DateTime.Now</c>, <c>System.out.println</c>, <c>os.system</c>, <c>console.log</c>), a function called by its
    /// bare name (<c>eval(code)</c>), or a call whose receiver's type the language reader knows (<c>task.Wait()</c>). What a
    /// name stands for comes from the file's imports (<see cref="CodeGraph.QualifiedNames"/>), as no reader builds the code:
    /// an API is written as the language qualifies it (<c>java.util.Date</c>, <c>datetime.datetime.now</c>, a TypeScript
    /// module's <c>moment</c> or <c>@angular/common/http.HttpClient</c>), and a global or builtin as written
    /// (<c>console.log</c>, <c>eval</c>). A namespace is a Dependency Restriction's: an entry matches a name only where the
    /// code writes some of it, so a namespace's imports don't make every name in the file its.
    /// </summary>
    public sealed class BannedApi : IPolicyRule
    {
        public const string RuleTypeName = "Banned API";

        /// <summary>Parts joined by dots, none empty and none with whitespace: a TypeScript module's part may hold <c>@</c>, <c>/</c> and <c>-</c>.</summary>
        private static readonly Regex QualifiedName = new(@"^[^\s.]+(\.[^\s.]+)*$", RegexOptions.CultureInvariant);

        public string Id => "guardrails/bannedApi";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.CodeHygiene;

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var apis = Apis(rule);
            var instead = rule.Setting("Use Instead");
            var files = rule.Files.ToHashSet(StringComparer.Ordinal);
            var calls = Calls(context.Code, files);
            foreach (var file in context.Code.Files.Where(x => files.Contains(x.Path)))
            {
                var written = file.References.Concat(calls[file.Path]);
                foreach (var reference in written)
                {
                    var names = context.Code.QualifiedNames(file, reference);
                    var banned = apis.Where(api => names.Any(name => Matches(name, reference.Text, api)))
                        .OrderByDescending(x => x.Length)
                        .FirstOrDefault();
                    if (banned is not null)
                    {
                        yield return new RuleViolation(reference.At, banned, Message(reference.Text, banned, instead));
                    }
                }
            }
        }

        public string? Guidance(PolicyRuleElement rule)
        {
            var apis = Written(rule);
            var instead = rule.Setting("Use Instead");
            return apis.Count == 0 ? null : $"Don't use {Prose.List(Prose.Quoted(apis), "or")}{(instead is null ? "." : $"; use {Prose.Code(instead)} instead.")}";
        }

        /// <summary>The APIs it lists, each as written without whitespace, <c>global::</c> or a trailing <c>()</c>.</summary>
        private static IReadOnlyList<string> Written(PolicyRuleElement rule) =>
            rule.Lines("APIs")
                .Select(x => Regex.Replace(x, @"\s+", ""))
                .Select(x => x.StartsWith("global::", StringComparison.Ordinal) ? x["global::".Length..] : x)
                .Select(x => x.EndsWith("()", StringComparison.Ordinal) ? x[..^2] : x)
                .Distinct(StringComparer.Ordinal)
                .ToList();

        /// <summary>The APIs it bans (<see cref="Written"/>), checked.</summary>
        private static IReadOnlyList<string> Apis(PolicyRuleElement rule)
        {
            var apis = Written(rule);
            if (apis.Count == 0)
            {
                throw new ArgumentException("it bans nothing. List the types and members it bans in its APIs, fully qualified, one per line, such as System.DateTime.Now");
            }

            if (apis.FirstOrDefault(x => !QualifiedName.IsMatch(x)) is { } bad)
            {
                throw new ArgumentException($"its API `{bad}` isn't a type's or member's qualified name, such as System.DateTime.Now. Correct it in its APIs");
            }

            return apis;
        }

        /// <summary>
        /// A name the reference may stand for is the API or something in it, and the API reaches into what the code wrote: a
        /// name it may stand for through a namespace the file imports is the API only when the API names more than that
        /// namespace. An alias names what it imports outright.
        /// </summary>
        private static bool Matches(string name, string text, string api)
        {
            if (name != api && !name.StartsWith(api + ".", StringComparison.Ordinal))
            {
                return false;
            }

            var writtenAs = name.EndsWith(text, StringComparison.Ordinal) ? text
                : name.EndsWith(text + "Attribute", StringComparison.Ordinal) ? text + "Attribute"
                : name;
            return api.Length > name.Length - writtenAs.Length;
        }

        /// <summary>
        /// Each checked file's calls whose receiver's type the language reader knows, as the member they call on that type:
        /// <c>task.Wait()</c> is <c>Task.Wait</c>. A member's body and a file's top-level statements, their lambdas included.
        /// </summary>
        private static ILookup<string, NameRefNode> Calls(CodeGraph code, IReadOnlySet<string> files)
        {
            var bodies = code.Types.SelectMany(x => x.Members).Where(x => files.Contains(x.At.File)).Select(x => (x.At.File, x.Body))
                .Concat(code.Files.Where(x => files.Contains(x.Path)).Select(x => (File: x.Path, Body: x.TopLevel)));
            return bodies.Where(x => x.Body is not null)
                .SelectMany(x => x.Body!.Calls.Where(c => c.ReceiverType is not null)
                    .Select(c => (x.File, Reference: new NameRefNode($"{c.ReceiverType!.QualifiedName}.{c.Name}", false, c.At))))
                .ToLookup(x => x.File, x => x.Reference, StringComparer.Ordinal);
        }

        private static string Message(string text, string banned, string? instead) =>
            $"`{text}` uses `{banned}`, which is banned here{(instead is null ? "." : $": use {Prose.Code(instead)} instead.")}";
    }
}
