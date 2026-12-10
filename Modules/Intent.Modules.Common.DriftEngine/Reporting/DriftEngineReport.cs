using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Intent.Configuration;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScript;
using Intent.Modules.Common.DriftReporting.Api;
using Intent.Utils;

namespace Intent.Modules.Common.DriftEngine.Reporting
{
    /// <summary>
    /// The engine's run inside the Software Factory. It reads the designers the stock packs check and the Codebase Structure's
    /// Drift Scope, runs the engine over the application's output folder, and adds each finding to its Area of the drift
    /// report (Intent.Common.DriftReporting logs them and writes the report). It only reads code.
    /// </summary>
    internal static class DriftEngineReport
    {
        private const string ScopeArea = "Drift Scope";

        /// <summary>
        /// The designers the engine reads, by the name packs give them. The ids are each designer module's own
        /// (<c>ApiMetadataDesignerExtensions</c>), copied so the engine needs none of those modules installed. A designer
        /// here that no pack or extension reads is reported as unchecked (R7), so the SDK's lack of a list of an
        /// application's designers doesn't hide one.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> DesignerIds = new Dictionary<string, string>
        {
            ["Codebase Structure"] = "0701433c-36c0-4569-b1f4-9204986b587d",
            ["Domain"] = "6ab29b31-27af-4f56-a67c-986d82097d63",
            ["Services"] = "81104ae6-2bc5-4bae-b05a-f987b0372d81",
            ["User Interface"] = "f492faed-0665-4513-9853-5a230721786f"
        };

        // Every stock pack and extension runs; one whose designer isn't installed makes no claims, and a framework's extension
        // reads nothing where its framework is absent (guardrails plan, decision 12: packs are vocabulary, not rules).
        private static readonly string[] StockPacks = { "intent.domain", "intent.services", "intent.ui" };

        /// <summary>
        /// Each Codebase Structure element's folder, relative to the output folder, as Intent resolves its output targets: a
        /// project's Relative Location, and a Visual Studio solution or solution folder, which is no folder of its own. Drift
        /// Scope rows and rule elements are placed on these elements, so their paths must be the real ones, not their names.
        /// </summary>
        internal static IReadOnlyDictionary<string, string> FolderPaths(IEnumerable<IOutputTarget> targets, string output)
        {
            var paths = new Dictionary<string, string>();
            foreach (var target in targets)
            {
                if (string.IsNullOrEmpty(target.Id) || string.IsNullOrEmpty(target.Location) || paths.ContainsKey(target.Id))
                {
                    continue;
                }

                paths[target.Id] = Path.GetRelativePath(output, Path.GetFullPath(target.Location)).Replace('\\', '/');
            }

            return paths;
        }

        /// <summary>
        /// The folder beside the application's <c>.application.config</c> that holds its rule elements' known violations lists,
        /// one per rule (guardrails plan, decision 6). It is committed: the Intent folder's <c>.intent</c>, where the drift
        /// report goes, is git-ignored.
        /// </summary>
        private const string KnownViolationsFolder = "KnownViolations";

        /// <summary>
        /// The folder beside the application's <c>.application.config</c> that holds its rule elements' decision lists: what a
        /// person accepted that a rule reports, with who and when. It is committed, and a run only reads it.
        /// </summary>
        private const string DecisionsFolder = "Decisions";

