using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Intent.Engine;
using Intent.Modelers.UI.Api;
using Intent.Modules.Blazor.Api;
using Intent.Modules.Blazor.Settings;
using Intent.Modules.Blazor.Templates.Templates.Client.RazorLayoutCodeBehind;
using Intent.Modules.Blazor.Templates.Templates.Common.ThemeService;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.RazorBuilder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.CSharp.VisualStudio;
using Intent.Modules.Common.Templates;
using Intent.Modules.Common.Types.Api;
using Intent.RoslynWeaver.Attributes;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.RazorTemplatePartial", Version = "1.0")]

namespace Intent.Modules.Blazor.Templates.Templates.Client.RazorLayout
{
    /// <summary>
    /// A Razor template.
    /// </summary>
    [IntentManaged(Mode.Fully, Body = Mode.Merge, Signature = Mode.Ignore, Comments = Mode.Fully)]
    public class RazorLayoutTemplate : RazorComponentTemplateBase<LayoutModel>
    {
        /// <inheritdoc cref="IntentTemplateBase.Id"/>
        [IntentManaged(Mode.Fully)]
        public const string TemplateId = "Intent.Blazor.Templates.Client.RazorLayoutTemplate";

        /// <summary>
        /// Creates a new instance of <see cref="RazorLayoutTemplate"/>.
        /// </summary>
        [IntentManaged(Mode.Ignore, Signature = Mode.Fully)]
        public RazorLayoutTemplate(IOutputTarget outputTarget, LayoutModel model) : base(TemplateId, outputTarget, model)
        {
            RazorFile = IRazorFile.Create(this, $"{Model.Name}")
                .Configure(file =>
                {
                    file.AddInheritsDirective("LayoutComponentBase");

                    ComponentBuilderProvider.BuildComponent(Model.InternalElement, file);

                    var block = GetCodeBehind();
                    block.AddCodeBlockMembers(this, Model.InternalElement);
                    AddThemeToggleMembers(block);
                })
                // The plain shell is a fallback, so it runs last: after every OnBuild, a component library
                // (MudBlazorInstaller, for one) has had its chance to write the layout's markup, and this only
                // fills in when nothing did. Keying it off the output rather than off "a component library is
                // installed" matters: with that module check, an app with Intent.Modelers.UI.Core but no library
                // writing a shell would get a layout with no @Body, and no page would render.
                .AfterBuild(file =>
                {
                    if (file.ChildNodes.Any(x => x is IHtmlElement))
                    {
                        return;
                    }

                    file.AddHtmlElement("div", div =>
                    {
                        div.AddAttribute("class", "ux-app-shell");

                        if (LayoutRegions.Of(Model, LayoutRegions.Header) is not null)
                        {
                            div.AddHtmlElement($"{Model.Name}Header");
                        }

                        if (LayoutRegions.Of(Model, LayoutRegions.Sider) is not null)
                        {
                            div.AddHtmlElement($"{Model.Name}Sider");
                        }

                        div.AddHtmlElement("main", main =>
                        {
                            main.AddAttribute("class", "ux-app-content");
                            main.WithText("@Body");
                        });

                        if (LayoutRegions.Of(Model, LayoutRegions.Footer) is not null)
                        {
                            div.AddHtmlElement($"{Model.Name}Footer");
                        }
                    });
                });
        }

        /// <inheritdoc />
        [IntentManaged(Mode.Ignore)]
        public sealed override IRazorFile RazorFile { get; }

        protected override string CodeBehindTemplateId => RazorLayoutCodeBehindTemplate.TemplateId;

        /// <inheritdoc />
        [IntentManaged(Mode.Ignore)]
        protected override RazorFileConfig DefineRazorConfig()
        {
            var config = RazorFile.GetConfig();
            return new RazorFileConfig(config.ClassName, @namespace: config.Namespace, 
                relativeLocation: config.LocationInProject,
                overwriteBehaviour: Intent.Templates.OverwriteBehaviour.OverwriteDisabled)
                .WithAIContext(GetIntentionContext());
        }

