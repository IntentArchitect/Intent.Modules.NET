using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Scope;

namespace Intent.Modules.Common.DriftEngine.Extensions;

/// <summary>
/// A policy rule type (guardrails plan, decisions 1, 2, 14 and 18): a team's convention, added as an element of
/// <see cref="RuleType"/> on a Codebase Structure folder or project, whose settings say what it enforces there, such as the
/// APIs a Banned API rule bans. The engine runs it once for each element of its type, with that element, and does the rest as
/// it does for Must Be Modelled: a violation outside the element's folder or Filter, or in code a Context row decides, isn't
/// reported; the exceptions of every rule of the type covering the code apply, and one that matches nothing is flagged; the
/// element's known violations aren't reported; and each finding is an error that names its rule and links to it. Every rule of
/// a type applies where it is placed: where two report the same violation (the same file, line and key), the deepest rule's
/// finding stands, the later in model order of two in one folder.
/// </summary>
public interface IPolicyRule
{
    /// <summary>
    /// The rule's id, as its findings and known violations name it: <c>guardrails/bannedApi</c>. A module's rule of the same id
    /// replaces it, the last registered winning.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// The element type that is the rule: one the module adds to the Codebase Structure designer, whose settings stereotype has
    /// its name and carries Reason and Filter, and whose children may be the engine's Rule Exceptions.
    /// </summary>
    string RuleType { get; }

    /// <summary>
    /// What breaks one rule element, in the code it covers (<see cref="PolicyRuleElement.Files"/>). Throw
    /// <see cref="ArgumentException"/> for settings it can't use, saying what is wrong with them: the run reports
    /// <c>config/ruleInvalid</c> on the element, and its known violations are kept, as this run says nothing of them.
    /// </summary>
    IEnumerable<RuleViolation> Check(RuleContext context, PolicyRuleElement rule);

    /// <summary>
    /// The element compares the code with the base (<see cref="RuleContext.Base"/>; guardrails plan, decision 7), as a rule
    /// that a new package needs approval does. Without a base it doesn't run at all: no finding and no "can't verify", its
    /// exceptions aren't stale and its known violations stay, and the Software Factory log says once why change rules didn't run.
    /// </summary>
    bool NeedsBase(PolicyRuleElement rule) => false;

    /// <summary>
    /// The rule is about files, not code (guardrails plan, decision 3): it looks at the files its element covers whatever
    /// the Drift Scope says (<see cref="PolicyRuleElement.Covers"/>, <see cref="RuleContext.Read"/>), since those files are
    /// often deliberately out of scope (generated migrations, <c>.github</c>, project files), so its violations in files the
    /// scope leaves out or reads for context stand.
    /// </summary>
    bool IsFileRule => false;

    /// <summary>
    /// What the rule reports is something a person may accept, as a package not on the allowlist or a contract break is: an
    /// approval in the rule's Suppression File accepts it for good. Its findings give the approval line, not the known violation one.
    /// </summary>
    bool AcceptedByApproval => false;

    /// <summary>
    /// The rule as the architecture guidance file states it to an agent (guardrails plan, decision 29): one or two short
    /// sentences, from its settings, saying what code here must or must not do and what to do instead, such as "Don't use
    /// `System.DateTime.Now`; use `TimeProvider` instead." The file adds its name, reason, Filter and exceptions, so leave
    /// them out. Null states it by its name alone. Settings it can't use give null rather than throwing: the run reports them.
    /// </summary>
    string? Guidance(PolicyRuleElement rule) => null;

    /// <summary>
    /// The Theme the Drift tab groups the rule type's elements under, as a module words it: <c>Boundaries</c>. Null shows them
    /// under Other.
    /// </summary>
    string? Theme => null;

    /// <summary>
    /// Each element of the type is a Layer: an area of the code, its folder's, which the drift report shows with the Layers
    /// it may use (<see cref="MayUse"/>), inside the Layer of this type whose folder holds its own. A violation says the Layers
    /// it runs from and to (<see cref="RuleViolation.FromLayer"/>).
    /// </summary>
    bool IsLayer => false;

    /// <summary>For a rule type that <see cref="IsLayer"/>: the Layers an element's code may use, by their elements' ids.</summary>
    IEnumerable<string> MayUse(PolicyRuleElement rule) => [];
}

