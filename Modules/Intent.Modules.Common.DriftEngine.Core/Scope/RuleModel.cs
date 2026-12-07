using System.Text.Json;
using System.Text.RegularExpressions;
using Intent.Metadata.Models;

namespace Intent.Modules.Common.DriftEngine.Scope;

/// <summary>
/// A <c>Rule Exception</c> under a rule element: code the rule must not report, and why. Its Match lists one or more entries,
/// one per line, so code skipped for one reason (helper classes) is one exception. A name entry (one with no <c>/</c>) takes
/// <c>*</c> for any run of characters: <c>*IdentifiedCommandHandler</c>, <c>*.Dispose</c>. A file is matched by the entry as
/// a glob only, where <c>*</c> stays within a folder, relative to the output folder.
/// </summary>
/// <param name="Id">The exception element's id, for a finding or correction to name.</param>
/// <param name="RuleId">The rule element it belongs to, by id.</param>
internal sealed record RuleException(string Id, string RuleId, string Match, string? Reason)
{
    private readonly (string Entry, GlobPattern Glob, Regex? Name)[] _entries =
        Match.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !x.StartsWith('#'))
            .Select(x => (x, new GlobPattern(x), x.Contains('*') && !x.Contains('/') ? new Regex($"^{Regex.Escape(x).Replace("\\*", ".*")}$", RegexOptions.CultureInvariant) : null)).ToArray();

    public IEnumerable<string> Entries => _entries.Select(x => x.Entry);

    /// <summary>
    /// The entry that matches: a file glob, a type's name, <c>Type.Member</c>, or the name the rule gives the code, a name
    /// entry's <c>*</c> matching any run of characters. A rule that names the code by its file (<c>unmodelled.file</c>) is
    /// matched by glob only.
    /// </summary>
    public string? MatchOf(string file, string name, string? type) =>
        _entries.FirstOrDefault(x => string.Equals(x.Entry, name, StringComparison.Ordinal) || string.Equals(x.Entry, type, StringComparison.Ordinal)
                                     || x.Name is { } pattern && (name != file && pattern.IsMatch(name) || type is not null && pattern.IsMatch(type))
                                     || x.Glob.IsMatch(file)).Entry;
}

