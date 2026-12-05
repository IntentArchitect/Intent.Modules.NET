#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.DriftEngine.Guardrails.Rules
{
    /// <summary>
    /// Dependency Restriction (guardrails catalog, generic rule types): the code a rule element covers may not use these
    /// namespaces, packages or projects, which keeps a library in its layer (no EF Core in the domain) and a layer off another.
    /// <list type="bullet">
    /// <item>Code uses a namespace where it imports it or a namespace inside it, or writes a name qualified by it. A name the
    /// file can use unqualified through an import is the import's finding, never one per use.</item>
    /// <item>A project here uses a package where its project file references it. A rule that lists packages must cover a
    /// project file, as only a project file references a package.</item>
    /// <item>Code here uses a project where its project file references it, or where it imports or qualifies a name by a
    /// namespace only that project's code declares. The project's own code is never held to it.</item>
    /// </list>
    /// </summary>
    public sealed class DependencyRestriction : IPolicyRule
    {
        public const string RuleTypeName = "Dependency Restriction";

        public string Id => "guardrails/dependencyRestriction";

        public string RuleType => RuleTypeName;

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var namespaces = rule.Lines("Namespaces").Select(x => x.TrimEnd('.', '*')).Where(x => x.Length > 0).Distinct(StringComparer.Ordinal).ToList();
            var packages = rule.Lines("Packages").Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var projects = rule.Lines("Projects").Select(ProjectName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (namespaces.Count + packages.Count + projects.Count == 0)
            {
                throw new ArgumentException("it restricts nothing. List the namespaces, packages or projects code here may not use");
            }

            var code = context.Code;
            var projectFiles = code.Dependencies.Keys.Where(rule.Covers).OrderBy(x => x, StringComparer.Ordinal).ToList();
            if (packages.Count > 0 && projectFiles.Count == 0)
            {
                throw new ArgumentException($"it lists packages, but covers no project file, and only a project file references a package. Put it on the project, or list the packages in a rule that covers its project file");
            }

            var violations = new List<RuleViolation>();
            foreach (var projectFile in projectFiles)
            {
                foreach (var dependency in code.Dependencies[projectFile])
                {
                    if (dependency.Kind == "package" && packages.FirstOrDefault(x => Wildcard(x).IsMatch(dependency.Name)) is not null)
                    {
                        violations.Add(new RuleViolation(dependency.At, dependency.Name,
                            $"`{projectFile}` references the package `{dependency.Name}`, which code here may not use: remove the reference, and depend on an abstraction here instead."));
                    }
                    else if (dependency.Kind == "project" && projects.FirstOrDefault(x => string.Equals(x, ProjectName(dependency.Name), StringComparison.OrdinalIgnoreCase)) is { } project)
                    {
                        violations.Add(new RuleViolation(dependency.At, project,
                            $"`{projectFile}` references the project `{project}`, which code here may not use: remove the reference, and depend on an abstraction here instead."));
                    }
                }
            }

            // Each restricted namespace with what it is keyed and named by: a namespace by itself, a project's by the project.
            var restricted = namespaces.Select(x => (Namespace: x, Key: x, Project: (string?)null))
                .Concat(projects.SelectMany(p => NamespacesOnlyOf(code, p).Select(x => (Namespace: x, Key: p, Project: (string?)p))))
                .ToList();
            if (restricted.Count == 0)
            {
                return violations;
            }

            var files = rule.Files.ToHashSet(StringComparer.Ordinal);
            foreach (var file in code.Files.Where(x => files.Contains(x.Path)))
            {
                // A project's own code may use its own namespaces.
                var mine = restricted.Where(x => x.Project is null || !string.Equals(ProjectName(file.Project ?? ""), x.Project, StringComparison.OrdinalIgnoreCase)).ToList();
                if (mine.Count == 0)
                {
                    continue;
                }

                foreach (var import in file.Imports)
                {
                    if (Under(mine, import.Target) is { } hit)
                    {
                        violations.Add(new RuleViolation(import.At, hit.Key, Message($"`{import.Text}`", hit)));
                    }
                }

                var aliases = file.Imports.Where(x => x.Alias is not null).Select(x => x.Alias!).ToHashSet(StringComparer.Ordinal);
                foreach (var reference in file.References)
                {
                    // A name an alias qualifies is the alias's import's finding; a name qualified as written is its own.
                    var dot = reference.Text.IndexOf('.');
                    if (dot < 0 || aliases.Contains(reference.Text[..dot]))
                    {
                        continue;
                    }

                    if (Under(mine, Qualifier(reference.Text)) is { } hit)
                    {
                        violations.Add(new RuleViolation(reference.At, hit.Key, Message($"`{reference.Text}`", hit)));
                    }
                }
            }

            return violations;
        }

        /// <summary>The most specific restricted namespace a namespace is or is inside.</summary>
        private static (string Namespace, string Key, string? Project)? Under(IReadOnlyList<(string Namespace, string Key, string? Project)> restricted, string ns)
        {
            (string Namespace, string Key, string? Project)? found = null;
            foreach (var entry in restricted)
            {
                if ((ns == entry.Namespace || ns.StartsWith(entry.Namespace + ".", StringComparison.Ordinal)) && (found is null || entry.Namespace.Length > found.Value.Namespace.Length))
                {
                    found = entry;
                }
            }

            return found;
        }

        /// <summary>Everything a name is written inside: <c>Microsoft.EntityFrameworkCore</c> for <c>Microsoft.EntityFrameworkCore.DbContext</c>.</summary>
        private static string Qualifier(string text) => text[..text.LastIndexOf('.')];

        /// <summary>
        /// The namespaces a project's code declares that no other project's code declares, nor a namespace inside them: what
        /// naming one of them means using that project.
        /// </summary>
        private static IReadOnlyList<string> NamespacesOnlyOf(CodeGraph code, string project)
        {
            bool Of(FileNode file) => file.Project is not null && string.Equals(ProjectName(file.Project), project, StringComparison.OrdinalIgnoreCase);
            var theirs = code.Files.Where(Of).SelectMany(x => x.Namespaces).ToHashSet(StringComparer.Ordinal);
            var others = code.Files.Where(x => !Of(x)).SelectMany(x => x.Namespaces).ToList();
            return theirs.Where(ns => !others.Any(x => x == ns || x.StartsWith(ns + ".", StringComparison.Ordinal))).Order(StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// A project's name: a project file's name without its extension (<c>.csproj</c>, <c>.fsproj</c>, any <c>*proj</c>),
        /// from a path; a name as written stays, dots and all (<c>Ordering.Infrastructure</c>).
        /// </summary>
        private static string ProjectName(string project)
        {
            var name = project.Trim().Replace('\\', '/').Split('/')[^1];
            return Path.GetExtension(name).EndsWith("proj", StringComparison.OrdinalIgnoreCase) ? Path.GetFileNameWithoutExtension(name) : name;
        }

        /// <summary>A package entry, whose <c>*</c> matches any run of characters, without case.</summary>
        private static Regex Wildcard(string entry) =>
            new($"^{Regex.Escape(entry).Replace("\\*", ".*")}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static string Message(string written, (string Namespace, string Key, string? Project) hit) =>
            hit.Project is null
                ? $"{written} uses the namespace `{hit.Namespace}`, which code here may not use: move what needs it out of this folder, or depend on an abstraction here instead."
                : $"{written} uses `{hit.Namespace}`, a namespace of the project `{hit.Project}`, which code here may not use: depend on an abstraction here instead.";
    }
}
