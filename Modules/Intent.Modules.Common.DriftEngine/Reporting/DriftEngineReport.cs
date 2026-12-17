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
using Sdk = Intent.Engine.Drift;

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
        /// The folder beside the application's <c>.application.config</c> holding its Suppression Files, one per rule, which the
        /// Software Factory reads and writes (<see cref="IDriftContext.GetSuppressionFiles"/>). Findings name it for whoever adds an entry.
        /// </summary>
        private const string SuppressionsFolder = "Suppressions";

        /// <summary>
        /// The folder as findings name it, from the folder holding the solution's <c>.isln</c>, as the drift report's path is
        /// given (<c>intent/Ordering/Suppressions</c>): the same on every machine.
        /// </summary>
        internal static string Shown(string solutionRoot, string folder)
        {
            var solution = Path.GetFullPath(solutionRoot).TrimEnd('/', '\\');
            var parent = Path.GetDirectoryName(solution) ?? solution;
            var shown = Path.GetRelativePath(parent, Path.GetFullPath(folder)).Replace('\\', '/');
            return shown == "." ? "" : shown;
        }

        /// <summary>The application's Suppression Files' folder, absolute.</summary>
        internal static string SuppressionsFolderOf(IApplicationConfig config) => Path.Combine(config.DirectoryPath, SuppressionsFolder);

        /// <summary>The host's Suppression Files as the engine reads them: the same entries, in the same order, with their lines.</summary>
        internal static IReadOnlyList<SuppressionFile> SuppressionFiles(IEnumerable<Sdk.DriftSuppressionFile> files) =>
            files.Select(file => new SuppressionFile(file.Name, file.Entries.Select(x => new SuppressionEntry(Kind(x.Kind), x.Rule, x.File, x.Key)
            {
                Member = x.Member,
                Description = x.Description,
                Reason = x.Reason,
                ReviewBy = x.ReviewBy,
                Line = x.Line
            }).ToList(), file.Error)).ToList();

        /// <summary>A rewrite as the host saves it: each entry as it was read, less its line.</summary>
        internal static IReadOnlyList<Sdk.DriftSuppressionEntry> SdkEntries(IEnumerable<SuppressionEntry> entries) =>
            entries.Select(x => new Sdk.DriftSuppressionEntry(Kind(x.Kind), x.Rule, x.File, x.Key)
            {
                Member = string.IsNullOrEmpty(x.Member) ? null : x.Member,
                Description = x.Description,
                Reason = x.Reason,
                ReviewBy = x.ReviewBy
            }).ToList();

        private static SuppressionKind Kind(Sdk.DriftSuppressionKind kind) => kind switch
        {
            Sdk.DriftSuppressionKind.KnownViolation => SuppressionKind.KnownViolation,
            Sdk.DriftSuppressionKind.RuleException => SuppressionKind.RuleException,
            Sdk.DriftSuppressionKind.Approval => SuppressionKind.Approval,
            Sdk.DriftSuppressionKind.WarnOnly => SuppressionKind.WarnOnly,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

        private static Sdk.DriftSuppressionKind Kind(SuppressionKind kind) => kind switch
        {
            SuppressionKind.KnownViolation => Sdk.DriftSuppressionKind.KnownViolation,
            SuppressionKind.RuleException => Sdk.DriftSuppressionKind.RuleException,
            SuppressionKind.Approval => Sdk.DriftSuppressionKind.Approval,
            SuppressionKind.WarnOnly => Sdk.DriftSuppressionKind.WarnOnly,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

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
            // only references: read for what they say, never claimed on. Intent gives a designer only its own packages, so in a
            // run the engine finds them through what the model points into (DriftEngine.References).
            var designerIds = DesignerIds.Concat(all.SelectMany(x => x.Designers)).GroupBy(x => x.Key).Select(x => x.Last());
            // The module packages every designer's packages reference are found and read once for the run (ModuleStereotypes).
            var modulePackages = new ModulePackages(config, application.GetSolutionConfig().SolutionRootLocation);
            var stereotypesTime = TimeSpan.Zero;
            foreach (var (name, id) in designerIds)
            {
                var designer = application.MetadataManager.GetDesigner(config.Id, id);
                var loaded = designer?.Packages.ToList() ?? new List<IPackage>();
                var packages = loaded.Where(x => x.ApplicationId == config.Id).ToList();
                // What its installed modules let the model state: unmodelled.value asks only for a stereotype the designer has. The
                // SDK's StereotypeDefinitions leaves out every external package, which is where installed modules define theirs, so
                // those are read from the module packages its packages reference. One applied to an element is defined whatever
                // the lists say, and a designer whose lists hold none is left unknown, so a list that misses some never silences the rule.
                var stereotypesStarted = Stopwatch.GetTimestamp();
                var defined = (designer?.StereotypeDefinitions ?? Enumerable.Empty<IStereotypeDefinition>()).Select(x => x.Name)
                    .Concat(modulePackages.Stereotypes(loaded))
                    .ToHashSet(StringComparer.Ordinal);
                if (defined.Count > 0)
                {
                    defined.UnionWith(designer!.Elements.SelectMany(x => x.Stereotypes).Select(x => x.Name));
                    stereotypesDefined[name] = defined;
                }

                stereotypesTime += Stopwatch.GetElapsedTime(stereotypesStarted);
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
            var suppressionsFolder = SuppressionsFolderOf(config);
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
                    Suppressions = SuppressionFiles(context.GetSuppressionFiles()),
                    SuppressionsFolder = Shown(application.GetSolutionConfig().SolutionRootLocation, suppressionsFolder),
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
            // A file whose known violations were fixed or moved goes back to the host, which stages it for review with the code.
            foreach (var (fileName, entries) in result.Suppressions)
            {
                context.SaveSuppressionFile(fileName, SdkEntries(entries));
            }

            var timings = $"Drift engine timings: model {model.TotalMilliseconds:0} ms (stereotypes {stereotypesTime.TotalMilliseconds:0} ms), " +
                string.Join(", ", result.Timings.Take(result.Timings.Count(x => !x.What.StartsWith("kind ")) + 8)
                    .Select(x => $"{x.What} {x.Milliseconds:0} ms{(x.Count is { } count ? $" ({count})" : "")}"));
            Logging.Log.Info(timings);

            var elements = Elements(designers);
            Log(context, result, elements, output);
            Declare(context, result, elements, output, suppressionsFolder);
        }

        /// <summary>Every element of the designers the run read, and each association end, by id.</summary>
        internal static IReadOnlyDictionary<string, IElement> Elements(IReadOnlyDictionary<string, IReadOnlyList<IPackage>> designers) =>
            designers.Values
                .SelectMany(x => x)
                .SelectMany(x => Descendants(x.ChildElements))
                .SelectMany(x => new[] { x }.Concat(DriftEngine.Ends(x)))
                .GroupBy(x => x.Id)
                .ToDictionary(x => x.Key, x => x.First());

        /// <summary>
        /// Adds each finding to its Area of the report, with the rule it breaks, the line of code it is at, and the Layers it
        /// crosses; an info finding goes to the log.
        /// </summary>
        internal static void Log(IDriftContext context, RunResult result, IReadOnlyDictionary<string, IElement> elements, string output)
        {
            // The report holds only drift: an Area is created by its first finding and declares no categories, so nothing
            // shows as "Clean".
            var areas = new Dictionary<string, IDriftArea>();
            var lines = new CodeLines(output);
            // Each claim by its element and its finding's rule, the first of each: a scan of every claim for every finding took
            // seconds of a run with thousands of findings.
            var claimsByRule = new Dictionary<(string Element, string Rule), Claim>();
            foreach (var claim in result.Claims.Where(x => x.Element != null))
            {
                claimsByRule.TryAdd((claim.Element, $"claim/{claim.Kind}"), claim);
            }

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

                var subject = finding.Subject.Element != null && claimsByRule.TryGetValue((finding.Subject.Element, finding.Rule), out var found) ? found : null;
                var at = subject?.Reading?.At ?? subject?.Reading?.Candidates?.FirstOrDefault();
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
                    Rule = finding.Rule,
                    RuleId = finding.RuleId,
                    CodeLine = finding.CodeLine ?? (at == null ? null : lines.Of(at.File, at.Line)),
                    FromArea = finding.FromLayer,
                    ToArea = finding.ToLayer,
                    AcceptWith = finding.AcceptWith == null ? null : SdkEntries([finding.AcceptWith])[0],
                    SuppressionFile = finding.SuppressionFile
                });
            }
        }

        /// <summary>
        /// Declares what the run checked, whether or not anything broke it: each rule, with its Theme and Reason, defined by its
        /// element; each Layer as an area of the code; each known violation, Rule Exception and approval as a suppression; each
        /// Drift Scope Out row's code as left out; and the stack and architecture style. A Suppression File's entry is recorded at
        /// its line of the file, with no who or when: the host gives those from its Decision Log.
        /// </summary>
        /// <param name="suppressionsFolder">The Suppression Files' folder, absolute.</param>
        internal static void Declare(IDriftContext context, RunResult result, IReadOnlyDictionary<string, IElement> elements, string output, string suppressionsFolder)
        {
            var layers = result.Layers.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
            foreach (var rule in result.Rules)
            {
                context.DeclareRule(new DriftRule(rule.Id, rule.Name, rule.RuleType)
                {
                    Theme = rule.Theme,
                    Reason = rule.Reason,
                    AreaId = layers.Contains(rule.Id) ? rule.Id : null,
                    DefinedBy = rule.Element == null ? null : DriftAnchor.Element(rule.Element)
                });
            }

            foreach (var layer in result.Layers)
            {
                var area = new DriftCodeArea(layer.Id, layer.Name) { Role = layer.Role, ParentId = layer.ParentId, Path = Full(output, layer.Folder) };
                foreach (var id in layer.MayUse)
                {
                    area.MayUse.Add(id);
                }

                context.DeclareCodeArea(area);
            }

            // A known violation covers what the finding it accepts is about, so the Drift tab matches the two.
            foreach (var entry in result.KnownViolationEntries)
            {
                context.Suppress(new DriftSuppression(DriftSuppressionKind.KnownViolation, entry.RuleId,
                    Anchor(entry.Covers, elements, output) ?? DriftAnchor.Text(entry.Violation.Key),
                    DriftAnchor.File(Full(suppressionsFolder, entry.ListFile), entry.Line))
                {
                    Code = entry.Code == null ? null : DriftAnchor.File(Full(output, entry.Code.File), entry.Code.Line),
                    CodeLine = entry.CodeLine,
                    Message = entry.Message,
                    Reason = entry.Violation.Reason,
                    ReviewBy = entry.Violation.ReviewBy,
                    MatchesViolation = entry.MatchesViolation
                });
            }

            foreach (var exception in result.RuleExceptions)
            {
                context.Suppress(new DriftSuppression(DriftSuppressionKind.RuleException, exception.RuleId, DriftAnchor.Text(string.Join(", ", exception.Entries)),
                    elements.TryGetValue(exception.ElementId, out var element) ? DriftAnchor.Element(element) : DriftAnchor.Text(exception.ElementId))
                {
                    Reason = exception.Reason
                });
            }

            foreach (var approval in result.Approvals)
            {
                context.Suppress(new DriftSuppression(DriftSuppressionKind.Approval, approval.RuleId,
                    approval.Approval.File.Length > 0 ? DriftAnchor.File(Full(output, approval.Approval.File)) : DriftAnchor.Text(approval.Approval.Key),
                    DriftAnchor.File(Full(suppressionsFolder, approval.ListFile), approval.Line))
                {
                    Message = approval.Approval.Description,
                    Reason = approval.Approval.Reason,
                    ReviewBy = approval.Approval.ReviewBy
                });
            }

            foreach (var left in result.LeftOut)
            {
                context.LeaveOut(Full(output, left.Path), left.Reason);
            }

            if (result.ThemeOrder.Count > 0)
            {
                context.ThemeOrder(result.ThemeOrder.ToArray());
            }

            var stack = string.Join(", ", result.Languages.Select(x => x.Title));
            if (stack.Length > 0 || result.ArchitectureStyle != null)
            {
                context.Describe(stack.Length > 0 ? stack : null, result.ArchitectureStyle);
            }
        }

        /// <summary>
        /// The stereotypes the external packages a designer's packages reference define (<see cref="Stereotypes"/>), for one run.
        /// Every designer's packages, and each package of a designer, reference the same module packages, so each reference is
        /// resolved once, each module's cached packages are read for their ids once, and each file's definitions are read once:
        /// resolving every reference of every package by reading its module's package files again made reading the model slow
        /// on a solution with many packages.
        /// </summary>
        private sealed class ModulePackages
        {
            private readonly string _solutionFolder;
            private readonly Dictionary<string, string> _installed;
            private readonly Dictionary<(string Module, string PackageId, string FileLocation), string> _resolved = new();
            private readonly Dictionary<string, Dictionary<string, string>> _byModule = new(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, IReadOnlyList<string>> _defined = new(StringComparer.OrdinalIgnoreCase);

            public ModulePackages(IApplicationConfig config, string solutionFolder)
            {
                _solutionFolder = solutionFolder;
                _installed = config.Modules.GroupBy(x => x.ModuleId, StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.First().Version, StringComparer.OrdinalIgnoreCase);
            }

            /// <summary>
            /// The stereotypes the external packages these packages reference define: an installed module's package keeps each
            /// definition in its own file under <c>Stereotypes</c>, or inline in its <c>.pkg.config</c>. A reference to a module's
            /// package carries no file location, so it is found in the solution's module cache, in the folder of the version the
            /// application has installed (<c>.cache/modules/&lt;id&gt;.&lt;version&gt;/packages</c>), by its package id. A package that
            /// can't be found or read defines nothing, so the designer stays unknown rather than missing what it defines.
            /// </summary>
            public IEnumerable<string> Stereotypes(IEnumerable<IPackage> packages) =>
                packages.SelectMany(x => x.PackageReferences ?? Enumerable.Empty<IPackageReference>())
                    .Where(x => x.IsExternal)
                    .Select(x => (x.Module ?? "", x.PackageId ?? "", x.FileLocation ?? ""))
                    .Distinct()
                    .Select(Resolve)
                    .OfType<string>()
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .SelectMany(file =>
                    {
                        var folder = Path.Combine(Path.GetDirectoryName(file)!, "Stereotypes");
                        return Directory.Exists(folder) ? Directory.EnumerateFiles(folder, "*.xml").Prepend(file) : new[] { file };
                    })
                    .SelectMany(Defined);

            private string Resolve((string Module, string PackageId, string FileLocation) reference)
            {
                if (!_resolved.TryGetValue(reference, out var file))
                {
                    _resolved[reference] = file = reference.FileLocation.Length > 0 && File.Exists(reference.FileLocation)
                        ? Path.GetFullPath(reference.FileLocation)
                        : CachedPackage(reference.Module, reference.PackageId);
                }

                return file;
            }

            private string CachedPackage(string module, string packageId)
            {
                if (module.Length == 0 || !_installed.TryGetValue(module, out var version))
                {
                    return null;
                }

                if (!_byModule.TryGetValue(module, out var files))
                {
                    _byModule[module] = files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    var root = Path.Combine(_solutionFolder, ".cache", "modules", $"{module}.{version}", "packages");
                    if (Directory.Exists(root))
                    {
                        foreach (var file in Directory.EnumerateFiles(root, "*.pkg.config", System.IO.SearchOption.AllDirectories))
                        {
                            try
                            {
                                // The first file of an id is the one a search by id finds.
                                if ((string)System.Xml.Linq.XDocument.Load(file).Root?.Attribute("id") is { } id && !files.ContainsKey(id))
                                {
                                    files[id] = file;
                                }
                            }
                            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException)
                            {
                            }
                        }
                    }
                }

                return files.TryGetValue(packageId, out var found) ? found : null;
            }

            private IReadOnlyList<string> Defined(string file)
            {
                if (_defined.TryGetValue(file, out var known))
                {
                    return known;
                }

                var names = new List<string>();
                try
                {
                    foreach (var definition in System.Xml.Linq.XDocument.Load(file).Descendants("stereotypeDefinition"))
                    {
                        if (((string)definition.Element("name") ?? (string)definition.Attribute("name")) is { Length: > 0 } name)
                        {
                            names.Add(name);
                        }
                    }
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Xml.XmlException)
                {
                }

                return _defined[file] = names;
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
