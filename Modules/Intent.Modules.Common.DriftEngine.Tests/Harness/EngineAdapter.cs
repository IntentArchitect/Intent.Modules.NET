using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;

namespace Intent.Modules.Common.DriftEngine.Tests.Harness;

/// <summary>What one engine run is given: a case's model, its code files written to a folder, and its packs.</summary>
/// <param name="Model">The case's <c>model</c> block. The adapter turns it into Intent's model objects (decision 2).</param>
/// <param name="OutputFolder">The folder standing for the application's output folder, holding the case's files.</param>
/// <param name="StockPacks">The stock packs and house extensions the case names, by id.</param>
/// <param name="InlinePacks">The case's own single-file packs.</param>
internal sealed record EngineInput(JsonNode Model, string OutputFolder, IReadOnlyList<string> StockPacks, IReadOnlyList<JsonNode> InlinePacks)
{
    /// <summary>The case's Suppression Files' text, by file name, read as the host reads them (<see cref="DriftInput.Suppressions"/>).</summary>
    public IReadOnlyDictionary<string, string> Suppressions { get; init; } = new Dictionary<string, string>();

    /// <summary>Keeps the read for the next run over the folder, as the Software Factory does (<see cref="DriftInput.KeepCode"/>).</summary>
    public bool KeepCode { get; init; }
}

/// <summary>
/// The one interface a phase plugs its engine into (acceptance-suite.md, The harness): given a run's input, the run
/// result as data (run-result.schema.json).
/// </summary>
internal interface IDriftEngineAdapter
{
    JsonNode Run(EngineInput input);

    /// <summary>Runs over a real codebase's own model and code, read in place.</summary>
    JsonNode RunCodebase(Codebase codebase);

    /// <summary>Why the engine can't run a case yet, or null when it can.</summary>
    string? CannotRun(AcceptanceCase @case);
}

/// <summary>The engine the suite runs against.</summary>
internal static class EngineUnderTest
{
    public const string NotYet = "The engine arrives in phase 1.";

    public static IDriftEngineAdapter? Current { get; } = new DriftEngineAdapter();
}

