using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using Intent.Common.DriftEngine.Api;
using Intent.Modules.Common.DriftEngine.Scope;
using Intent.Modules.Common.Types.Api;
using Intent.Persistence.V2;

namespace Intent.Modules.Common.DriftEngine.Migrations
{
    /// <summary>
    /// Turns a Root Folder's Drift Check stereotype, which 2.0 no longer reads, into rule elements placed where they apply
    /// (guardrails plan, decisions 2, 4, 5 and 11), so an application that has one from 1.x, set up by hand or written by
    /// Common.Drift 2.0's move onto the engine, gets the findings it got before:
    /// <list type="bullet">
    /// <item>Each line of an Opt-in Rules row's Glob is a path: its rule goes on the most specific Codebase Structure element
    /// that path names, a project or a folder, found by name, with any folder the model lacks added. It goes in that element's
    /// Guardrails element, added if it has none, and chooses the row's rule in its What; rows on one element with one Filter
    /// are one rule. What follows the path (<c>**/*.cs</c>) is its Filter.</item>
    /// <item>A <c>!</c> line is a <c>!</c> line in the Filter of the rule above it: <c>!src/Ordering.Domain/Events/**</c> under
    /// <c>src/Ordering.Domain/**</c> is <c>!Events/**</c> in the Ordering.Domain rule's Filter.</item>
    /// <item>An Exceptions row becomes a Rule Exception under the rule whose folder holds the code it names: where a type is
    /// declared, read by the engine's languages, or where a glob points. An entry that can't be placed goes under every rule
    /// that turns its rule on, since a Drift Check exception applied wherever its rule ran.</item>
    /// <item>A <c>scope/unread</c> exception becomes a Drift Scope Out row, which is how an unread file is excused now.</item>
    /// <item>Severity Overrides are dropped, as there are none any more (decision 4).</item>
    /// <item>A module's own opt-in rule is turned on by an element of the rule type its module offers, which the conversion
    /// can't know, so its rows are left to the developer.</item>
    /// </list>
    /// Everything added, dropped or left is logged. Only a Root Folder's Drift Check was ever read, so only those are converted;
    /// one anywhere else stays, and the engine reports it (<c>config/driftCheck</c>). It works through Intent.Persistence.SDK's
    /// V2 interfaces, except for the item lists they lack (<see cref="ItemList"/>).
    /// </summary>
    internal static class DriftCheckConversion
    {
        public const string CodebaseStructureDesignerId = "0701433c-36c0-4569-b1f4-9204986b587d";

        /// <summary>The rule the engine reports an in-scope file nothing reads under.</summary>
        public const string UnreadRule = "scope/unread";

        private const string PackageId = "b4107910-4d30-42b3-a453-ccbfda74f7cc";
        private const string PackageName = "Intent.Common.DriftEngine";

        private static readonly JsonSerializerOptions DisplayOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        /// <summary>
        /// The opt-in rules a Must Be Modelled rule chooses, by their rule id, in the order its What offers them (the engine's
        /// <c>DriftEngine.WhatChoices</c>, which <c>DriftCheckConversionTests</c> checks this against). An index, an endpoint
        /// and a region are parts of a modelled element, so Members turns their rules on.
        /// </summary>
        public static readonly IReadOnlyList<(string Rule, string Choice)> WhatChoices = new[]
        {
            ("optin/unmodelled.file", "Files"),
            ("optin/unmodelled.type", "Types"),
            ("optin/unmodelled.member", "Members"),
            ("optin/unmodelled.interaction", "Interactions"),
            ("optin/unmodelled.exposed", "Exposed types"),
            ("optin/unmodelled.value", "Values"),
            ("optin/unmodelled.index", "Members"),
            ("optin/unmodelled.endpoint", "Members"),
            ("optin/unmodelled.region", "Members")
        };

