using Intent.Metadata.Models;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;

namespace Intent.Modules.Common.DriftEngine;

/// <summary>A place in a file. Lines and columns count from 1.</summary>
public sealed record Span(string File, int Line, int? Column = null, int? EndLine = null, int? EndColumn = null)
{
    /// <summary>The other span lies within this one: a call within the value it is part of. A missing column is the line's edge.</summary>
    public bool Contains(Span inner) =>
        inner.File == File
        && (inner.Line, inner.Column ?? 0).CompareTo((Line, Column ?? 0)) >= 0
        && (inner.EndLine ?? inner.Line, inner.EndColumn ?? 0).CompareTo((EndLine ?? Line, EndColumn ?? int.MaxValue)) <= 0;

    public override string ToString() => $"{File}:{Line}";
}

/// <summary>A rule's result for one claim: the value read and where it came from, or why there is none.</summary>
public sealed class Reading
{
    public string? Value { get; init; }

    /// <summary><c>code</c>, or <c>absent</c> when the code says nothing (silence).</summary>
    public string? From { get; init; }

    public Span? At { get; init; }

    public string? Text { get; init; }

    public string? Detail { get; init; }

    public IReadOnlyList<string>? Searched { get; init; }

    public string? ShadowFile { get; init; }

    public string? ScopeRow { get; init; }

    public IReadOnlyList<Span>? Candidates { get; init; }

    /// <summary>The other code the value was read through (<c>ClaimReading.Through</c>), linked to the element with <see cref="At"/>; not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<Span> Through { get; internal set; } = [];

    /// <summary>The finding's text as the claim reader worded it; null when the engine words it. The finding carries it, not the result.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? Message { get; init; }

    /// <summary>The model changes the claim reader gave for a contradiction (<c>ClaimReading.Correcting</c>); the finding carries them.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<ModelCorrection> Corrections { get; init; } = [];
}

/// <summary>The claim a blocked claim waits on, by its identity.</summary>
/// <param name="Discriminator">Which of several claims of the kind on the element: an index's name, say.</param>
public sealed record ClaimRef(string Designer, string Element, string Kind, string? Discriminator = null)
{
    // Extensions built against the three-part reference keep loading.
    public ClaimRef(string designer, string element, string kind) : this(designer, element, kind, null)
    {
    }
}

/// <summary>One checkable statement the model makes about the code (claims-and-findings.md, The claim).</summary>
public sealed class Claim
{
    public required string Kind { get; init; }

    public required string Designer { get; init; }

    public required string Element { get; init; }

    /// <summary>Which of several claims of its kind on the element this is, such as an index by its name; null when it's the one.</summary>
    public string? Discriminator { get; init; }

    public required IReadOnlyList<string> Path { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public required string Expected { get; set; }

    /// <summary>The value the model states; none when it states none, such as a class with no Generalization.</summary>
    [System.Text.Json.Serialization.JsonPropertyName("expected")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.Never)]
    public string? ExpectedValueText => Expected.Length == 0 ? null : Expected;

    public required string Stated { get; init; }

    public IReadOnlyDictionary<string, string>? Bindings { get; init; }

    public string? Origin { get; init; }

    public string Outcome { get; set; } = "cantVerify";

    public string? Reason { get; set; }

    public ClaimRef? DependsOn { get; set; }

    public Reading? Reading { get; set; }

    internal IElement Source { get; init; } = null!;

    internal KindDefinition Definition { get; init; } = null!;

    /// <summary>The claim it waits on, as stated: a pack's <c>dependsOn</c> resolved to its element, or a claim source's.</summary>
    internal ClaimRef? Needs { get; init; }

    /// <summary>The claims it also waits on, once <see cref="Needs"/> is verified: a pack's <c>waitsOn</c>, or a claim source's.</summary>
    internal IReadOnlyList<ClaimRef> WaitsOn { get; init; } = [];

    internal object? ExpectedValue { get; init; }

    internal string SourceText { get; init; } = "";

    /// <summary>The report Area its finding goes in: the vocabulary's <c>area</c>, or the designer.</summary>
    internal string Area { get; init; } = "";
}

