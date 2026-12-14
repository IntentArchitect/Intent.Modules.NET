using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modelers.UI.Api;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.RazorBuilder;

namespace Intent.Modules.Blazor.Api;

public interface IRazorComponentBuilderProvider
{
    void Register(string elementSpecializationId, IRazorComponentBuilder componentBuilder);
    //void BuildComponents(IEnumerable<IElement> components, IRazorFileNode node);
    IEnumerable<IRazorFileNode> BuildComponent(IElement component, IRazorFileNode node);
}

public interface IRazorComponentBuilder
{
    IEnumerable<IRazorFileNode> BuildComponent(IElement component, IRazorFileNode parentNode);
}

public class RazorComponentBuilderProvider : IRazorComponentBuilderProvider
{
    public IRazorComponentTemplate ComponentTemplate { get; }
    private readonly Dictionary<string, IRazorComponentBuilder> _componentRenderers = new();
    private List<IRazorComponentInterceptor> _interceptors = [];
    private static readonly HashSet<Type> ComponentTypesWhichHaveConfiguredRazor = [];

    public RazorComponentBuilderProvider(IRazorComponentTemplate template)
    {
        // No builder is registered by default. Display Component, whose builder used to be registered here,
        // lives in Intent.Modelers.UI.Core, which this module may not reference (D6). Component libraries
        // register their own builders via Register(); nothing walks a view tree to invoke them any more.
        ComponentTemplate = template;
    }

    public void Register(string elementSpecializationId, IRazorComponentBuilder componentBuilder)
    {
        _componentRenderers[elementSpecializationId] = componentBuilder;
    }

    public void AddInterceptor(IRazorComponentInterceptor interceptor)
    {
        _interceptors.Add(interceptor);
    }

    public IRazorComponentBuilder ResolveFor(IElement component)
    {
        if (!_componentRenderers.ContainsKey(component.SpecializationTypeId))
        {
            return new EmptyElementRenderer(this, ComponentTemplate);
        }
        return _componentRenderers[component.SpecializationTypeId];
    }

    public void BuildComponents(IEnumerable<IElement> components, IRazorFileNode node)
    {
        foreach (var component in components)
        {
            BuildComponent(component, node);
        }
    }

    public IEnumerable<IRazorFileNode> BuildComponent(IElement component, IRazorFileNode node)
    {
        var razorComponentBuilder = ResolveFor(component);

        var builtComponent = razorComponentBuilder.BuildComponent(component, node);

        foreach (var interceptor in _interceptors)
        {
            interceptor.Handle(component, builtComponent, node);
        }

        return builtComponent;
    }
}

public static class EventBindingHelper
{
    public static string? ToLambda(this ICSharpExpression? invocation, string? parameter = null)
    {
        if (invocation == null)
        {
            return null;
        }

        return $"({parameter ?? ""}) => {invocation}";
    }
}
