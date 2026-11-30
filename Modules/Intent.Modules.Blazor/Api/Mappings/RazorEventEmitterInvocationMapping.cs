using System.Linq;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Mapping;
using Intent.Modules.Common.CSharp.Templates;

namespace Intent.Modules.Blazor.Api.Mappings;

public class RazorEventEmitterInvocationMapping : CSharpMappingBase
{
    public RazorEventEmitterInvocationMapping(MappingModel model, ICSharpTemplate template) : base(model, template)
    {
    }

    public override CSharpStatement GetSourceStatement(bool? targetIsNullable = default)
    {
        var invocation = new CSharpInvocationStatement(base.GetSourceStatement(targetIsNullable), "InvokeAsync");
        var arguments = Children.Select(x => x.GetSourceStatement()).ToList();
        if (arguments.Count > 1)
        {
            // EventCallback<T>.InvokeAsync takes a single argument; an emitter with several Parameters is typed as a
            // tuple of them (RazorFileExtensions.GetEventCallbackType), so pass them as one.
            invocation.AddArgument(new CSharpStatement($"({string.Join(", ", arguments.Select(x => x.ToString()))})"));
        }
        else
        {
            foreach (var argument in arguments)
            {
                invocation.AddArgument(argument);
            }
        }

        return new CSharpAwaitExpression(invocation);
    }
}
