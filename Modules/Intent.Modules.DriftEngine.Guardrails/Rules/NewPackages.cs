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
    /// New Packages (guardrails catalog, generic rule types): a person sees every package a project takes on, the practical
    /// defence against an invented package name. Needs approval, a change rule, reports each package a project file the rule
    /// covers references now and didn't at the base, and with Major Upgrades each whose major version rose; approving one is
    /// accepting it as a known violation, which leaves the list once the change is merged (plan decision 20). Allowlist, a
    /// policy that needs no base, reports each package not on its list. Project files are read whatever the Drift Scope says
    /// (plan decision 3), with their central package versions.
    /// </summary>
    public sealed class NewPackages : IPolicyRule
    {
        public const string RuleTypeName = "New Packages";

        /// <summary>The files that declare a project's packages, whichever languages read them.</summary>
        private static readonly string[] ManifestExtensions = [".csproj", ".fsproj", ".vbproj"];

        private static readonly string[] ManifestNames = ["package.json", "pom.xml", "build.gradle", "build.gradle.kts", "requirements.txt", "pyproject.toml"];

        public string Id => "guardrails/newPackages";

        public string RuleType => RuleTypeName;

        public bool IsFileRule => true;

        public bool NeedsBase(PolicyRuleElement rule) => !IsAllowlist(rule);

        public IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule)
        {
            var manifests = context.Scope.Files.Where(x => rule.Covers(x) && IsManifest(x)).ToList();
            if (manifests.Count == 0)
            {
                throw new ArgumentException("it covers no project file, where packages are referenced. Put it on a project, or a folder holding projects");
            }

            var now = context.Read(manifests).Dependencies;
            return IsAllowlist(rule) ? NotAllowed(rule, now) : Changed(context.Base!, rule, manifests, now);
        }

        private static IEnumerable<RuleViolation> NotAllowed(PolicyRuleElement rule, IReadOnlyDictionary<string, IReadOnlyList<DependencyNode>> now)
        {
            var allowed = rule.Lines("Allowed").Select(Wildcard).ToList();
            if (allowed.Count == 0)
            {
                throw new ArgumentException("its allowlist is empty. List the packages code here may use in its Allowed, one per line, * matching any run of characters");
            }

            foreach (var (manifest, dependencies) in now.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                foreach (var package in dependencies.Where(x => x.Kind == "package" && !allowed.Any(a => a.IsMatch(x.Name))))
                {
                    yield return new RuleViolation(package.At, package.Name,
                        $"`{manifest}` references the package `{package.Name}`, which isn't on the rule's allowlist: use an allowed package, or have this one added to the list.");
                }
            }
        }

        private static IEnumerable<RuleViolation> Changed(ChangeBase changeBase, PolicyRuleElement rule, IReadOnlyList<string> manifests,
            IReadOnlyDictionary<string, IReadOnlyList<DependencyNode>> now)
        {
            var majors = string.Equals(rule.Setting("Major Upgrades"), "true", StringComparison.OrdinalIgnoreCase);
            var then = changeBase.Read(manifests).Dependencies;
            foreach (var (manifest, dependencies) in now.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                var before = (then.GetValueOrDefault(manifest) ?? []).Where(x => x.Kind == "package")
                    .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
                foreach (var package in dependencies.Where(x => x.Kind == "package"))
                {
                    if (!before.TryGetValue(package.Name, out var was))
                    {
                        yield return new RuleViolation(package.At, package.Name,
                            $"`{manifest}` adds the package `{package.Name}`{(package.Version is null ? "" : $" {package.Version}")} since `{changeBase.Ref}`, and a new package needs a person's approval: remove it, or have it approved.");
                    }
                    else if (majors && Major(package.Version) is { } major && Major(was.Version) is { } wasMajor && major > wasMajor)
                    {
                        yield return new RuleViolation(package.At, $"{package.Name} {major}",
                            $"`{manifest}` upgrades the package `{package.Name}` from {was.Version} to {package.Version} since `{changeBase.Ref}`, a new major version, which needs a person's approval: keep version {wasMajor}, or have the upgrade approved.");
                    }
                }
            }
        }

        private static bool IsAllowlist(PolicyRuleElement rule) => string.Equals(rule.Setting("Mode"), "Allowlist", StringComparison.OrdinalIgnoreCase);

        private static bool IsManifest(string path) =>
            ManifestExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase) || ManifestNames.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);

        /// <summary>A version's major number: its first number, through a range's bracket or a floating <c>*</c>; null when it has none.</summary>
        private static int? Major(string? version) =>
            version is not null && Regex.Match(version, @"\d+") is { Success: true } match && int.TryParse(match.Value, out var major) ? major : null;

        private static Regex Wildcard(string entry) =>
            new($"^{Regex.Escape(entry).Replace("\\*", ".*")}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }
}