/// <summary>What a finding points at: a model element, a file and line, or plain text.</summary>
public sealed record Anchor(string? Element = null, string? File = null, int? Line = null, string? Text = null);

/// <summary>A row in the drift report (claims-and-findings.md, The finding).</summary>
/// <param name="Category"><c>ModelCode</c>, <c>CodeCode</c> or <c>Code</c>.</param>
/// <param name="Severity"><c>error</c>, <c>warning</c>, or <c>info</c> for the Software Factory log only.</param>
/// <param name="Subject">What the finding is about: the element, or for code against code, the file.</param>
/// <param name="Against">What else it involves, such as the Layers an import crosses.</param>
public sealed record Finding(
    string Rule,
    string Area,
    string Category,
    string Severity,
    string Message,
    Anchor Subject,
    IReadOnlyList<string>? Claims = null,
    IReadOnlyList<Anchor>? Against = null)
{
    /// <summary>
    /// The model changes that make the model state what the code does, when the code settles it (<see cref="ModelCorrection"/>);
    /// empty when the fix is a judgement, such as modelling a type. Not part of the result's schema.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<ModelCorrection> Corrections { get; init; } = [];

    /// <summary>
    /// The rule it breaks, as <see cref="RunResult.Rules"/> names it: the rule element that found it, by id, or a module rule's
    /// id (<see cref="Extensions.IDriftRule.Theme"/>). Null for a finding no declared rule makes, as a claim's. Not part of the
    /// result's schema.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? RuleId { get; init; }

    /// <summary>The text of the line of code it is at, trimmed; null where it is at no line. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? CodeLine { get; init; }

    /// <summary>
    /// The Layer whose code it is in, by its rule element's id (<see cref="Extensions.RuleViolation.FromLayer"/>); null for a
    /// rule with no Layers. Not part of the result's schema.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? FromLayer { get; init; }

    /// <summary>The Layer the code uses and may not, by its rule element's id. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ToLayer { get; init; }

    /// <summary>The Suppression File entry that would accept it; null when it can't be accepted. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public SuppressionEntry? AcceptWith { get; init; }

    /// <summary>The name of the Suppression File <see cref="AcceptWith"/> goes in. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? SuppressionFile { get; init; }
}

/// <summary>
/// A rule the run checked, as the Drift tab shows it: a rule element of the Codebase Structure designer, or a module's rule
/// that gives a Theme (<see cref="Extensions.IDriftRule.Theme"/>).
/// </summary>
/// <param name="Id">The rule element's id, or the module rule's.</param>
/// <param name="Name">The element's name (<c>No DateTime.Now</c>), or the module rule's id.</param>
/// <param name="RuleType">Its element type (<c>Banned API</c>), shared by every rule of the kind; the module rule's id.</param>
/// <param name="Theme">The Theme its type gives; null for none.</param>
/// <param name="Reason">Its Reason; null when it gives none.</param>
/// <param name="Folder">The folder it is placed on, relative to the output folder with <c>/</c>; empty for the Root Folder, null for a module rule.</param>
public sealed record CheckedRule(string Id, string Name, string RuleType, string? Theme, string? Reason, string? Folder)
{
    /// <summary>The rule element, which defines it; null for a module rule.</summary>
    public IElement? Element { get; init; }
}

/// <summary>
/// A Layer (<see cref="Extensions.IPolicyRule.IsLayer"/>): a rule element whose folder's code is an area of the code.
/// </summary>
/// <param name="Id">Its rule element's id.</param>
/// <param name="Name">Its element's name.</param>
/// <param name="Folder">Its folder, relative to the output folder with <c>/</c>; empty for the Root Folder.</param>
/// <param name="ParentId">The Layer whose folder holds its own, the nearest; null for none.</param>
/// <param name="MayUse">The Layers its code may use, by id.</param>
/// <param name="Role">Its role: its element's type, e.g. <c>Layer</c>; null where not known.</param>
public sealed record CodeLayer(string Id, string Name, string Folder, string? ParentId, IReadOnlyList<string> MayUse, string? Role = null);