        /// <summary>1.x's Drift Check stereotype and its rows, whose definitions 2.0 removed.</summary>
        public static class DriftCheck
        {
            public const string DefinitionId = "baf16c68-1491-4c76-97ad-be1f3f4661ce";
            public const string OptInRules = "9917fe75-64c5-40ee-aa31-839289e3d343";
            public const string Exceptions = "dee85862-1e0a-422c-8bae-a2f8527bdb4b";
            public const string SeverityOverrides = "27f962ba-78a3-466b-98f5-fe796882639b";
            public const string OptInRule = "8648e3bd-177b-4fc4-908d-96cc4ccd2009";
            public const string OptInRuleRule = "84edffe8-0350-41e1-ac94-e030a296be1f";
            public const string OptInRuleGlob = "e715431b-d4c1-4400-96a6-84277257ca56";
            public const string OptInRuleDescription = "5800fa36-431a-4d45-9beb-016d07b5ab9f";
            public const string Exception = "890d0cac-4620-452c-a5de-8d569c367e8e";
            public const string ExceptionRule = "24c16665-0876-4132-bc00-b04a579e2c20";
            public const string ExceptionMatch = "6340b854-4902-45bf-bfd5-f544e431d603";
            public const string ExceptionReason = "b0388494-399d-4f06-9280-075bc6e3afee";
            public const string Override = "923a39c2-7398-4f5a-b183-a9623694df82";
            public const string OverrideRule = "23b2bf16-e3f0-4090-8c42-283a88b48d7a";
            public const string OverrideSeverity = "24696574-1ac5-4137-b08f-385e266db4cd";
            public const string OverrideReason = "5595963c-677a-47af-a147-d7929febb594";
        }

        public static class MustBeModelled
        {
            public const string Name = "Must Be Modelled";
            public const string TypeId = "1c186abb-5e74-4f84-baba-827bbb30f13d";
            public const string DefinitionId = "e8be7bdb-c99f-444e-ae06-7952353911be";
            public const string What = "aef70bc2-4294-4f9a-a586-424f89ee75b8";
            public const string Filter = "4060c106-a4ec-431a-a1c7-dc49dd074109";
            public const string Reason = "565663e9-44ac-4f17-ae3f-057be72883a8";
        }

        public static class RuleException
        {
            public const string Name = "Rule Exception";
            public const string TypeId = "008d7312-54f2-4cd5-afe1-cb4cbdebe38c";
            public const string DefinitionId = "7d8c1ff1-9d74-4fd4-ad10-eb26f2d69c42";
            public const string Match = "c0e04a50-b9e3-485f-a9fa-027fd3ab7773";
            public const string Reason = "5519e915-b96f-4b82-a37e-a5094938363d";
        }

        public static class DriftScope
        {
            public const string Name = "Drift Scope";
            public const string DefinitionId = "857eba81-5138-429c-a97c-2f4b613e8d8c";
            public const string Entries = "ea62db2f-b013-4ace-ac18-4233ca8bb4cb";
            public const string EntryName = "Drift Scope Entry";
            public const string Entry = "fe20f2d9-4d95-44c8-96cb-9b129d9e56a5";
            public const string EntryGlob = "1b5d6529-dc3f-46e1-8c84-ba216f986bcf";
            public const string EntryTypes = "3c11fc6d-e0f1-4749-88c1-e3145d347c40";
            public const string EntryScope = "34ebee0c-b472-4179-a5d1-f95bf154db78";
            public const string EntryReason = "cc06fdd0-1072-4601-8cc2-323e9b8fbe79";
        }

        /// <summary>A rule the conversion wrote: its element, its folder under the output folder, its Filter, and the rule ids it chooses.</summary>
        private sealed record PlacedRule(IElementPersistable Element, string Path, string Filter, HashSet<string> Rules)
        {
            /// <summary>Whether the rule's Filter, relative to its folder, takes a path under it, as the engine reads it (<c>RuleElement.Covers</c>).</summary>
            public bool Takes(string path) =>
                path.Length <= Path.Length || GlobLine.Matches(GlobLine.Of(Filter), Path.Length == 0 ? path : path[(Path.Length + 1)..]);
        }

