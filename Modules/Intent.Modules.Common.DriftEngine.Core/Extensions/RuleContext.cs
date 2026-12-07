using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Code;

namespace Intent.Modules.Common.DriftEngine.Extensions;

/// <summary>What a rule sees: the designers' elements, the claims and their outcomes, the in-scope code and the scope.</summary>
public sealed class RuleContext
{
    private readonly DriftEngine _engine;

    internal RuleContext(DriftEngine engine, CodeGraph code, CodeScope scope, IReadOnlyList<Claim> claims)
    {
        _engine = engine;
        Code = code;
        Scope = scope;
        Claims = claims;
    }

    public CodeGraph Code { get; }

    public CodeScope Scope { get; }

    /// <summary>The model, as a claim source reads it: designers, links, stereotypes, and packages other applications own.</summary>
    public ModelContext Model => new(_engine);

    /// <summary>Every claim of the run, evaluated.</summary>
    public IReadOnlyList<Claim> Claims { get; }

    /// <summary>
    /// The model's type and a type in code are the same, under the profile of the code's language, as the engine compares
    /// <c>member.type</c>.
    /// </summary>
    public bool TypeMatches(ITypeReference model, TypeRefNode code) => _engine.TypeMatches(model, code);

    /// <summary>
    /// A designer's model now, in the shape <see cref="ChangeBase.ModelOf"/> gives it at the base, so a design rule compares
    /// the two (guardrails plan, decision 25). Empty when the application hasn't the designer.
    /// </summary>
    public DesignerModel ModelOf(string designer) => _engine.ModelOf(designer);

    /// <summary>
    /// The solution's other applications (<see cref="DriftInput.Solution"/>): what a design rule reads for what they rely on in
    /// this one, as the subscribers of a published message (guardrails plan, decision 26).
    /// </summary>
    public IReadOnlyList<SolutionApplication> Applications => _engine.Applications;

    /// <summary>Another application's designer, as it is now; empty when it hasn't the designer.</summary>
    public DesignerModel ModelOf(SolutionApplication application, string designer) => _engine.ModelOf(application, designer);

    /// <summary>
    /// Another application's files that mention a name, read by the languages as this run's code is, built-in exclusions
    /// (<c>bin</c>, <c>obj</c>, <c>node_modules</c>) left out: where its own copy of a message this application publishes
    /// is, without reading all its code.
    /// </summary>
    public CodeGraph ReadMentioning(SolutionApplication application, string name) => _engine.ReadMentioning(application, name);

    /// <summary>
    /// Every rule element of a type, in model order, whatever the policy rule now running: what a rule type whose elements
    /// work together reads, as a Layer reads the other Layers to know whose code a file is.
    /// </summary>
    public IReadOnlyList<PolicyRuleElement> Rules(string ruleType) =>
        _engine.RuleElements.Where(x => x.Type == ruleType).Select(x => new PolicyRuleElement(x, Scope)).ToList();

    /// <summary>A designer's elements at any depth, by the name packs give it; none when the application hasn't the designer.</summary>
    public IReadOnlyList<IElement> Elements(string designer) => _engine.Elements(designer);

    /// <summary>A claim of a designer on an element.</summary>
    public Claim? ClaimOn(string designer, IElement element, string kind) => _engine.ClaimOn(designer, element, kind);

    /// <summary>What an element is a member of: its parent, or for an association end, the element at the other end.</summary>
    public IElement? Owner(IElement element) => DriftEngine.Owner(element);

    /// <summary>The type an element's <c>type.exists</c> claim located, or null when none did.</summary>
    public TypeNode? TypeOf(string designer, IElement element) => _engine.TypeOf(designer, element);

    /// <summary>The member an element's <c>member.exists</c> claim located, or null when none did.</summary>
    public MemberNode? MemberOf(string designer, IElement element) => _engine.MemberOf(designer, element);

    /// <summary>What an element's existence claim of <paramref name="kind"/> located; null when nothing did.</summary>
    public object? LocatedOf(string designer, IElement element, string kind) => _engine.Locate(designer, element, kind);

    /// <summary>
    /// A claim located the type: it is an element's type, or some claim's reading came from code inside it (rules.md, Opt-in
    /// rules). Code no claim located is code the model doesn't describe.
    /// </summary>
    public bool IsLocated(TypeNode type) => _engine.LocatedNodes.Types.Contains(type);

    /// <summary>A claim located the member: it is an element's member, or some claim's reading came from code inside it.</summary>
    public bool IsLocated(MemberNode member) => _engine.LocatedNodes.Members.Contains(member);

    /// <summary>A claim located something in the file.</summary>
    public bool IsLocated(string file) => _engine.LocatedNodes.Files.Contains(file);

    /// <summary>Some claim's reading came from code at this place: a parameter's, a call's, any node's span.</summary>
    public bool IsLocated(Span span) => _engine.LocatedNodes.Readings[span.File].Any(x => DriftEngine.Inside(span, x));

    /// <summary>The element whose <c>type.exists</c> claim located the type, with its designer; null when none did.</summary>
    public (string Designer, IElement Element)? ElementOf(TypeNode type) => _engine.ElementOf(type);