/// <summary>
/// A known violation a rule element's Suppression File holds (<see cref="SuppressionFile"/>), as this run found it, whether or
/// not the file keeps it.
/// </summary>
/// <param name="RuleId">Its rule element's id.</param>
/// <param name="ListFile">The Suppression File's name, in <see cref="DriftInput.SuppressionsFolder"/>.</param>
/// <param name="Line">The line of the file it is recorded at, counting from 1, as the host read it; 0 when it didn't say.</param>
/// <param name="Violation">The entry, as the file holds it.</param>
/// <param name="MatchesViolation">
/// It still matches what the rule found in the code; false when nothing did, so the run drops it from its file; null when
/// the run can't say, as its rule failed or its file couldn't be read cleanly, so the file keeps it.
/// </param>
/// <param name="Covers">
/// What it covers, as the finding it accepts is about (<see cref="Finding.Subject"/>): the code's file and line, or the model
/// element; the file alone, or its key, where nothing matched it.
/// </param>
/// <param name="Code">The code it covers, by file and line, when something matched it; null otherwise.</param>
/// <param name="CodeLine">The text of that line, trimmed.</param>
/// <param name="Message">The message of the finding it accepts, when something matched it.</param>
public sealed record KnownViolationEntry(string RuleId, string ListFile, int Line, SuppressionEntry Violation, bool? MatchesViolation, Anchor Covers,
    Span? Code = null, string? CodeLine = null, string? Message = null);

/// <summary>A Rule Exception of a rule element: code its rule deliberately doesn't cover, and why.</summary>
/// <param name="RuleId">Its rule element's id.</param>
/// <param name="ElementId">The Rule Exception element, which records it.</param>
/// <param name="Entries">Its Match, one entry per line.</param>
/// <param name="Reason">Its Reason; null when it gives none.</param>
public sealed record RuleExceptionEntry(string RuleId, string ElementId, IReadOnlyList<string> Entries, string? Reason);

/// <summary>An approval a rule element's Suppression File holds (<see cref="SuppressionFile"/>).</summary>
/// <param name="RuleId">Its rule element's id.</param>
/// <param name="ListFile">The Suppression File's name, in <see cref="DriftInput.SuppressionsFolder"/>.</param>
/// <param name="Line">The line of the file it is recorded at, counting from 1, as the host read it; 0 when it didn't say.</param>
/// <param name="Approval">The entry, as the file holds it.</param>
/// <param name="Accepts">It accepted what the rule found this run.</param>
public sealed record ApprovalEntry(string RuleId, string ListFile, int Line, SuppressionEntry Approval, bool Accepts);

/// <summary>Code a Drift Scope Out row takes out of checking: the row's folder and glob, and its reason.</summary>
/// <param name="Path">Relative to the output folder with <c>/</c>: the row's folder joined with a glob of it (<c>src/Legacy/**</c>).</param>
/// <param name="Reason">Its Reason; null when it gives none.</param>
/// <param name="Types">The types it takes out by name, when it names them.</param>
public sealed record LeftOutCode(string Path, string? Reason, IReadOnlyList<string>? Types = null);

/// <summary>A language that read in-scope files: its name, the name findings give it, and how many files it read.</summary>
public sealed record LanguageRead(string Name, string Title, int Files);

/// <summary>
/// One change to the model that makes it state what the code does, given with a finding the code settles, for a tool that
/// brings a model drawn from unchanged code into line (Intent.Common.Drift's move from v1 applies them). Elements are named
/// by id; stereotypes, properties and association types by name, as the designer shows them.
/// </summary>
/// <param name="Kind">
/// <see cref="AddLink"/>, <see cref="RemoveLink"/>, <see cref="AddAttribute"/>, <see cref="RemoveElement"/>,
/// <see cref="SetStereotype"/>, <see cref="SetNullable"/> or <see cref="RemoveException"/>.
/// </param>
/// <param name="Element">
/// The element changed: a link's source (an operation, constructor, command or a handler's subscription end), the target end of
/// a link to remove, the class an attribute is added to, the element a stereotype goes on, the element whose type's
/// nullability changes, or the Rule Exception an entry is removed from.
/// </param>
public sealed record ModelCorrection(string Kind, string Element)
{
    /// <summary>Draw a link of <see cref="Association"/> from <see cref="ModelCorrection.Element"/> to <see cref="Target"/>.</summary>
    public const string AddLink = "addLink";

