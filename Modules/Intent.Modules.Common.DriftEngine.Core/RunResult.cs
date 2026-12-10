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
}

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
    /// Each known violations list (<see cref="DriftInput.KnownViolations"/>) this run changed, by its file name, with its new
    /// text for the host to stage: a violation fixed is removed, one that moved is where it is now. A list never gains an
    /// entry here.
    /// </summary>
    public IReadOnlyDictionary<string, string> KnownViolations { get; init; } = new Dictionary<string, string>();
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
    /// The rule elements' known violations lists, by file name, with their text (<see cref="KnownViolationList"/>): a rule's
    /// violations the code had when it was turned on, which it doesn't report. A list is its rule element's by the
    /// <c>__</c> and first eight characters of the element's id that end its name: <c>Ordering.Domain__1a2b3c4d.json</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> KnownViolations { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// The folder holding the known violations lists, as findings name it for whoever adds to one: <c>intent/Ordering/KnownViolations</c>.
    /// </summary>
    public string KnownViolationsFolder { get; init; } = "KnownViolations";

    /// <summary>
    /// The rule elements' decision lists, by file name, with their text (<see cref="DecisionList"/>): what a rule found that a
    /// person accepted, which it doesn't report. A list is its rule element's as a known violations list is, by the <c>__</c>
    /// and first eight characters of the element's id that end its name. A run only reads them.
    /// </summary>
    public IReadOnlyDictionary<string, string> Decisions { get; init; } = new Dictionary<string, string>();

    /// <summary>The folder holding the decision lists, as findings name it for whoever adds to one: <c>intent/Ordering/Decisions</c>.</summary>
    public string DecisionsFolder { get; init; } = "Decisions";

    /// <summary>
    /// Who a finding's decision line says accepted it, for whoever adds it once the user does. Null for the git user the
    /// output folder's repository names, else the operating system's.
    /// </summary>
    public string? DecidedBy { get; init; }

    /// <summary>The date a finding's decision line gives. Null for today's.</summary>
    public DateOnly? Today { get; init; }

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
