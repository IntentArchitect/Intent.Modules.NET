using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Requests;

namespace Intent.Modules.Common.DriftEngine.Stacks.Pipelinr;

/// <summary>
/// Pipelinr's code (Java, package <c>an.awesome.pipelinr</c>, MediatR's counterpart) for the requests <c>intent.cqrs</c> claims:
/// a request's result is the <c>R</c> of the <c>Command&lt;R&gt;</c> it implements (a <c>Voidy</c> result returns nothing), and its
/// handler is the class that implements <c>Command.Handler&lt;C, R&gt;</c> for it, with that result. It answers only for a
/// <c>Command</c> the file imports from Pipelinr (by the type, or the whole package), or qualifies so.
/// </summary>
public sealed class PipelinrExtension : IDriftExtension
{
    public string Id => "intent.pipelinr";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["java"];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new MarkerResultReader(MarkerFramework.Pipelinr), new MarkerHandlerReader(MarkerFramework.Pipelinr)];
}