    /// <summary>Remove the link whose target end is <see cref="ModelCorrection.Element"/>.</summary>
    public const string RemoveLink = "removeLink";

    /// <summary>
    /// Add an attribute named <see cref="Name"/> of the model's type <see cref="Type"/> to <see cref="ModelCorrection.Element"/>,
    /// with <see cref="Stereotype"/> at its defaults when one is given: a key the code has that the model's class leaves out.
    /// </summary>
    public const string AddAttribute = "addAttribute";

    /// <summary>
    /// Remove <see cref="ModelCorrection.Element"/>, which no designer could state as the code has it: an attribute of a
    /// persisted class for a property EF doesn't map, or a type element nothing in the code declares.
    /// </summary>
    public const string RemoveElement = "removeElement";

    /// <summary>Apply <see cref="Stereotype"/> to the element, if it hasn't it, and set each of <see cref="Properties"/>.</summary>
    public const string SetStereotype = "setStereotype";

    /// <summary>
    /// Make <see cref="ModelCorrection.Element"/>'s type nullable, or not, as <see cref="IsNullable"/> says: an attribute,
    /// property or parameter whose nullability the code settles, such as an entity's reference-typed property that nothing
    /// makes required outside a nullable context.
    /// </summary>
    public const string SetNullable = "setNullable";

    /// <summary>Remove <see cref="Entry"/> from the Rule Exception <see cref="ModelCorrection.Element"/>'s Match, which it matches nothing.</summary>
    public const string RemoveException = "removeException";

    /// <summary>For <see cref="AddLink"/>: the association type, as <c>Send Integration Command</c>.</summary>
    public string? Association { get; init; }

    /// <summary>For <see cref="AddLink"/>: the element the link points at, such as the message.</summary>
    public string? Target { get; init; }

    /// <summary>For <see cref="SetStereotype"/> and <see cref="AddAttribute"/>: the stereotype, as <c>Http Settings</c>.</summary>
    public string? Stereotype { get; init; }

    /// <summary>For <see cref="AddAttribute"/>: the attribute's name, as the code names its member.</summary>
    public string? Name { get; init; }

    /// <summary>For <see cref="AddAttribute"/>: the model's name for the member's type, as <c>int</c> or <c>guid</c>.</summary>
    public string? Type { get; init; }

    /// <summary>For <see cref="SetStereotype"/>: each property's name and the value the code states.</summary>
    public IReadOnlyDictionary<string, string>? Properties { get; init; }

    /// <summary>For <see cref="SetNullable"/>: whether the element's type is nullable, as the code has it.</summary>
    public bool? IsNullable { get; init; }

    /// <summary>For <see cref="RemoveException"/>: the row's number, counting from 1.</summary>
    public int? Row { get; init; }

    /// <summary>For <see cref="RemoveException"/>: the line of the row's Match to remove.</summary>
    public string? Entry { get; init; }
}

/// <summary>Per scope row, how many files it decides (R15).</summary>
public sealed record CoverageRow(string Host, int Row, IReadOnlyList<string>? Glob, IReadOnlyList<string>? Types, string Scope, string? Reason, int Files);

public sealed record Coverage(IReadOnlyList<CoverageRow> Rows, IReadOnlyDictionary<string, int> Builtin, IReadOnlyDictionary<string, int> Unmatched);

public sealed record PackRef(string Id, string Version);

public sealed record FileRead(string Path, string Reader)
{
    /// <summary>
    /// Why a framework's language reads a file of an extension several share (<see cref="Extensions.IClaimingLanguage"/>):
    /// the code's evidence, and how a tie between frameworks was broken. Null for a file its extension gives a language.
    /// </summary>
    public string? Claimed { get; init; }
}

/// <summary>What one run produces (run-result.schema.json).</summary>
public sealed record RunResult(IReadOnlyList<Claim> Claims, IReadOnlyList<Finding> Findings, Coverage Coverage, IReadOnlyList<PackRef> Packs, IReadOnlyList<FileRead> Files)
{
    /// <summary>How long each part of the run took, for the log; not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<Timing> Timings { get; init; } = [];

