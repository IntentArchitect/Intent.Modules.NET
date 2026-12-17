#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Suppressions Need a Reason: code that turns a check off says why, as each language reader records it
    /// (<see cref="FileNode.Suppressions"/>): C#'s <c>#pragma warning disable</c> and <c>[SuppressMessage]</c>, Java's
    /// <c>@SuppressWarnings</c>, and the comments a tool reads as one (<c>eslint-disable</c>, <c>@ts-ignore</c>, <c>noqa</c>,
    /// <c>type: ignore</c>, <c>NOSONAR</c>, <c>ReSharper disable</c>). A reason is its own justification, a comment after it
    /// on its line, or a comment on the line above. Known violations absorb those already in the code.
    /// </summary>
    public sealed class SuppressionsNeedAReason : IPolicyRule
    {
        public const string RuleTypeName = "Suppressions Need a Reason";

        public string Id => "guardrails/suppressionsNeedAReason";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.CodeHygiene;

        public string Guidance(PolicyRuleElement rule) =>
            "Give every suppression a reason: a comment after it or on the line above, or its own justification.";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var files = rule.Files.ToHashSet(StringComparer.Ordinal);
            return context.Code.Files.Where(x => files.Contains(x.Path))
                .SelectMany(x => x.Suppressions)
                .Where(x => x.Reason is null)
                .Select(x => new RuleViolation(x.At, x.Text,
                    $"`{x.Text}` turns a check off without saying why: give the reason in a comment after it or on the line above (or its own justification), or fix what it hides."));
        }
    }

    /// <summary>
    /// No Placeholders: no unfinished work left in the code. A <c>TODO</c> or <c>FIXME</c> comment, in any language
    /// (<see cref="FileNode.Comments"/>), and a not-implemented throw: C#'s <c>System.NotImplementedException</c>, Java's
    /// Apache Commons Lang <c>NotImplementedException</c> (Java has none of its own, and <c>UnsupportedOperationException</c>
    /// is how a read-only collection refuses a change), and Python's <c>NotImplementedError</c> outside an
    /// <c>@abstractmethod</c>, where raising it is how an abstract method is written.
    /// </summary>
    public sealed class NoPlaceholders : IPolicyRule
    {
        public const string RuleTypeName = "No Placeholders";

        private static readonly Regex Marker = new(@"^(TODO|FIXME)\b", RegexOptions.CultureInvariant);

        private static readonly string[] NotImplemented =
        [
            "System.NotImplementedException", "org.apache.commons.lang3.NotImplementedException", "org.apache.commons.lang.NotImplementedException",
            "builtins.NotImplementedError"
        ];

        public string Id => "guardrails/noPlaceholders";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.CodeHygiene;

        public string Guidance(PolicyRuleElement rule) =>
            "Leave no TODO or FIXME comments and no not-implemented throws: finish the work before you stop.";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var files = rule.Files.ToHashSet(StringComparer.Ordinal);
            var code = context.Code;
            var violations = new List<RuleViolation>();
            foreach (var file in code.Files.Where(x => files.Contains(x.Path)))
            {
                foreach (var comment in file.Comments)
                {
                    if (Marker.Match(comment.Text) is { Success: true } marker)
                    {
                        var line = comment.Text.Split('\n')[0];
                        violations.Add(new RuleViolation(comment.At, line.Length > 80 ? line[..80] : line,
                            $"`{line}` leaves work unfinished: finish it, or track it outside the code, and remove the {marker.Value}."));
                    }
                }

                var members = code.Types.Where(x => x.Files.Contains(file.Path)).SelectMany(x => x.Members).Where(x => x.At.File == file.Path).ToList();
                foreach (var reference in file.References)
                {
                    if (code.QualifiedNames(file, reference).FirstOrDefault(x => NotImplemented.Contains(x, StringComparer.Ordinal)) is not { } name)
                    {
                        continue;
                    }

                    // The innermost member the throw is in; an abstract method raising NotImplementedError is how Python writes one.
                    var member = members.Where(x => x.At.Contains(reference.At)).OrderByDescending(x => x.At.Line).FirstOrDefault();
                    if (member?.Attributes.Any(x => x.Name is "abstractmethod" or "abc.abstractmethod") == true)
                    {
                        continue;
                    }

                    var shown = name[(name.LastIndexOf('.') + 1)..];
                    violations.Add(new RuleViolation(reference.At, $"{member?.Name ?? file.Path} {shown}",
                        $"{(member is null ? "This code" : $"`{member.Name}`")} throws `{shown}`, so it isn't written yet: implement it."));
                }
            }

            return violations;
        }
    }

    /// <summary>
    /// No Swallowed Exceptions: no empty <c>catch</c> or <c>except</c> (<see cref="FileNode.Catches"/>), one whose body has no
    /// statement and no comment, so an exception is dropped without a word of why. A catch-all that logs is not one: it has
    /// legitimate uses.
    /// </summary>
    public sealed class NoSwallowedExceptions : IPolicyRule
    {
        public const string RuleTypeName = "No Swallowed Exceptions";

        public string Id => "guardrails/noSwallowedExceptions";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.CodeHygiene;

        public string Guidance(PolicyRuleElement rule) =>
            "No empty catch blocks: handle, rethrow or log the exception, or say in the block why dropping it is right.";

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var files = rule.Files.ToHashSet(StringComparer.Ordinal);
            return context.Code.Files.Where(x => files.Contains(x.Path))
                .SelectMany(x => x.Catches)
                .Where(x => x.Empty)
                .Select(x => new RuleViolation(x.At, $"catch {x.Caught ?? "all"}",
                    $"This empty catch{(x.Caught is null ? "" : $" of `{x.Caught}`")} drops the exception without a word: handle, rethrow or log it, or, if dropping it is right, say why in a comment in the block."));
        }
    }
}