        /// <summary>
        /// A Codebase Structure element a path names (null for the Root Folder), with that path. It is the same node by the
        /// element's id: the persistence API wraps an element anew on each read.
        /// </summary>
        private sealed record Node(IElementPersistable Element, string Path)
        {
            public bool Equals(Node other) => other is not null && other.Element?.Id == Element?.Id;

            public override int GetHashCode() => Element?.Id?.GetHashCode() ?? 0;
        }

        /// <summary>Converts the Drift Check of each Codebase Structure package the application owns, saving each package it changes.</summary>
        /// <param name="codeRoot">The application's output folder, whose code says where an exception's type is declared; null not to read it.</param>
        /// <returns>Whether anything changed.</returns>
        public static bool Convert(IApplicationPersistable application, string codeRoot, ICollection<string> log)
        {
            var designer = application.TryGetDesigner(CodebaseStructureDesignerId);
            if (designer == null)
            {
                return false;
            }

            var changed = false;
            foreach (var package in designer.GetPackages(false, false).Where(x => string.Equals(x.ApplicationId, application.Id, StringComparison.OrdinalIgnoreCase)).ToList())
            {
                if (Convert(package, codeRoot, log))
                {
                    package.Save();
                    changed = true;
                }
            }

            return changed;
        }

        /// <returns>Whether the package held a Drift Check, which is now gone. Nothing is saved here.</returns>
        internal static bool Convert(IPackageModelPersistable package, string codeRoot, ICollection<string> log)
        {
            var check = package.Stereotypes.FirstOrDefault(x => x.DefinitionId == DriftCheck.DefinitionId);
            if (check == null)
            {
                return false;
            }

            var rules = PlaceRules(package, check, log);
            WriteExceptions(package, check, rules, codeRoot, log);

            foreach (var row in Rows(check, DriftCheck.SeverityOverrides, "Severity Overrides"))
            {
                log.Add($"Warning: dropped the Drift Check's Severity Override of `{row.Value(DriftCheck.OverrideRule, "Rule")}` to {row.Value(DriftCheck.OverrideSeverity, "Severity") ?? "no severity"} " +
                        $"({row.Value(DriftCheck.OverrideReason, "Reason") ?? "no reason"}): rules have no severity overrides now, so a finding it lowered to a warning is an error again. " +
                        "Fix the code, or add an exception with a reason to the rule that reports it.");
            }

            package.Stereotypes.Remove(check);
            log.Add($"Removed the Drift Check stereotype from {package.Name}.");
            return true;
        }

