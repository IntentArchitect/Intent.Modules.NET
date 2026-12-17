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
    /// by its old path), and with Major Upgrades each whose major version rose. Allowlist, a policy that needs no base,
    /// reports each package not on its list. A person accepting either is an approval in the rule's Suppression File,
    /// which stays (user, 2026-12-07). Only what someone writes counts: a lock file's packages, tools and
    /// build plugins aren't read (user, 2026-12-05).
    /// </summary>
    public sealed class NewPackages : IPolicyRule
    {
        public const string RuleTypeName = "New Packages";

        public string Id => "guardrails/newPackages";

        public string RuleType => RuleTypeName;

        public string? Theme => Themes.DependenciesAndBuild;

        public bool IsFileRule => true;

        public bool NeedsBase(PolicyRuleElement rule) => !IsAllowlist(rule);

        public bool AcceptedByApproval => true;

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

            return IsAllowlist(rule) ? NotAllowed(context, rule, files, all) : Changed(context, rule, files, all);
        }

        private static IEnumerable<RuleViolation> NotAllowed(RuleContext context, PolicyRuleElement rule, IReadOnlyList<string> files, IReadOnlyDictionary<string, IReadOnlyList<DependencyNode>> now)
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
                    yield return Violation(package.At, package.Name,
                        $"`{file}` references the package `{package.Name}`, which isn't on the rule's allowlist: use an allowed package, or ask the user whether to add this one to the list or accept it here.",
                        $"Used the {Package(context, file)} `{package.Name}` in `{file}`, though it isn't on the allowlist.");
                }
            }
        }

        private static IEnumerable<RuleViolation> Changed(RuleContext context, PolicyRuleElement rule, IReadOnlyList<string> files,
            IReadOnlyDictionary<string, IReadOnlyList<DependencyNode>> now)
        {
            var changeBase = context.Base!;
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
                        var version = package.Version is null ? "" : $" {package.Version}";
                        yield return Violation(package.At, package.Name,
                            $"`{file}` adds the package `{package.Name}`{version} since `{changeBase.Ref}`, and a new package needs a person to accept it: ask the user, or remove it.",
                            $"Added the {Package(context, file)} `{package.Name}`{version} to `{file}`.");
                    }
                    else if (majors && Major(package.Version) is { } major && Major(was.Version) is { } wasMajor && major > wasMajor)
                    {
                        yield return Violation(package.At, $"{package.Name} {major}",
                            $"`{file}` upgrades the package `{package.Name}` from {was.Version} to {package.Version} since `{changeBase.Ref}`, a new major version, which needs a person to accept it: ask the user, or keep version {wasMajor}.",
                            $"Upgraded the {Package(context, file)} `{package.Name}` from {was.Version} to {package.Version} in `{file}`.");
                    }
                }
            }
        }

        /// <summary>
        /// A violation: its message for whoever fixes it, and, for the approval once the user accepts it, what the person did,
        /// as a log of decisions reads ("Added the NuGet package `Serilog` 4.0.0 to `src/Shop.Api/Shop.Api.csproj`."), with no
        /// branch or base, which only say how the run found it.
        /// </summary>
        private static RuleViolation Violation(Common.DriftEngine.Span at, string key, string message, string description) =>
            new(at, key, message) { Description = description };

        /// <summary>A package as its ecosystem names it: "NuGet package", "npm package"; "package" for a file no reader names.</summary>
        private static string Package(RuleContext context, string file) => context.EcosystemOf(file) is { } ecosystem ? $"{ecosystem} package" : "package";

        private static bool IsAllowlist(PolicyRuleElement rule) => string.Equals(rule.Setting("Mode"), "Allowlist", StringComparison.OrdinalIgnoreCase);

        /// <summary>A version's major number: its first number, through a range's bracket, a caret or a floating <c>*</c>; null when it has none.</summary>
        private static int? Major(string? version) =>
            version is not null && Regex.Match(version, @"\d+") is { Success: true } match && int.TryParse(match.Value, out var major) ? major : null;

        private static Regex Wildcard(string entry) =>
            new($"^{Regex.Escape(entry).Replace("\\*", ".*")}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