        /// <summary>
        /// The code-behind backing a theme toggle: the ThemeService and IJSRuntime injections, the cascading
        /// HttpContext, the IsDarkMode property the layout's markup binds to, and the first-render wiring that
        /// restores the saved theme.
        /// <para>
        /// This used to be emitted by MudBlazor's LayoutComponentBuilder, alongside the MudThemeProvider tag.
        /// When view-tree rendering was removed the markup became the developer's (it is preserved, and already
        /// contains the tag), but the code-behind is still generated — so it had to move here or MainLayout.razor
        /// would bind @IsDarkMode to a member nothing produced. It belongs here rather than in a component
        /// library: ThemeService, the EnableThemeToggle setting and every type below are this module's own, with
        /// nothing MudBlazor-specific about them.
        /// </para>
        /// <para>
        /// HttpContext needs no package reference — the Web SDK's framework reference provides it. The old
        /// builder added Microsoft.AspNetCore.Http.Abstractions 2.3.x, which was redundant on a modern target.
        /// </para>
        /// </summary>
        private void AddThemeToggleMembers(IBuildsCSharpMembers code)
        {
            // ThemeServiceTemplate.CanRunTemplate() is false when the toggle is off, so GetTypeName would fail
            // to resolve a template instance that was never registered. Gate before touching it.
            if (!ExecutionContext.GetSettings().GetBlazor().EnableThemeToggle())
            {
                return;
            }

            code.AddProperty(code.File.Template.GetTypeName(ThemeServiceTemplate.TemplateId), "_themeService", prop =>
            {
                prop.WithInitialValue("default!");
                prop.AddAttribute(code.File.Template.UseType("Microsoft.AspNetCore.Components.Inject"));
                prop.Public();
            });

            code.AddProperty(code.File.Template.UseType("Microsoft.JSInterop.IJSRuntime"), "JS", prop =>
            {
                prop.WithInitialValue("default!");
                prop.AddAttribute(code.File.Template.UseType("Microsoft.AspNetCore.Components.Inject"));
                prop.Public();
            });

            // The cookie read (via the cascading HttpContext) only exists where the layout is in the server project,
            // i.e. Interactive Server. With WebAssembly or Auto the layout lives in the .Client project, which has
            // no Microsoft.AspNetCore.Http (Blazor WebAssembly SDK), so emitting HttpContext there doesn't compile;
            // the layout reads the theme from ThemeService alone.
            var layoutIsOnServer = ExecutionContext.GetSettings().GetBlazor().RenderMode().IsInteractiveServer();
            if (layoutIsOnServer)
            {
                code.AddProperty(code.File.Template.UseType("Microsoft.AspNetCore.Http.HttpContext?"), "HttpContext", prop =>
                {
                    prop.AddAttribute(code.File.Template.UseType("Microsoft.AspNetCore.Components.CascadingParameter"));
                    prop.Public();
                });
            }

            // Fully managed, unlike the rest of the Merge-mode code-behind: an existing layout's IsDarkMode keeps its old
            // body otherwise. A 1.x client layout's read the HttpContext that is no longer emitted there, so the
            // upgraded app didn't compile (upgrade-path finding F32).
            code.AddProperty("bool", "IsDarkMode", prop =>
            {
                prop.AddAttribute(CSharpIntentManagedAttribute.Fully());
                prop.WithoutSetter();
                prop.Getter.WithExpressionImplementation(layoutIsOnServer
                    ? "HttpContext is not null ? !(HttpContext.Request.Cookies.TryGetValue(\"theme\", out var theme) && theme == \"light\") : _themeService.IsDark"
                    : "_themeService.IsDark");
                prop.Private().ReadOnly();
            });

            code.AddMethod(code.File.Template.UseType("System.Threading.Tasks.Task"), "OnAfterRenderAsync", method =>
            {
                method.Override().Async().Protected();
                method.AddParameter("bool", "firstRender");

                method.AddIfStatement("firstRender && RendererInfo.IsInteractive", @if =>
                {
                    @if.AddStatement("_themeService.OnChange += StateHasChanged;");
                    @if.AddAssignmentStatement("var saved",
                        new CSharpStatement(@"await JS.InvokeAsync<string>(""themeStorage.get"");"));
                    @if.AddIfStatement(@"saved == ""dark""", innerIf =>
                    {
                        innerIf.AddInvocationStatement("_themeService.SetDark", inv => inv.AddArgument("true"));
                    });
                    @if.AddElseIfStatement("saved == \"light\"", elseIf =>
                    {
                        elseIf.AddInvocationStatement("_themeService.SetDark", inv => inv.AddArgument("false"));
                    });
                    @if.AddIfStatement("!string.IsNullOrEmpty(saved)", stateIf =>
                    {
                        stateIf.AddInvocationStatement("StateHasChanged");
                    });
                });
            });

            code.AddMethod("void", "Dispose", method =>
            {
                method.AddStatement("_themeService.OnChange -= StateHasChanged;");
            });

            // Without the interface Blazor never calls Dispose, and the layout's OnChange subscription outlives it. It
            // goes on the code-behind, not the markup: the markup is written once and then the developer's, so an
            // existing layout would never get an @implements (upgrade-path finding F30).
            if (code is ICSharpClass @class)
            {
                @class.ImplementsInterface(code.File.Template.UseType("System.IDisposable"));
            }
        }