        /// <summary>The Opt-in Rules rows as Must Be Modelled rules on the elements their Globs name.</summary>
        private static List<PlacedRule> PlaceRules(IPackageModelPersistable package, IStereotypePersistable check, ICollection<string> log)
        {
            // What each element gets: its Filter lines and the rule ids. One rule per element and Filter.
            var placements = new List<(Node Node, string Filter, HashSet<string> Rules)>();
            foreach (var row in Rows(check, DriftCheck.OptInRules, "Opt-in Rules"))
            {
                var rule = row.Value(DriftCheck.OptInRuleRule, "Rule");
                var lines = Lines(row.Value(DriftCheck.OptInRuleGlob, "Glob"));
                if (rule == null || WhatChoices.All(x => x.Rule != rule))
                {
                    log.Add($"Warning: the Drift Check's opt-in rule `{rule}` over {(lines.Count == 0 ? "every file in scope" : string.Join(", ", lines))} isn't the drift engine's own, so it wasn't carried over. " +
                            "Turn it on again with the rule element its module offers on the folder's New menu, and give it the exceptions logged for it.");
                    continue;
                }

                foreach (var placement in Place(package, lines, log))
                {
                    var same = placements.FindIndex(x => x.Node == placement.Node && x.Filter == placement.Filter);
                    if (same >= 0)
                    {
                        placements[same].Rules.Add(rule);
                    }
                    else
                    {
                        placements.Add((placement.Node, placement.Filter, new HashSet<string>(StringComparer.Ordinal) { rule }));
                    }
                }
            }

            var rules = new List<PlacedRule>();
            foreach (var (node, filter, chosen) in placements)
            {
                // A place holds its rules in its one Guardrails element, so a rule is named for what it is, not for the place.
                var places = node.Element == null ? TopLevel(package) : Children(package, node.Element);
                var holder = places.FirstOrDefault(x => x.SpecializationTypeId == GuardrailsModel.SpecializationTypeId)
                             ?? AddElement(package, GuardrailsModel.SpecializationTypeId, GuardrailsModel.SpecializationType, GuardrailsModel.SpecializationType, node.Element?.Id ?? package.Id);
                var name = Unique(MustBeModelled.Name, new HashSet<string>(Children(package, holder).Select(x => x.Name).Where(x => x != null), StringComparer.OrdinalIgnoreCase));
                var choices = WhatChoices.Where(x => chosen.Contains(x.Rule)).Select(x => x.Choice).Distinct().ToArray();
                var element = AddElement(package, MustBeModelled.TypeId, MustBeModelled.Name, name, holder.Id);
                AddStereotype(element.Stereotypes, MustBeModelled.DefinitionId, MustBeModelled.Name,
                    (MustBeModelled.What, "What", JsonSerializer.Serialize(choices, DisplayOptions)),
                    (MustBeModelled.Filter, "Filter", filter.Length == 0 ? null : filter));
                rules.Add(new PlacedRule(element, node.Path, filter, chosen));
                log.Add($"Must Be Modelled rule on {Where(node, package)}: {string.Join(", ", choices)}{(filter.Length == 0 ? "" : $", Filter {filter.Replace("\n", ", ")}")}.");
            }

            return rules;
        }

        /// <summary>
        /// Where one row's Glob lines put its rule: each include line's element with what follows its path as Filter, and each
        /// <c>!</c> line under one of them as a <c>!</c> line in that rule's Filter, relative to its element. A <c>!</c> line
        /// names no element, so it adds none. No lines is every file in scope: the Root Folder.
        /// </summary>
        private static IEnumerable<(Node Node, string Filter)> Place(IPackageModelPersistable package, IReadOnlyList<string> lines, ICollection<string> log)
        {
            var includes = new List<(Node Node, string Remainder)>();
            var excludes = new List<(string Path, string Remainder, string Line)>();
            foreach (var line in lines.Count == 0 ? new[] { "**" } : lines)
            {
                if (line.StartsWith('!'))
                {
                    var (path, remainder) = Split(line[1..].Trim());
                    excludes.Add((string.Join("/", path), remainder, line));
                }
                else
                {
                    includes.Add(Resolve(package, line, log));
                }
            }

            foreach (var group in includes.GroupBy(x => x.Node))
            {
                var node = group.Key;
                var whole = group.Any(x => x.Remainder == null);
                var filter = whole ? new List<string>() : group.Select(x => x.Remainder).Distinct(StringComparer.Ordinal).ToList();
                var left = excludes.Where(x => Under(x.Path, node.Path)).Select(x => "!" + Relative(x.Path, node.Path) + (x.Remainder ?? "**")).ToList();

                // A Filter of only `!` lines would take nothing, so a whole folder's starts with `**`.
                yield return (node, string.Join("\n", left.Count > 0 && whole ? new[] { "**" }.Concat(left) : filter.Concat(left)));
            }

            foreach (var exclude in excludes.Where(x => includes.All(i => !Under(x.Path, i.Node.Path))))
            {
                log.Add($"Left out the Glob line `{exclude.Line}`: it leaves out code its row never took in.");
            }
        }