    /// <summary>The code each element is linked to, for Intent Architect's View Code and Changes Review; not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<CodeLink> Links { get; init; } = [];

    /// <summary>
    /// Each Suppression File (<see cref="DriftInput.Suppressions"/>) this run changed, by its name, with every entry it keeps in
    /// the order to write them, for the host to save: a known violation fixed is gone, one that moved is where it is now, and
    /// every other entry is as it was. A file never gains an entry here. The acceptance harness writes it as <c>suppressions</c>.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyDictionary<string, IReadOnlyList<SuppressionEntry>> Suppressions { get; init; } = new Dictionary<string, IReadOnlyList<SuppressionEntry>>();

    /// <summary>
    /// The rules the run checked, whether or not anything broke them: every rule element of the Codebase Structure designer in
    /// model order, then each module rule that gives a Theme. Not part of the result's schema.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<CheckedRule> Rules { get; init; } = [];

    /// <summary>The Layers the rule elements make (<see cref="Extensions.IPolicyRule.IsLayer"/>), in model order. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<CodeLayer> Layers { get; init; } = [];

    /// <summary>
    /// Every known violation the Suppression Files held as this run read them, each with whether it still matches what its rule
    /// found, so one the run drops from its file is among them. Not part of the result's schema.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<KnownViolationEntry> KnownViolationEntries { get; init; } = [];

    /// <summary>Every Rule Exception of the rule elements. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<RuleExceptionEntry> RuleExceptions { get; init; } = [];

    /// <summary>Every approval of the rule elements' Suppression Files. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<ApprovalEntry> Approvals { get; init; } = [];

    /// <summary>The code the Drift Scope's Out rows take out of checking, with their reasons. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<LeftOutCode> LeftOut { get; init; } = [];

    /// <summary>The languages that read in-scope files, most files first. Not part of the result's schema.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<LanguageRead> Languages { get; init; } = [];

    /// <summary>
    /// The order the extensions give their rules' Themes (<see cref="Extensions.IDriftExtension.ThemeOrder"/>), each Theme
    /// where it first appears. Not part of the result's schema.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<string> ThemeOrder { get; init; } = [];

    /// <summary>
    /// The architecture style the rule elements show (<see cref="Extensions.IDriftExtension.ArchitectureStyle"/>); null when
    /// no extension tells. Not part of the result's schema.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ArchitectureStyle { get; init; }
}

/// <summary>
/// Code that realises a model element and agrees with it: a range of a file, or the whole file when <see cref="Start"/> is
/// null, for an element whose code in the file holds drift or code the model doesn't describe.
/// </summary>
/// <param name="Element">The element's id; an association end's is its association's, as Intent Architect links associations.</param>
/// <param name="File">The file, relative to the output folder.</param>
/// <param name="Start">The zero-based character offset of the code in the file's text, as <c>File.ReadAllText</c> reads it.</param>
/// <param name="Length">How many characters the code spans.</param>
public sealed record CodeLink(string Element, string File, int? Start = null, int? Length = null);

/// <summary>How long a part of the run took: reading code (<c>code</c>, each language and reader), building and reading claims
/// (<c>kind X</c> is one kind's own reading, with its claim count), rules, opt-in and the total.</summary>
public sealed record Timing(string What, double Milliseconds, int? Count = null);

/// <summary>
/// Another application of the solution, as a design rule reads it (guardrails plan, decision 26): its name, the folder its
/// code is in, and its designers, loaded only when a rule asks for one (<see cref="Extensions.RuleContext.ModelOf(SolutionApplication, string)"/>).
/// </summary>
/// <param name="Id">Its id.</param>
/// <param name="Name">Its name, as a finding names it: <c>eShop.Webhooks</c>.</param>
/// <param name="OutputFolder">Its output folder, absolute.</param>
/// <param name="Designer">A designer's packages that the application owns, by designer name; none when it hasn't the designer.</param>
public sealed record SolutionApplication(string Id, string Name, string OutputFolder, Func<string, IReadOnlyList<IPackage>> Designer);