/// <summary>
/// A rule element on the Codebase Structure designer (guardrails plan, decisions 1 to 5): a rule of its element type, placed
/// on a Root Folder, a Folder or a project, covering that folder and everything below it, narrowed by its Filter. Its
/// settings are the stereotype named as its type; Reason, Filter and What are read from it by name, so a module's rule type
/// carries them the same way. A rule has no off switch: code it shouldn't cover is a <c>!</c> line in its Filter.
/// </summary>
/// <param name="Host">The Root Folder, Folder or project it is placed on, by id.</param>
/// <param name="BasePath">That folder's path under the output folder, as Drift Scope reads it; empty for a Root Folder.</param>
/// <param name="Order">Its place among every rule element, in model order, so of two in one folder the later wins.</param>
internal sealed record RuleElement(string Id, string Name, string Type, string Host, string BasePath, int Order, string? Reason,
    IReadOnlyList<GlobLine> Filter, IReadOnlyList<string> What, IStereotype? Settings)
{
    public IReadOnlyList<RuleException> Exceptions { get; init; } = [];

    /// <summary>The element itself, for what a rule type reads beyond its settings, such as a Layer's May Depend On associations.</summary>
    public IElement? Element { get; init; }

    /// <summary>Whether the rule covers a path: it is under the rule's folder, and the Filter, relative to that folder, takes it.</summary>
    public bool Covers(string path)
    {
        if (BasePath.Length > 0 && !path.StartsWith(BasePath + "/", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var relative = BasePath.Length == 0 ? path : path[(BasePath.Length + 1)..];
        return GlobLine.Matches(Filter, relative);
    }

    /// <summary>The rule as a finding names it: its name, and its folder unless it is the Root Folder's.</summary>
    public string Label => BasePath.Length == 0 ? $"`{Name}`" : $"`{Name}` on `{BasePath}`";
}

/// <summary>
/// The rule elements of the Codebase Structure designer. Placement is scope: a rule of a type covers its folder and everything
/// below it, the deepest covering rule of that type decides a path, and of several in one folder the last in model order wins,
/// as Drift Scope's rows are decided.
/// </summary>
internal sealed class RuleModel
{
    /// <summary>The engine's own rule type: the opt-in "must be modelled" rules, chosen by its What.</summary>
    public const string MustBeModelled = "Must Be Modelled";

    /// <summary>A rule element's child: code the rule must not report.</summary>
    public const string RuleExceptionType = "Rule Exception";

    /// <summary>
    /// The one element a Root Folder, Folder or project holds its rules in, so the tree shows one row per place: a rule in it is
    /// placed on what holds it.
    /// </summary>
    public const string GuardrailsType = "Guardrails";

    /// <summary>1.x's stereotype for the opt-in rules, which rule elements replaced in 2.0.</summary>
    public const string DriftCheck = "Drift Check";

    private RuleModel(IReadOnlyList<RuleElement> rules, IReadOnlyList<(string? Element, string Name)> driftChecks)
    {
        Rules = rules;
        DriftChecks = driftChecks;
    }

    public IReadOnlyList<RuleElement> Rules { get; }

    /// <summary>
    /// Where a Drift Check stereotype is still applied: its element, or null for a Root Folder, and its name. Updating converts a
    /// Root Folder's, so one left means the conversion failed or the stereotype was put back.
    /// </summary>
    public IReadOnlyList<(string? Element, string Name)> DriftChecks { get; }

    /// <param name="codebaseStructure">The Codebase Structure designer's packages.</param>
    /// <param name="ruleTypes">The element types that are rules: the engine's and those its extensions provide.</param>
    /// <param name="folderPaths">Each element's folder as Intent resolves it (<see cref="DriftInput.FolderPaths"/>).</param>
    public static RuleModel From(IReadOnlyList<IPackage>? codebaseStructure, IReadOnlySet<string> ruleTypes, IReadOnlyDictionary<string, string> folderPaths)
    {
        var rules = new List<RuleElement>();
        var driftChecks = new List<(string? Element, string Name)>();
        foreach (var package in codebaseStructure ?? [])
        {
            if (package.Stereotypes.Any(x => x.Name == DriftCheck))
            {
                driftChecks.Add((null, package.Name));
            }

            foreach (var element in package.ChildElements)
            {
                Visit(rules, driftChecks, element, package.Id, ScopeModel.FolderOf(package.Id, "", folderPaths), ruleTypes, folderPaths);
            }
        }

        return new RuleModel(rules, driftChecks);
    }

    /// <summary>The rule of a type that decides a path: the deepest covering one, the last of them in model order. Null for none.</summary>
    public RuleElement? Deciding(string type, string path, Func<RuleElement, bool>? where = null) =>
        Rules.Where(x => x.Type == type && (where is null || where(x)) && x.Covers(path))
            .OrderByDescending(x => x.BasePath.Length)
            .ThenByDescending(x => x.Order)
            .FirstOrDefault();

    /// <summary>Every rule of a type that covers a path, whatever decides it: their exceptions all apply there.</summary>
    public IEnumerable<RuleElement> Covering(string type, string path) => Rules.Where(x => x.Type == type && x.Covers(path));

    private static void Visit(List<RuleElement> rules, List<(string? Element, string Name)> driftChecks, IElement element, string host, string parentPath,
        IReadOnlySet<string> ruleTypes, IReadOnlyDictionary<string, string> folderPaths)
    {
        if (ruleTypes.Contains(element.SpecializationType))
        {
            rules.Add(Rule(element, host, parentPath, rules.Count));
            return;
        }

        if (element.SpecializationType == GuardrailsType)
        {
            foreach (var child in element.ChildElements)
            {
                Visit(rules, driftChecks, child, host, parentPath, ruleTypes, folderPaths);
            }

            return;
        }

        if (element.Stereotypes.Any(x => x.Name == DriftCheck))
        {
            driftChecks.Add((element.Id, element.Name));
        }

        var path = ScopeModel.FolderOf(element.Id, parentPath.Length == 0 ? element.Name : $"{parentPath}/{element.Name}", folderPaths);
        foreach (var child in element.ChildElements)
        {
            Visit(rules, driftChecks, child, element.Id, path, ruleTypes, folderPaths);
        }
    }

    private static RuleElement Rule(IElement element, string host, string basePath, int order)
    {
        var settings = element.Stereotypes.FirstOrDefault(x => x.Name == element.SpecializationType);
        return new RuleElement(
            element.Id,
            element.Name,
            element.SpecializationType,
            host,
            basePath,
            order,
            Text(settings, "Reason"),
            GlobLine.Of(Text(settings, "Filter")),
            Values(settings, "What"),
            settings)
        {
            Element = element,
            Exceptions = element.ChildElements
                .Where(x => x.SpecializationType == RuleExceptionType)
                .Select(x => (Element: x, Settings: x.Stereotypes.FirstOrDefault(s => s.Name == RuleExceptionType)))
                .Select(x => new RuleException(x.Element.Id, element.Id, Text(x.Settings, "Match") ?? "", Text(x.Settings, "Reason")))
                .ToList()
        };
    }

    internal static string? Text(IStereotype? stereotype, string key) =>
        stereotype?.Properties.FirstOrDefault(x => x.Key == key)?.Value is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <summary>A multi-select's values: Intent stores them as a JSON array; a fixture may give one per line.</summary>
    internal static IReadOnlyList<string> Values(IStereotype? stereotype, string key)
    {
        if (Text(stereotype, key) is not { } text)
        {
            return [];
        }

        if (text.StartsWith('['))
        {
            try
            {
                return JsonSerializer.Deserialize<string[]>(text) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }

        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
