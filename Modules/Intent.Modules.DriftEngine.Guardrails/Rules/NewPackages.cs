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
    /// New Packages (guardrails catalog, generic rule types): a person sees every package a project takes on, the practical
    /// defence against an invented package name. It reads every package file the rule covers, whichever ecosystem: NuGet's,
    /// npm's, Maven's and Gradle's, PyPI's (<see cref="IPackageFiles"/>), so on the Root Folder it covers every project.
    /// Needs approval, a change rule, reports each package a package file declares now and didn't at the base (a renamed file's
    /// by its old path), and with Major Upgrades each whose major version rose; approving one is accepting it as a known
    /// violation, which leaves the list once the change is merged (plan decision 20). Allowlist, a policy that needs no base,
    /// reports each package not on its list. Only what someone writes counts: a lock file's packages, tools and build plugins
    /// aren't read (user, 2026-12-05).
    /// </summary>
    public sealed class NewPackages : IPolicyRule
    {
        public const string RuleTypeName = "New Packages";

        public string Id => "guardrails/newPackages";

        public string RuleType => RuleTypeName;

        public bool IsFileRule => true;

        public bool NeedsBase(PolicyRuleElement rule) => !IsAllowlist(rule);

        public string? Guidance(PolicyRuleElement rule)
        {
            if (IsAllowlist(rule))
            {
                var allowed = rule.Lines("Allowed");
                return allowed.Count == 0 ? null : $"Use only these packages: {Prose.List(Prose.Quoted(allowed))}. Ask the user before adding another.";
            }

            var majors = string.Equals(rule.Setting("Major Upgrades"), "true", StringComparison.OrdinalIgnoreCase);
            return $"Ask the user before adding a package{(majors ? " or moving one to a new major version" : "")}.";
        }

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var all = context.Code.Dependencies;
            var files = all.Keys.Where(rule.Covers).OrderBy(x => x, StringComparer.Ordinal).ToList();
            if (files.Count == 0)
            {
                throw new ArgumentException("it covers no package file (a project file, package.json, pom.xml, build.gradle, requirements.txt, pyproject.toml), where packages are declared. Put it on a project, or a folder holding projects");
            }

            return IsAllowlist(rule) ? NotAllowed(rule, files, all) : Changed(context.Base!, rule, files, all);
        }

        private static IEnumerable<RuleViolation> NotAllowed(PolicyRuleElement rule, IReadOnlyList<string> files, IReadOnlyDictionary<string, IReadOnlyList<DependencyNode>> now)
        {
            var allowed = rule.Lines("Allowed").Select(Wildcard).ToList();
            if (allowed.Count == 0)
            {
                throw new ArgumentException("its allowlist is empty. List the packages code here may use in its Allowed, one per line, * matching any run of characters");
            }

            foreach (var file in files)
            {
                foreach (var package in now[file].Where(x => x.Kind == "package" && !allowed.Any(a => a.IsMatch(x.Name))))
                {
                    yield return new RuleViolation(package.At, package.Name,
                        $"`{file}` references the package `{package.Name}`, which isn't on the rule's allowlist: use an allowed package, or have this one added to the list.");
                }
            }
        }

        private static IEnumerable<RuleViolation> Changed(ChangeBase changeBase, PolicyRuleElement rule, IReadOnlyList<string> files,
            IReadOnlyDictionary<string, IReadOnlyList<DependencyNode>> now)
        {
            var majors = string.Equals(rule.Setting("Major Upgrades"), "true", StringComparison.OrdinalIgnoreCase);

            // Every package file the base had, so a dependency on another project reads as one there too: those there now that
            // weren't added, by their old paths where renamed, and those deleted since.
            string BasePath(string file) => changeBase.ChangeOf(file) is { Kind: "renamed", From: { } from } ? from : file;
            var atBase = now.Keys.Where(x => changeBase.ChangeOf(x)?.Kind != "added").Select(BasePath)
                .Concat(changeBase.Changes.Where(x => x.Kind == "deleted").Select(x => x.Path))
                .Distinct(StringComparer.Ordinal).ToList();
            var then = changeBase.Read(atBase).Dependencies;
            foreach (var file in files)
            {
                var before = (then.GetValueOrDefault(BasePath(file)) ?? []).Where(x => x.Kind == "package")
                    .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
                foreach (var package in now[file].Where(x => x.Kind == "package"))
                {
                    if (!before.TryGetValue(package.Name, out var was))
                    {
                        yield return new RuleViolation(package.At, package.Name,
                            $"`{file}` adds the package `{package.Name}`{(package.Version is null ? "" : $" {package.Version}")} since `{changeBase.Ref}`, and a new package needs a person's approval: remove it, or have it approved.");
                    }
                    else if (majors && Major(package.Version) is { } major && Major(was.Version) is { } wasMajor && major > wasMajor)
                    {
                        yield return new RuleViolation(package.At, $"{package.Name} {major}",
                            $"`{file}` upgrades the package `{package.Name}` from {was.Version} to {package.Version} since `{changeBase.Ref}`, a new major version, which needs a person's approval: keep version {wasMajor}, or have the upgrade approved.");
                    }
                }
            }
        }

        private static bool IsAllowlist(PolicyRuleElement rule) => string.Equals(rule.Setting("Mode"), "Allowlist", StringComparison.OrdinalIgnoreCase);

        /// <summary>A version's major number: its first number, through a range's bracket, a caret or a floating <c>*</c>; null when it has none.</summary>
        private static int? Major(string? version) =>
            version is not null && Regex.Match(version, @"\d+") is { Success: true } match && int.TryParse(match.Value, out var major) ? major : null;

        private static Regex Wildcard(string entry) =>
            new($"^{Regex.Escape(entry).Replace("\\*", ".*")}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