/// <summary>
/// Intent.Modules.Common.DriftEngine.Core behind the suite. It runs the cases whose kinds and packs it has; the rest stay
/// skipped, each saying what it waits for.
/// </summary>
internal sealed class DriftEngineAdapter : IDriftEngineAdapter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // The core's and stock designer packs' kinds, and every stock extension's, in code or in its packs.
    private static readonly IReadOnlySet<string> Kinds = new[] { "intent.core", "intent.domain", "intent.services", "intent.ui" }.SelectMany(x => Pack.Stock(x)!.Kinds)
        .Concat(StockExtensions.All.SelectMany(x => x.Kinds.Concat(x.Packs.SelectMany(p => p.Kinds))))
        .Select(x => x.Kind)
        .ToHashSet(StringComparer.Ordinal);

    private static readonly IReadOnlySet<string> Frameworks = new HashSet<string>(StringComparer.Ordinal)
    {
        "intent.efcore", "intent.aspnetcore", "intent.jpa", "intent.springmvc", "intent.mediatr", "intent.mediator", "intent.pipelinr", "intent.wolverine", "intent.nservicebus"
    };

    public JsonNode Run(EngineInput input)
    {
        // A stock pack is the engine's data or a stock extension's.
        var packs = input.StockPacks.Select(x => Pack.Stock(x)).OfType<Pack>().Concat(input.InlinePacks.Select(Pack.Parse)).ToList();
        // The languages and the vocabularies that read no code (intent.rdbms, intent.http: a case's intent.domain and
        // intent.services) always; a framework's extension only when the case names it, so a case can leave a kind unread.
        // A member's serialized name is read from its own language's attributes, whatever framework the case names, so it comes
        // with the languages. What a handler handles, sends, publishes, invokes and acts on is read from any framework's code,
        // so it comes with each. .NET's own HTTP and gRPC clients are read wherever their code is, as a case's house pack gives
        // a proxy's vocabulary and leaves the reading to them; Blazor's, MVC's views', MAUI's views, the MVVM Toolkit's messenger, Vue's, React's, Angular's and AngularJS's components come with the
        // User Interface vocabulary, and a case with a house designer's pack names intent.vue or intent.react to have that stack
        // read its claims. The TypeScript modules, stores and proxies any front end writes come with either, and SignalR's
        // JavaScript client with the User Interface vocabulary.
        // A house extension comes last, as a module's is registered after the stock ones, so its readers are asked first.
        var ui = input.StockPacks.Contains("intent.ui") ? ["intent.blazor", "intent.mvc", "intent.mvvmtoolkit", "intent.maui", "intent.typescript.ui", "intent.vue", "intent.react", "intent.angular", "intent.angularjs", "intent.signalr"]
            : input.StockPacks.Any(x => x is "intent.vue" or "intent.react" or "intent.angular" or "intent.angularjs") ? new[] { "intent.typescript.ui" } : [];
        // The Constraints vocabulary's own reader only leaves a constraint no framework's reader answered for not checked.
        var extensions = StockExtensions.All.Where(x => !x.ClaimReaders.Any() || x.Id is "intent.serialization" or "intent.proxies" or "intent.constraints")
            .Concat(ui.Select(StockExtensions.Find).OfType<IDriftExtension>())
            .Concat(input.StockPacks.Select(StockExtensions.Find).OfType<IDriftExtension>())
            .Concat(input.StockPacks.Any(Frameworks.Contains) ? [StockExtensions.Find("intent.messaging")!, StockExtensions.Find("intent.interactions")!] : [])
            .Concat(input.StockPacks.Select(HouseExtensions.Find).OfType<IDriftExtension>())
            .Distinct()
            .ToList();
        var designers = FixtureModel.Build(input.Model, out var references);
        // A model may say which stereotypes each designer's modules define, as Intent does; without it every one is.
        var defined = (input.Model["stereotypesDefined"] as JsonObject)?.ToDictionary(x => x.Key,
            x => (IReadOnlySet<string>)x.Value!.AsArray().Select(name => name!.GetValue<string>()).ToHashSet(StringComparer.Ordinal));
        // A model may say where Intent resolves a Codebase Structure element's folder, as a project's Relative Location does.
        var folderPaths = (input.Model["folderPaths"] as JsonObject)?.ToDictionary(x => x.Key, x => x.Value!.GetValue<string>()) ?? new Dictionary<string, string>();
        // A model may say its references aren't handed to the engine ("referencesInjected": false), as in a Software Factory run,
        // where Intent gives a designer only its own packages: the engine reaches them through what the model points into.
        var injected = input.Model["referencesInjected"]?.GetValue<bool>() ?? true;
        var result = DriftEngine.Run(new DriftInput(designers, input.OutputFolder, packs, extensions)
        {
            References = injected ? references : new Dictionary<string, IReadOnlyList<Intent.Metadata.Models.IPackage>>(),
            Suppressions = SuppressionText.Files(input.Suppressions), StereotypesDefined = defined, KeepCode = input.KeepCode, FolderPaths = folderPaths
        });
        var node = JsonSerializer.SerializeToNode(result, Options)!;
        // The Suppression Files the run would save, each entry as the file holds it.
        if (result.Suppressions.Count > 0)
        {
            node["suppressions"] = new JsonObject(result.Suppressions.Select(x => KeyValuePair.Create(x.Key,
                (JsonNode?)new JsonArray(x.Value.Select(e => JsonNode.Parse(SuppressionFiles.Entry(e))).ToArray()))));
        }

        return node;
    }

    public JsonNode RunCodebase(Codebase codebase)
    {
        Assert.Skip("A real codebase's model is read through the Software Factory's metadata API, which the engine isn't hosted in yet.");
        return null!;
    }

    /// <summary>Cases whose engine work isn't one of the checks below, each with what it waits for.</summary>
    private static readonly IReadOnlyDictionary<string, string> WaitingOn = new Dictionary<string, string>
    {
        ["optin/unmodelled.interaction#java-storefront-links"] =
            "Vue <script setup> code isn't read as a unit yet, so its calls aren't the component's, and a router's route records aren't nodes a find path can reach one by one (front end).",
    };

    public string? CannotRun(AcceptanceCase @case)
    {
        // A case runs whatever phase it names once the engine has its kinds, packs, rules and language: a phase says when a
        // case was planned for, not whether what it checks is built.
        var meta = @case.Meta!;
        if (meta.Texts("kinds").Concat(@case.Expect.Items("claims").Select(x => x.Text("kind")!)).FirstOrDefault(x => !Kinds.Contains(x)) is { } kind)
        {
            return $"The engine has no rule for {kind} yet.";
        }

        if (WaitingOn.GetValueOrDefault(@case.FullId) is { } waiting)
        {
            return waiting;
        }

        var inline = @case.Packs.Select(x => x.Text("id")).ToHashSet(StringComparer.Ordinal);
        // NServiceBus's handlers, sends and publishes are read by the framework-neutral messaging and interactions readers, so a
        // case naming it has what it needs without a pack of its own.
        if (meta.Texts("packs").FirstOrDefault(x => Pack.Stock(x) is null && StockExtensions.Find(x) is null && HouseExtensions.Find(x) is null
                                                    && !inline.Contains(x) && x is not "intent.nservicebus") is { } pack)
        {
            return $"The engine doesn't ship {pack} yet.";
        }

        if (meta.Text("language") is { } language && language is not ("csharp" or "java" or "python" or "typescript" or "protobuf"))
        {
            return $"The engine has no {language} reader yet.";
        }

        return null;
    }
}
