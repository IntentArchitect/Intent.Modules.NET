using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.TypeScriptUi;

namespace Intent.Modules.Common.DriftEngine.Stacks.Nuxt;

/// <summary>
/// Reads a Nuxt app's front end on top of <c>intent.vue</c>: Nuxt's file-system conventions state what vue-router's records
/// and a component's imports state in a plain Vue app, so its pages are route records (<see cref="NuxtSite"/>), its
/// <c>&lt;NuxtPage&gt;</c> a router view, its components registered by their folders and names, and its auto-imports
/// imports (the TypeScript reader binds them, <see cref="NuxtProject"/>). This extension says what only Nuxt's folders say: a
/// <c>layouts/</c> component is a Layout and <c>error.vue</c> a Page, and that a page route middleware guards has no
/// standard security to read. Registered after <c>intent.vue</c>, so it is asked first, and answers only for Nuxt's code.
/// </summary>
public sealed class NuxtExtension : IDriftExtension
{
    public string Id => "intent.nuxt";

    public IReadOnlyCollection<string> ReadsLanguages { get; } = ["typescript", "vue-markdown"];

    public IEnumerable<ICodeReader> Readers { get; } = [new NuxtReader()];

    public IEnumerable<IClaimReader> ClaimReaders { get; } = [new NuxtComponents()];
}

/// <summary>Reads <see cref="NuxtSite"/> once the TypeScript language has read the code, and registers its components' tags.</summary>
internal sealed class NuxtReader : ICodeReader
{
    public void Read(CodeGraph graph)
    {
        if (NuxtSite.Of(graph) is { Components.Count: > 0 } site)
        {
            graph.Set(new UiCode.RegisteredComponents(site.Components));
        }
    }
}

/// <summary>
/// What Nuxt's folders say a component is, and that a guarded page's security can't be read: <c>layouts/</c> holds Layouts,
/// <c>error.vue</c> is the Page Nuxt shows for an error. Which route middleware secures a page is the app's own convention, as
/// an Angular guard is, so a page named middleware runs before, or one every page's global middleware runs before, is
/// <c>noRule</c>; with none, <c>intent.vue</c> reads <c>None</c> from silence.
/// </summary>
internal sealed class NuxtComponents : IClaimReader
{
    public IReadOnlyCollection<string> Kinds { get; } = ["component.kind", "security", "security.roles", "security.policy"];

    public ClaimReading? Read(ClaimContext context)
    {
        var type = context.Type ?? context.TypeOf(context.Element);
        if (type is not { Kind: "component" } || NuxtSite.Of(context.Code) is not { } site || NuxtProjects.Of(context.Code)?.For(type.At.File) is not { IsNuxt: true } app)
        {
            return null;
        }

        if (context.Kind == "component.kind")
        {
            if (site.Layouts.Contains(type.At.File))
            {
                return ClaimReading.Compared("Layout", type.At, context.Expected == "Layout");
            }

            return site.ErrorPages.Contains(type.At.File) ? ClaimReading.Compared("Page", type.At, context.Expected == "Page") : null;
        }

        if (site.Pages.FirstOrDefault(x => x.Component == type) is not { } page)
        {
            return null;
        }

        if (page.Middleware.Count > 0 || site.Guarded.Contains(app))
        {
            var why = page.Middleware.Count > 0 ? $"its route middleware ({string.Join(", ", page.Middleware)})" : "the app's global route middleware";
            return ClaimReading.CantVerify("noRule", $"Nuxt has no standard way to secure a page: whether {why} secures it is the app's own convention, which a house reader says.", type.At);
        }

        return null;
    }
}