        /// <summary>
        /// A Glob line's path, as its segments up to the first with a wildcard, and what follows it (null when the line takes the
        /// whole folder). A line with no wildcard names a file, so its folder is the path.
        /// </summary>
        private static (string[] Path, string Remainder) Split(string pattern)
        {
            var segments = pattern.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var literal = segments.TakeWhile(x => x.IndexOfAny(new[] { '*', '?', '[', '{' }) < 0).Count();
            if (literal == segments.Length && literal > 0)
            {
                literal--;
            }

            var rest = literal == segments.Length ? null : string.Join("/", segments.Skip(literal));
            return (segments.Take(literal).ToArray(), rest == "**" ? null : rest);
        }

        /// <summary>
        /// The element a Glob line's path names (<see cref="Split"/>), and what follows the path. The first segment is the nearest
        /// element of its name, so a solution or solution folder above the projects is passed over; each further segment is a child
        /// of its name, added as a Folder when the model has none. A first segment two elements share at the same depth leaves the
        /// line as a Filter on the Root Folder.
        /// </summary>
        private static (Node Node, string Remainder) Resolve(IPackageModelPersistable package, string pattern, ICollection<string> log)
        {
            var (segments, rest) = Split(pattern);
            var literal = segments.Length;
            var root = new Node(null, "");
            if (literal == 0)
            {
                return (root, rest);
            }

            var first = Nearest(package, segments[0]);
            if (first.Count > 1)
            {
                log.Add($"Warning: `{segments[0]}` names {first.Count} elements of the Codebase Structure, so `{pattern}` stays a Filter on the Root Folder.");
                return (root, pattern);
            }

            var node = first.Count == 1 ? new Node(first[0], segments[0]) : new Node(AddFolder(package, segments[0], package.Id, log, segments[0]), segments[0]);
            for (var i = 1; i < literal; i++)
            {
                var path = $"{node.Path}/{segments[i]}";
                var child = Children(package, node.Element).FirstOrDefault(x => IsStructure(x) && string.Equals(x.Name, segments[i], StringComparison.OrdinalIgnoreCase));
                node = new Node(child ?? AddFolder(package, segments[i], node.Element.Id, log, path), path);
            }

            return (node, rest);
        }

        /// <summary>The elements of a name nearest the top, breadth first, passing over elements of other names.</summary>
        private static List<IElementPersistable> Nearest(IPackageModelPersistable package, string name)
        {
            var level = TopLevel(package).Where(IsStructure).ToList();
            while (level.Count > 0)
            {
                var named = level.Where(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
                if (named.Count > 0)
                {
                    return named;
                }

                level = level.SelectMany(x => Children(package, x).Where(IsStructure)).ToList();
            }

            return new List<IElementPersistable>();
        }

        /// <summary>The package's elements under no other: those directly in the Root Folder.</summary>
        private static List<IElementPersistable> TopLevel(IPackageModelPersistable package)
        {
            var ids = new HashSet<string>(package.Classes.Select(x => x.Id), StringComparer.OrdinalIgnoreCase);
            return package.Classes.Where(x => x.ParentFolderId == null || !ids.Contains(x.ParentFolderId)).ToList();
        }

        /// <summary>
        /// An element's children: its own child elements, and the package's elements filed under it by their parent id, as a
        /// project is under its solution folder.
        /// </summary>
        private static List<IElementPersistable> Children(IPackageModelPersistable package, IElementPersistable element) =>
            element.ChildElements.Concat(package.Classes.Where(x => string.Equals(x.ParentFolderId, element.Id, StringComparison.OrdinalIgnoreCase))).ToList();

        /// <summary>An element a path can pass through: not a rule, an exception or the Guardrails element holding them.</summary>
        private static bool IsStructure(IElementPersistable element) =>
            element.SpecializationTypeId != MustBeModelled.TypeId && element.SpecializationTypeId != RuleException.TypeId
            && element.SpecializationTypeId != GuardrailsModel.SpecializationTypeId;

        private static IElementPersistable AddFolder(IPackageModelPersistable package, string name, string parentId, ICollection<string> log, string path)
        {
            log.Add($"Added the Folder {path} to the Codebase Structure, to place a rule on it.");
            return AddElement(package, FolderModel.SpecializationTypeId, FolderModel.SpecializationType, name, parentId);
        }

        private static bool Under(string path, string folder) =>
            folder.Length == 0 || string.Equals(path, folder, StringComparison.OrdinalIgnoreCase) || path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);