/// <summary>Code, or a model element, that breaks a policy rule.</summary>
/// <param name="At">Where, as the finding names it: the file and line.</param>
/// <param name="Key">
/// What the violation is, wherever it is: the banned API the code uses, the namespace it imports. The rule element's known
/// violations list recognises a violation by its rule, file, enclosing member and this key, never its line, and of two rules
/// of a type reporting the same file, line and key, one finding stands.
/// </param>
/// <param name="Message">What breaks the rule, and what to do instead. The engine adds the rule's name and reason.</param>
public sealed record RuleViolation(Span At, string Key, string Message)
{
    /// <summary>
    /// A violation of the model rather than the code, as contract compatibility finds one (an endpoint removed since the
    /// base): the element it is about, by id, which its finding names in place of a file. Make one with <see cref="Of"/>.
    /// </summary>
    public string? Element { get; init; }

    /// <summary>The designer of <see cref="Element"/>, which its finding is reported under: <c>Services</c>.</summary>
    public string? Designer { get; init; }

    /// <summary>
    /// The name of <see cref="Element"/>, or of what it was, by which a Rule Exception's entry excepts it, as an entry names a
    /// type: <c>CreateOrderCommand</c>.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// What the person did, as the approval accepting it records it, read as a log of who did what when: "Added the NuGet
    /// package `Serilog` 4.0.0 to `src/Shop.Api/Shop.Api.csproj`." Never what to do, and never the branch or base the run
    /// compared with, which only say how the run found it. Null records <see cref="Message"/>. Only a rule that is
    /// <see cref="IPolicyRule.AcceptedByApproval"/> needs one.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// For a rule about Layers (<see cref="IPolicyRule.IsLayer"/>): the Layer whose code it is in, by its rule element's id.
    /// Null for a rule with no Layers.
    /// </summary>
    public string? FromLayer { get; init; }

    /// <summary>For a rule about Layers: the Layer the code uses and may not, by its rule element's id.</summary>
    public string? ToLayer { get; init; }

    /// <summary>
    /// A violation of the model: the designer and element it is about (by id; the nearest that is still there, for one that
    /// is gone), the name an exception excepts it by, what it is wherever it is, and what to do.
    /// </summary>
    public static RuleViolation Of(string designer, string element, string name, string key, string message) =>
        new(new Span("", 0), key, message) { Element = element, Designer = designer, Name = name };
}

/// <summary>A rule element as its policy rule sees it: its name and reason, where it is placed, the code it covers, and its settings.</summary>
public sealed class PolicyRuleElement
{
    private readonly RuleElement _rule;
    private readonly CodeScope? _scope;

    /// <param name="scope">The run's code, or null where none is read, as for the architecture guidance file.</param>
    internal PolicyRuleElement(RuleElement rule, CodeScope? scope)
    {
        _rule = rule;
        _scope = scope;
    }

    /// <summary>The element's id.</summary>
    public string Id => _rule.Id;

    /// <summary>The element's name: what the rule is for (<c>No DateTime.Now</c>).</summary>
    public string Name => _rule.Name;

    /// <summary>Its Reason: why the rule exists. Null when it gives none.</summary>
    public string? Reason => _rule.Reason;

    /// <summary>The folder it is placed on, relative to the output folder with <c>/</c>; empty for the Root Folder.</summary>
    public string Folder => _rule.BasePath;

    /// <summary>The rule as a finding names it: its name, and its folder unless it is the Root Folder's.</summary>
    public string Label => _rule.Label;

    /// <summary>Its settings: the stereotype named as its element type. Null when the element doesn't carry it.</summary>
    public IStereotype? Settings => _rule.Settings;

    /// <summary>
    /// The element itself, for what a rule type reads beyond its settings: its associations (a Layer's May Depend On), its
    /// children. Its settings, Filter, Reason and exceptions are read for you.
    /// </summary>
    public IElement Element => _rule.Element!;

    /// <summary>Its place among the rule elements in model order: of two of a type in one folder, the later is the deeper.</summary>
    public int Order => _rule.Order;

    /// <summary>The rule covers a path: it is under the rule's folder, and the rule's Filter takes it. The scope isn't asked.</summary>
    public bool Covers(string path) => _rule.Covers(path);

    /// <summary>The files it checks: those it covers that the Drift Scope reads and checks, in path order.</summary>
    public IReadOnlyList<string> Files => _scope is null ? [] : _scope.Files.Where(x => _rule.Covers(x) && _scope.Checks(x)).ToList();

    /// <summary>A setting's text, trimmed; null when it is unset or blank.</summary>
    public string? Setting(string property) => RuleModel.Text(_rule.Settings, property);

    /// <summary>A text-area setting's lines, trimmed, without blank lines or <c>#</c> comments: one entry each.</summary>
    public IReadOnlyList<string> Lines(string property) =>
        Setting(property)?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x => !x.StartsWith('#')).ToList() ?? [];

    /// <summary>A multi-select setting's chosen values.</summary>
    public IReadOnlyList<string> Values(string property) => RuleModel.Values(_rule.Settings, property);
}