/// <summary>
/// One run's input: the application's designers as Intent model objects (decision 2), the folder holding its code, and
/// the packs and extensions it uses.
/// </summary>
/// <param name="Designers">Each designer's packages, by designer name.</param>
/// <param name="OutputFolder">The application's output folder; file paths in the result are relative to it.</param>
/// <param name="Packs">The packs the model lists. The core pack is always used.</param>
/// <param name="Extensions">The extensions installed modules add, in order: a later one's claim reader comes first.</param>
public sealed record DriftInput(
    IReadOnlyDictionary<string, IReadOnlyList<IPackage>> Designers,
    string OutputFolder,
    IReadOnlyList<Pack> Packs,
    IReadOnlyList<IDriftExtension>? Extensions = null)
{
    /// <summary>
    /// Each designer's packages from other applications that it references, by designer name: read for what they say, as
    /// a Service Proxy's target operations, and never claimed on, since their code is another application's.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<IPackage>> References { get; init; } = new Dictionary<string, IReadOnlyList<IPackage>>();

    /// <summary>
    /// Each Codebase Structure element's folder, by the element's or package's id, relative to <see cref="OutputFolder"/>
    /// with <c>/</c> separators, as Intent resolves its output targets: a project's Relative Location, and a solution or
    /// solution folder that is no folder of its own. Drift Scope rows and rule elements are relative to their element's
    /// folder. An element it doesn't name is its parent's folder joined with its name.
    /// </summary>
    public IReadOnlyDictionary<string, string> FolderPaths { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Keep what the code's read produced, in this process, for the next run over the same output folder, and reuse what the
    /// last one kept when nothing it depends on has changed: every file's path, size and last-write time, the Drift Scope's
    /// rows, and the languages and code readers. For a host whose process outlives a run, as the Software Factory's does.
    /// The read is held in memory between runs, one per output folder.
    /// </summary>
    public bool KeepCode { get; init; }

    /// <summary>
    /// The application's Suppression Files as the host read them, each with its entries or why it can't be read: a rule's known
    /// violations and approvals. A file is its rule element's by the short id ending its name (<see cref="SuppressionFiles.FileName"/>).
    /// </summary>
    public IReadOnlyList<SuppressionFile> Suppressions { get; init; } = [];

    /// <summary>The folder holding the Suppression Files, as findings name it for whoever adds to one: <c>intent/Ordering/Suppressions</c>.</summary>
    public string SuppressionsFolder { get; init; } = "Suppressions";

    /// <summary>
    /// The application's Intent metadata folder (its <c>Intent.Metadata</c>, beside its <c>.application.config</c>), absolute:
    /// where a design rule reads a designer's model as it was at the base (<see cref="Extensions.ChangeBase.ModelOf"/>). Null
    /// when the host doesn't say, and no model is read at the base.
    /// </summary>
    public string? MetadataFolder { get; init; }

    /// <summary>
    /// The solution's other applications, which a design rule reads for what they rely on in this one: the subscribers of a
    /// published message and their own copies of it (guardrails plan, decision 26). None when the host doesn't say.
    /// </summary>
    public IReadOnlyList<SolutionApplication> Solution { get; init; } = [];

    /// <summary>
    /// The stereotypes each designer's installed modules define, by designer name: what the model could state. A value the
    /// model leaves unset is asked for (<c>unmodelled.value</c>) only where the designer defines the stereotype that would
    /// state it, so a Validations Not Empty isn't asked of a Services designer no installed module gives Validations. A designer
    /// it doesn't name, or all of them when null, is taken to define every stereotype a vocabulary names.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlySet<string>>? StereotypesDefined { get; init; }

    /// <summary>
    /// Stops the run, with an <see cref="OperationCanceledException"/>, at its next checkpoint once cancelled: each file a
    /// language reads, each code reader, each claim, rule and opt-in rule, and before the links. A cancelled read isn't kept.
    /// </summary>
    public CancellationToken CancellationToken { get; init; }

    /// <summary>
    /// Told what the run starts on as it starts it, for a host to show while the run is going: reading the code, reading the
    /// claims, the rules, each opt-in rule, and linking. The Software Factory writes each to its log, so a long run shows the
    /// step it is on.
    /// </summary>
    public Action<string>? Progress { get; init; }
}