    /// <summary>
    /// What change rules compare against: the merge-base of HEAD and <c>origin/HEAD</c>, with the workspace's changes since.
    /// Null without git, without <c>origin/HEAD</c> or without a merge-base; a rule that needs it says so
    /// (<see cref="IPolicyRule.NeedsBase"/>) and doesn't run then. Found once, on first use.
    /// </summary>
    public ChangeBase? Base => _engine.Base;

    /// <summary>
    /// The ecosystem whose package file this is, as its reader names it (<see cref="IPackageFiles.Name"/>): <c>NuGet</c> for a
    /// <c>.csproj</c>, <c>npm</c> for a <c>package.json</c>; null for a file no package-file reader reads.
    /// </summary>
    public string? EcosystemOf(string file) => _engine.EcosystemOf(file);

    /// <summary>
    /// Files under the output folder as they are now, read by the languages as the run reads the code, whatever the Drift
    /// Scope says: what a rule about files reads (<see cref="IPolicyRule.IsFileRule"/>), such as a project file the scope
    /// leaves out. A file no language reads, or that isn't there, adds nothing.
    /// </summary>
    public CodeGraph Read(IEnumerable<string> paths) => _engine.ReadFiles(_engine.OutputFolder, paths.Distinct(StringComparer.Ordinal)
        .Where(x => File.Exists(Path.Combine(_engine.OutputFolder, x))).OrderBy(x => x, StringComparer.Ordinal).ToList());

    internal DriftEngine Engine => _engine;
}

/// <summary>Which files the Drift Scope reads. Paths are relative to the output folder, with <c>/</c>.</summary>
public sealed class CodeScope
{
    private readonly IReadOnlyDictionary<string, (bool In, bool Checked, DriftScopeRow? Row)> _files;

    internal CodeScope(IEnumerable<(string Path, Scope.ScopeDecision Decision)> files)
    {
        var rows = new Dictionary<Scope.ScopeRow, DriftScopeRow>();
        DriftScopeRow? RowOf(Scope.ScopeRow? row) => row is null ? null
            : rows.TryGetValue(row, out var known) ? known
            : rows[row] = new DriftScopeRow(row.Id, row.Scope, row.BasePath, row.Globs.Select(x => x.Pattern).ToList(), row.Reason);
        _files = files.ToDictionary(x => x.Path, x => (x.Decision.In, x.Decision.Checked, RowOf(x.Decision.Row)), StringComparer.Ordinal);
        Files = _files.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// The Drift Scope row that decides the file: the deepest folder with a row that matches it, the last of them there. Null
    /// when no row covers it, which puts it out of scope as surely as an Out row does, but says nothing about it: a file no row
    /// covers may be another application's code over the same output folder. A file the engine never walks (a built-in
    /// exclusion) is null too.
    /// </summary>
    public DriftScopeRow? RowOf(string path) => _files.GetValueOrDefault(path).Row;

    /// <summary>
    /// A glob matches a path as a Drift Scope row's glob does (<c>**</c> crosses folders, <c>*</c> and <c>?</c> don't, without
    /// case), so a module matching its own globs matches as the scope does.
    /// </summary>
    public static bool GlobMatches(string glob, string path) => new Scope.GlobPattern(glob).IsMatch(path);

    /// <summary>
    /// A row's glob lines take a path as a Drift Scope row's do: a <c>#</c> line is a comment, a <c>!</c> line takes back what
    /// it matches, the last matching line decides, and no lines take every path.
    /// </summary>
    public static bool GlobMatches(IEnumerable<string> lines, string path) => Scope.GlobLine.Matches(Scope.GlobLine.Of(string.Join('\n', lines)), path);

    /// <summary>Every file under the output folder, in or out of scope, in path order.</summary>
    public IReadOnlyList<string> Files { get; }

    /// <summary>The file is in scope, so it is read: an In row or a Context row decides it.</summary>
    public bool Includes(string path) => _files.GetValueOrDefault(path).In;

    /// <summary>
    /// The file's code is held to the model: an In row decides it. A Context row's file is read, so rules and claims can use
    /// what it says, but a finding about its own code (an opt-in rule's, or a rule's whose subject is the file) isn't reported.
    /// </summary>
    public bool Checks(string path) => _files.GetValueOrDefault(path).Checked;
}

/// <summary>A row of a <c>Drift Scope</c> stereotype, as it decides a file.</summary>
/// <param name="Id">The folder or Root Folder it is on and its number there, as findings name it.</param>
/// <param name="Scope"><c>In</c>, <c>Out</c> or <c>Context</c>.</param>
/// <param name="BasePath">The folder the row's globs are relative to, from the output folder; empty for the Root Folder.</param>
/// <param name="Globs">
/// Its glob lines as written, without comments: a <c>!</c> line takes back what it matches, and none matches every file under
/// its folder. <see cref="CodeScope.GlobMatches(IEnumerable{string}, string)"/> matches them as the row does.
/// </param>
/// <param name="Reason">Why an Out or Context row leaves its files out of the check.</param>
public sealed record DriftScopeRow(string Id, string Scope, string BasePath, IReadOnlyList<string> Globs, string? Reason);