        private string GetIntentionContext()
        {
            var intention = new StringBuilder();
            AddThemeContent(intention);
            AddNavigationContext(intention);
            return intention.ToString();
        }

        private void AddThemeContent(StringBuilder intention)
        {
            if (!ExecutionContext.GetSettings().GetBlazor().EnableThemeToggle())
            {
                intention.AppendLine("This Layout does not have a ThemeToggle component in its Header, so it will not support theme toggling.");
                return;
            }

            intention.AppendLine("This Layout has a ThemeToggle component in its Header, so it will support theme toggling.");
        }

        private void AddNavigationContext(StringBuilder intention)
        {
            intention.AppendLine("This Layout's navigation consists of the following. Each item's region (Header/Sider/Footer/Profile) is stated in its own placement comment below and must be resolved from that text when populating a region file — this list is not pre-sorted by region:");
            foreach (var associationEnd in Model.InternalElement.AssociatedElements
                .Where(a => a.IsNavigationTargetEndModel()))
            {
                var navTarget = associationEnd.AsNavigationTargetEndModel();
                // A menu entry always leads to a Page — in 2.0 that is the element type, so AsPageModel() answers
                // null for anything else and the separate HasPage() check is no longer needed.
                var targetComponent = navTarget?.Association?.SourceEnd?.InternalElement?.ParentElement?.AsPageModel();

                if (targetComponent is null)
                {
                    continue;
                }

                var pageRoute = targetComponent.GetPage().Route();
                var line = new StringBuilder($"- a navigation link to the {targetComponent.Name} with route '{pageRoute}'");
                line.Append(DescribeSecurity(targetComponent.InternalElement.GetSecurity()));
                line.Append(string.IsNullOrWhiteSpace(navTarget.Comment)
                    ? " (no placement comment - defaults to Sider)"
                    : $" (placement comment: \"{navTarget.Comment}\")");
                intention.AppendLine(line.ToString());
            }
        }

        /// <summary>
        /// Describes a target page's effective security for the AI: every requirement (all of them must be met),
        /// or that the page is public. Nothing is said when the model states nothing.
        /// </summary>
        private static string DescribeSecurity(UISecurity security)
        {
            if (security.IsUnsecured)
            {
                return " that is public (anonymous access is allowed)";
            }

            if (!security.IsSecured)
            {
                return string.Empty;
            }

            var requirements = security.Requirements.Select(requirement =>
            {
                if (requirement.IsAuthenticatedOnly)
                {
                    return "a signed-in user";
                }

                var parts = new List<string>();
                if (requirement.Roles.Count > 0)
                {
                    parts.Add($"role(s): {string.Join(" or ", requirement.Roles)}");
                }

                if (requirement.Policy is not null)
                {
                    parts.Add($"policy: {requirement.Policy}");
                }

                return string.Join(" and ", parts);
            }).ToList();

            return requirements.Count == 1
                ? $" that requires authorization ({requirements[0]})"
                : $" that requires authorization, and every one of these must be met: {string.Join("; ", requirements)}";
        }

        /// <inheritdoc />
        [IntentManaged(Mode.Fully)]
        public override string TransformText() => RazorFile.ToString();
    }
}