        /// <summary>A path below a folder, relative to it, ending in <c>/</c>; empty for the folder itself.</summary>
        private static string Relative(string path, string folder) =>
            string.Equals(path, folder, StringComparison.OrdinalIgnoreCase) ? "" : (folder.Length == 0 ? path : path[(folder.Length + 1)..]) + "/";

        private static string Where(Node node, IPackageModelPersistable package) => node.Element == null ? $"the Root Folder {package.Name}" : node.Path;

        private static void WriteExceptions(IPackageModelPersistable package, IStereotypePersistable check, List<PlacedRule> rules, string codeRoot, ICollection<string> log)
        {
            DeclaringCode code = null;
            var read = false;
            foreach (var row in Rows(check, DriftCheck.Exceptions, "Exceptions"))
            {
                var rule = row.Value(DriftCheck.ExceptionRule, "Rule");
                var entries = Lines(row.Value(DriftCheck.ExceptionMatch, "Match"));
                var reason = row.Value(DriftCheck.ExceptionReason, "Reason");
                if (entries.Count == 0)
                {
                    log.Add($"Left out the Drift Check's exception for `{rule}` with no Match ({reason ?? "no reason"}): it excepted nothing.");
                    continue;
                }

                if (rule == UnreadRule)
                {
                    AddOutRow(package, string.Join("\n", entries), reason);
                    log.Add($"Drift Scope Out row on {package.Name} for {string.Join(", ", entries)} ({reason ?? "no reason"}), from the Drift Check's {UnreadRule} exception.");
                    continue;
                }

                if (rule == null || WhatChoices.All(x => x.Rule != rule))
                {
                    log.Add($"Warning: the Drift Check's exception for `{rule}` ({string.Join(", ", entries)}: {reason ?? "no reason"}) wasn't carried over, since its rule isn't the drift engine's own. " +
                            "Add it under the rule element that turns that rule on.");
                    continue;
                }

                var holders = rules.Where(x => x.Rules.Contains(rule)).ToList();
                if (holders.Count == 0)
                {
                    log.Add($"Left out the Drift Check's exception for `{rule}` ({string.Join(", ", entries)}): no Opt-in Rules row turned the rule on, so it never applied.");
                    continue;
                }

                if (!read && holders.Count > 1)
                {
                    code = DeclaringCode.Read(codeRoot, rules.Select(x => x.Path), log);
                    read = true;
                }

                var placed = new Dictionary<PlacedRule, List<string>>();
                foreach (var entry in entries)
                {
                    foreach (var holder in Holders(entry, holders, code))
                    {
                        if (!placed.TryGetValue(holder, out var mine))
                        {
                            placed[holder] = mine = new List<string>();
                        }

                        mine.Add(entry);
                    }
                }

                foreach (var (holder, mine) in placed)
                {
                    var exception = AddElement(package, RuleException.TypeId, RuleException.Name, "Exception", holder.Element.Id);
                    AddStereotype(exception.Stereotypes, RuleException.DefinitionId, RuleException.Name,
                        (RuleException.Match, "Match", string.Join("\n", mine)),
                        (RuleException.Reason, "Reason", reason));
                    log.Add($"Rule Exception for {string.Join(", ", mine)} ({reason ?? "no reason"}) under the rule on {(holder.Path.Length == 0 ? package.Name : holder.Path)}.");
                }
            }
        }