        /// <summary>Each list's text, by its file name; none when the folder doesn't exist.</summary>
        private static IReadOnlyDictionary<string, string> Lists(string folder) =>
            Directory.Exists(folder)
                ? Directory.EnumerateFiles(folder, "*.json").ToDictionary(x => Path.GetFileName(x), x => File.ReadAllText(x), StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>();

        /// <summary>
        /// The folder as findings name it, from the folder holding the solution's <c>.isln</c>, as the drift report's path is
        /// given (<c>intent/Ordering/KnownViolations</c>): the same on every machine.
        /// </summary>
        internal static string Shown(string solutionRoot, string folder)
        {
            var solution = Path.GetFullPath(solutionRoot).TrimEnd('/', '\\');
            var parent = Path.GetDirectoryName(solution) ?? solution;
            var shown = Path.GetRelativePath(parent, Path.GetFullPath(folder)).Replace('\\', '/');
            return shown == "." ? "" : shown;
        }

        /// <summary>The application's known violations lists' folder, absolute.</summary>
        internal static string KnownViolationsFolderOf(IApplicationConfig config) => Path.Combine(config.DirectoryPath, KnownViolationsFolder);

        /// <summary>The application's decision lists' folder, absolute.</summary>
        internal static string DecisionsFolderOf(IApplicationConfig config) => Path.Combine(config.DirectoryPath, DecisionsFolder);

        /// <summary>The application's output folder, absolute.</summary>
        internal static string OutputFolder(IApplicationConfig config) => Path.GetFullPath(Path.Combine(config.DirectoryPath, config.OutputLocation));

        /// <summary>The Codebase Structure designer's packages the application owns, where its rule elements are.</summary>
        internal static IReadOnlyList<IPackage> CodebaseStructure(IMetadataManager metadata, string applicationId) =>
            metadata.GetDesigner(applicationId, DesignerIds["Codebase Structure"])?.Packages.Where(x => x.ApplicationId == applicationId).ToList() ?? new List<IPackage>();

        /// <param name="context">The drift report's context.</param>
        /// <param name="extensions">The extensions installed modules registered; they run after the stock ones, so theirs win.</param>
        /// <param name="node">Intent Architect's own Node.js, which runs TypeScript's parser.</param>
        public static void Report(IDriftContext context, IReadOnlyList<IDriftExtension> extensions, INodeRunner node)
        {
            var started = Stopwatch.GetTimestamp();
            var application = context.Application;
            var config = application.GetApplicationConfig();
            var output = OutputFolder(config);
            var designers = new Dictionary<string, IReadOnlyList<IPackage>>();
            var references = new Dictionary<string, IReadOnlyList<IPackage>>();
            var stereotypesDefined = new Dictionary<string, IReadOnlySet<string>>();
            var all = StockExtensions.With(node).Concat(extensions).ToList();

            // A module's own designer is read under the name its extension gives it. Packages another application owns are
            // only references: read for what they say, never claimed on.
            var designerIds = DesignerIds.Concat(all.SelectMany(x => x.Designers)).GroupBy(x => x.Key).Select(x => x.Last());
            foreach (var (name, id) in designerIds)
            {
                var designer = application.MetadataManager.GetDesigner(config.Id, id);
                var loaded = designer?.Packages.ToList() ?? new List<IPackage>();
                var packages = loaded.Where(x => x.ApplicationId == config.Id).ToList();
                // What its installed modules let the model state: unmodelled.value asks only for a stereotype the designer has. The
                // SDK's StereotypeDefinitions leaves out every external package, which is where installed modules define theirs, so
                // those are read from the module packages its packages reference. One applied to an element is defined whatever
                // the lists say, and a designer whose lists hold none is left unknown, so a list that misses some never silences the rule.
                var defined = (designer?.StereotypeDefinitions ?? Enumerable.Empty<IStereotypeDefinition>()).Select(x => x.Name)
                    .Concat(ModuleStereotypes(loaded, config, application.GetSolutionConfig().SolutionRootLocation))
                    .ToHashSet(StringComparer.Ordinal);
                if (defined.Count > 0)
                {
                    defined.UnionWith(designer!.Elements.SelectMany(x => x.Stereotypes).Select(x => x.Name));
                    stereotypesDefined[name] = defined;
                }
                if (packages.Count > 0)
                {
                    designers[name] = packages;
                }

                var referenced = loaded.Where(x => x.ApplicationId != config.Id).ToList();
                if (referenced.Count > 0)
                {
                    references[name] = referenced;
                }
            }

            // The solution's other applications, whose designers are loaded only when a design rule asks: a published
            // message's subscribers (guardrails plan, decision 26).
            var designerIdsByName = designerIds.ToDictionary(x => x.Key, x => x.Value);
            var solution = application.GetSolutionConfig().GetApplicationConfigs()
                .Where(x => x.Id != config.Id)
                .Select(other => new SolutionApplication(other.Id, other.Name, Path.GetFullPath(Path.Combine(other.DirectoryPath, other.OutputLocation)),
                    designer => designerIdsByName.TryGetValue(designer, out var id)
                        ? application.MetadataManager.GetDesigner(other.Id, id)?.Packages.Where(x => x.ApplicationId == other.Id).ToList() ?? new List<IPackage>()
                        : new List<IPackage>()))
                .ToList();

            var model = Stopwatch.GetElapsedTime(started);
            var knownFolder = KnownViolationsFolderOf(config);
            var decisionsFolder = DecisionsFolderOf(config);
            RunResult result;
            try
            {
                // The Software Factory's process outlives a run, so the code's read is kept for the next one (KeepCode). The SDK
                // gives an extension no token for the run, so it can't be cancelled until one does.
                result = DriftEngine.Run(new DriftInput(designers, output, StockPacks.Select(x => Pack.Stock(x)).ToList(), all)
                {
                    References = references,
                    FolderPaths = FolderPaths(application.OutputTargets, output),
                    KeepCode = true,
                    CancellationToken = CancellationToken.None,
                    // Each step as it starts, so a long run shows in the log what it is on.
                    Progress = step => Logging.Log.Info($"Drift engine: {step}"),
                    KnownViolations = Lists(knownFolder),
                    KnownViolationsFolder = Shown(application.GetSolutionConfig().SolutionRootLocation, knownFolder),
                    Decisions = Lists(decisionsFolder),
                    DecisionsFolder = Shown(application.GetSolutionConfig().SolutionRootLocation, decisionsFolder),
                    MetadataFolder = Path.Combine(config.DirectoryPath, "Intent.Metadata"),
                    Solution = solution,
                    StereotypesDefined = stereotypesDefined
                });
            }
            catch (Exception e)
            {
                context.Area(ScopeArea).Log(new DriftFinding(DriftCategory.Code, DriftSeverity.Error,
                    $"The drift engine failed, so nothing could be verified: {e.GetType().Name}: {e.Message}", DriftAnchor.Text(ScopeArea)));
                return;
            }

            // Until a Drift Scope says what code to read the check is off. It only warns, and has no Area (which would show as
            // checked): Intent applies none of a failing run's changes.
            if (result.Findings.FirstOrDefault(x => x.Rule == "scope/missing") is { } missing)
            {
                Logging.Log.Warning(missing.Message);
                return;
            }

            // What was checked, so a run with no drift is told apart from one that checked nothing.
            Logging.Log.Info($"Drift engine: checked {result.Claims.Count} claims against {result.Files.Count} files: " +
                $"{result.Claims.Count(x => x.Outcome == "verified")} verified, {result.Claims.Count(x => x.Outcome == "contradicted")} contradicted, " +
                $"{result.Claims.Count(x => x.Outcome == "cantVerify")} can't verify; " +
                $"{result.Links.Select(x => x.Element).Distinct().Count()} elements linked to their code.");

            // Each element's verified code, for View Code and Changes Review. The Software Factory reads the files as they are
            // on disk now, as the engine did, and writes the links after this step.
            foreach (var link in result.Links)
            {
                var path = Path.GetFullPath(Path.Combine(output, link.File));
                if (link.Start is { } start && link.Length is { } length)
                {
                    application.ReportCodeLink(link.Element, path, start, length);
                }
                else
                {
                    application.ReportCodeLink(link.Element, path);
                }
            }
            // A list whose violations were fixed or moved is staged as the run leaves it, for review with the code that fixed them.
            foreach (var (fileName, text) in result.KnownViolations)
            {
                application.ChangeManager.AddChange(Path.Combine(knownFolder, fileName), text);
            }

            var timings = $"Drift engine timings: model {model.TotalMilliseconds:0} ms, " +
                string.Join(", ", result.Timings.Take(result.Timings.Count(x => !x.What.StartsWith("kind ")) + 8)
                    .Select(x => $"{x.What} {x.Milliseconds:0} ms{(x.Count is { } count ? $" ({count})" : "")}"));
            Logging.Log.Info(timings);

            // The report holds only drift: an Area is created by its first finding and declares no categories, so nothing
            // shows as "Clean".
            var areas = new Dictionary<string, IDriftArea>();
            var elements = designers.Values
                .SelectMany(x => x)
                .SelectMany(x => Descendants(x.ChildElements))
                .SelectMany(x => new[] { x }.Concat(DriftEngine.Ends(x)))
                .GroupBy(x => x.Id)
                .ToDictionary(x => x.Key, x => x.First());
            foreach (var finding in result.Findings)
            {
                if (finding.Severity == "info")
                {
                    Logging.Log.Info(finding.Message);
                    continue;
                }

                if (!areas.TryGetValue(finding.Area, out var area))
                {
                    area = areas[finding.Area] = context.Area(finding.Area);
                }

                var claim = result.Claims.FirstOrDefault(x => x.Element == finding.Subject.Element && finding.Rule == $"claim/{x.Kind}");
                var at = claim?.Reading?.At ?? claim?.Reading?.Candidates?.FirstOrDefault();
                var against = (finding.Against ?? Array.Empty<Anchor>()).Select(x => Anchor(x, elements, output))
                    .Append(at == null ? null : DriftAnchor.File(Full(output, at.File), at.Line))
                    .Where(x => x != null)
                    .ToArray();
                area.Log(new DriftFinding(
                    finding.Category switch
                    {
                        "ModelCode" => DriftCategory.ModelCode,
                        "CodeCode" => DriftCategory.CodeCode,
                        _ => DriftCategory.Code
                    },
                    finding.Severity == "warning" ? DriftSeverity.Warning : DriftSeverity.Error,
                    finding.Message,
                    Anchor(finding.Subject, elements, output) ?? DriftAnchor.Text(finding.Area),
                    against)
                {
                    Rule = finding.Rule
                });
            }
        }

        /// <summary>
        /// The stereotypes the external packages a designer's packages reference define: an installed module's package keeps each
        /// definition in its own file under <c>Stereotypes</c>, or inline in its <c>.pkg.config</c>. A reference to a module's
        /// package carries no file location, so it is found in the solution's module cache, in the folder of the version the
        /// application has installed (<c>.cache/modules/&lt;id&gt;.&lt;version&gt;/packages</c>), by its package id. A package that
        /// can't be found or read defines nothing, so the designer stays unknown rather than missing what it defines.
        /// </summary>
        private static IEnumerable<string> ModuleStereotypes(IEnumerable<IPackage> packages, IApplicationConfig config, string solutionFolder)
        {
            var installed = config.Modules.GroupBy(x => x.ModuleId, StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.First().Version, StringComparer.OrdinalIgnoreCase);
            var files = packages.SelectMany(x => x.PackageReferences ?? Enumerable.Empty<IPackageReference>())
                .Where(x => x.IsExternal)
                .Select(x => !string.IsNullOrEmpty(x.FileLocation) && File.Exists(x.FileLocation) ? Path.GetFullPath(x.FileLocation) : CachedPackage(x))
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .SelectMany(file =>
                {
                    var folder = Path.Combine(Path.GetDirectoryName(file)!, "Stereotypes");
                    return Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*.xml").Prepend(file) : new[] { file };
                });
            foreach (var file in files)
            {
                System.Xml.Linq.XDocument document;
                try
                {
                    document = System.Xml.Linq.XDocument.Load(file);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException)
                {
                    continue;
                }

                foreach (var definition in document.Descendants("stereotypeDefinition"))
                {
                    if (((string)definition.Element("name") ?? (string)definition.Attribute("name")) is { Length: > 0 } name)
                    {
                        yield return name;
                    }
                }
            }

            string CachedPackage(IPackageReference reference)
            {
                if (string.IsNullOrEmpty(reference.Module) || !installed.TryGetValue(reference.Module, out var version))
                {
                    return null;
                }

                var root = Path.Combine(solutionFolder, ".cache", "modules", $"{reference.Module}.{version}", "packages");
                if (!Directory.Exists(root))
                {
                    return null;
                }

                foreach (var file in Directory.EnumerateFiles(root, "*.pkg.config", System.IO.SearchOption.AllDirectories))
                {
                    try
                    {
                        if (string.Equals((string)System.Xml.Linq.XDocument.Load(file).Root?.Attribute("id"), reference.PackageId, StringComparison.OrdinalIgnoreCase))
                        {
                            return file;
                        }
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException)
                    {
                    }
                }

                return null;
            }
        }

        /// <summary>A finding's subject: its element (a package isn't one, so a Root Folder is named), file or text.</summary>
        private static DriftAnchor Anchor(Anchor anchor, IReadOnlyDictionary<string, IElement> elements, string output)
        {
            if (anchor.Element != null)
            {
                return elements.TryGetValue(anchor.Element, out var element) ? DriftAnchor.Element(element) : DriftAnchor.Text("Codebase Structure Root Folder");
            }

            if (anchor.File != null)
            {
                return DriftAnchor.File(Full(output, anchor.File), anchor.Line);
            }

            return anchor.Text == null ? null : DriftAnchor.Text(anchor.Text);
        }

        private static string Full(string output, string file) => Path.GetFullPath(Path.Combine(output, file)).Replace('\\', '/');

        private static IEnumerable<IElement> Descendants(IEnumerable<IElement> elements) =>
            elements.SelectMany(x => new[] { x }.Concat(Descendants(x.ChildElements)));
    }
}