        /// <summary>
        /// The rules an exception's entry goes under: the one whose folder holds the code it names and whose Filter takes its
        /// file, the deepest where several do. Two rows over one folder are two rules there, one perhaps naming only some files
        /// (Catalog's Domain rows name three files in <c>Model</c>, its Services rows the whole folder), and an exception under
        /// the one that doesn't take the file never applies. A glob names its files' folder; a name its type's declarations
        /// (<c>Order.Total</c> names <c>Order</c>). An entry that names no code a rule holds, or a name pattern, goes under every rule.
        /// </summary>
        private static IEnumerable<PlacedRule> Holders(string entry, IReadOnlyList<PlacedRule> holders, DeclaringCode code)
        {
            if (holders.Count == 1)
            {
                return holders;
            }

            IEnumerable<string> files;
            if (entry.Contains('/'))
            {
                files = new[] { entry };
            }
            else if (entry.Contains('*') || code == null)
            {
                return holders;
            }
            else
            {
                files = code.FilesDeclaring(entry.Split('.')[0]);
            }

            // A file glob's own wildcards can't be matched against a Filter: its folder decides.
            var deepest = files
                .Select(file => holders.Where(x => Under(file, x.Path) && (file.Contains('*') || x.Takes(file))).OrderByDescending(x => x.Path.Length).FirstOrDefault())
                .Where(x => x != null)
                .Distinct()
                .ToList();
            return deepest.Count > 0 ? deepest : holders;
        }

        /// <summary>A Drift Scope Out row, last on the package's Drift Scope so it wins there; the stereotype is added if missing.</summary>
        private static void AddOutRow(IPackageModelPersistable package, string globs, string reason)
        {
            var scope = package.Stereotypes.FirstOrDefault(x => x.DefinitionId == DriftScope.DefinitionId)
                        ?? package.Stereotypes.Add(DriftScope.DefinitionId, DriftScope.Name, PackageId, PackageName);
            var entries = scope.Properties.FirstOrDefault(x => x.DefinitionId == DriftScope.Entries)
                          ?? scope.Properties.Add(DriftScope.Entries, "Entries", "[]");
            ItemList.Append(entries, DriftScope.Entry, DriftScope.EntryName, PackageId, PackageName, new[]
            {
                (DriftScope.EntryGlob, "Glob", globs),
                (DriftScope.EntryTypes, "Types", (string)null),
                (DriftScope.EntryScope, "Scope", "Out"),
                (DriftScope.EntryReason, "Reason", reason)
            }, row => row.Value(DriftScope.EntryGlob, "Glob") ?? "");
        }

        /// <summary>
        /// An element added under its parent as Intent Architect files it: a package-level element whose parent is its parent's id,
        /// saved in a file of its own, as Folders, rules and exceptions are. The collection gives it its own id.
        /// </summary>
        private static IElementPersistable AddElement(IPackageModelPersistable package, string typeId, string type, string name, string parentId)
        {
            var element = package.Classes.Add(Guid.NewGuid().ToString(), type, typeId, name, parentId);
            element.PackageId = package.Id;
            element.PackageName = package.Name;
            return element;
        }

        private static void AddStereotype(IStereotypePersistableCollection stereotypes, string definitionId, string name, params (string Id, string Name, string Value)[] properties) =>
            stereotypes.Add(definitionId, name, PackageId, PackageName, stereotype =>
            {
                foreach (var (id, property, value) in properties)
                {
                    stereotype.Properties.Add(id, property, value);
                }
            });

        /// <summary>An item list's rows: the designer keeps each as a stereotype of its own.</summary>
        private static IReadOnlyList<ItemListRow> Rows(IStereotypePersistable stereotype, string id, string name) =>
            stereotype.Properties.FirstOrDefault(x => x.DefinitionId == id || x.Name == name) is { } property ? ItemList.Rows(property) : new List<ItemListRow>();

        /// <summary>A multi-line value's lines, trimmed, without the empty ones and comments.</summary>
        private static IReadOnlyList<string> Lines(string value) =>
            (value ?? "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0 && !x.StartsWith('#')).ToList();

        private static string Unique(string name, ISet<string> taken)
        {
            var unique = name;
            for (var i = 2; !taken.Add(unique); i++)
            {
                unique = $"{name} {i}";
            }

            return unique;
        }
    }
}
