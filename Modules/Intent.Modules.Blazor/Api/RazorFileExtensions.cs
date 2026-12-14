using Intent.Exceptions;
using Intent.Metadata.Models;
using Intent.Modelers.UI.Api;
using Intent.Modules.Blazor.Api.Mappings;
using Intent.Modules.Blazor.Settings;
using Intent.Modules.Blazor.Templates;
using Intent.Modules.Blazor.Templates.Templates.Client.RazorLayout;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Interactions;
using Intent.Modules.Common.CSharp.Mapping;
using Intent.Modules.Common.CSharp.RazorBuilder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.Modules.Common.TypeResolution;
using Intent.Modules.Constants;
using Intent.Templates;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace Intent.Modules.Blazor.Api;

public static class RazorFileExtensions
{
    // Intent.Blazor.HttpClients' client interface template, by role: this module doesn't reference HttpClients.
    private const string HttpClientsServiceContractRole = "Blazor.HttpClient.ServiceContract";

    public static IHtmlElement SelectHtmlElement(this IRazorFile razorFile, string selector)
    {
        return razorFile.SelectHtmlElements(selector).SingleOrDefault();
    }

    public static IEnumerable<IHtmlElement> SelectHtmlElements(this IRazorFile razorFile, string selector)
    {
        return razorFile.ChildNodes.OfType<IHtmlElement>().SelectHtmlElements(selector.Split("/", StringSplitOptions.RemoveEmptyEntries));
    }

    public static IEnumerable<IHtmlElement> SelectHtmlElements(this IEnumerable<IHtmlElement> nodes, string[] parts)
    {
        var firstPart = parts.FirstOrDefault();
        var foundNodes = nodes.Where(x => x.Name == firstPart).ToList();
        foreach (var found in foundNodes)
        {
            if (parts.Length == 1)
            {
                yield return found;
            }

            foreach (var foundChildren in found.ChildNodes.OfType<IHtmlElement>().SelectHtmlElements(parts.Skip(1).ToArray()))
            {
                yield return foundChildren;
            }
        }
    }

    public static string InjectServiceProperty(this IBuildsCSharpMembers block, string fullyQualifiedTypeName, string? propertyName = null)
    {
        var type = block.Template.UseType(fullyQualifiedTypeName);
        propertyName ??= type.Length > 2 && type[0] == 'I' && char.IsUpper(type[1]) ? type[1..] : type; // remove 'I' prefix if necessary.

        if (block is IRazorCodeBlock razorCodeBlock)
        {
            razorCodeBlock.RazorFile.AddInjectDirective(fullyQualifiedTypeName, propertyName);
        }
        else if (block is ICSharpClass @class)
        {
            if (@class.Properties.Any(x => x.Type == type))
            {
                return propertyName;
            }
            @class.AddProperty(
                type: type,
                name: propertyName ?? type,
                configure: property =>
                {
                    property.AddAttribute(block.Template.UseType("Microsoft.AspNetCore.Components.Inject"));
                    property.WithInitialValue("default!");
                });
        }
        return propertyName;
    }

    /// <summary>
    /// Whether a method body the developer owns in this code block's file on disk — one marked
    /// <c>[IntentManaged(..., Body = Mode.Ignore)]</c> or <c>[IntentIgnoreBody]</c> — uses <paramref name="memberName"/>.
    /// <para>
    /// A legacy-compatibility layer, for an injection the model doesn't imply. The Merge-mode code-behind drops a member
    /// an earlier run generated once nothing asks for it, and a protected body can still use it: an upgraded 1.x
    /// screen's hand-written bodies report errors through the <c>Snackbar</c> MudBlazor 2.x injected for its own
    /// try/catch, and losing it broke the build (upgrade-path finding F29). An injector calls this to keep such a member
    /// while code the developer owns still uses it; it stops being kept once that code no longer names it. An injection
    /// the model implies (a modelled navigation's <c>NavigationManager</c>) is injected from the model instead. It reads
    /// the file as text, so it only answers whether the name appears in a protected body.
    /// </para>
    /// </summary>
    public static bool ProtectedBodiesReference(this IBuildsCSharpMembers block, string memberName)
    {
        if (block.Template is not IIntentTemplate template || !template.TryGetExistingFileContent(out var content))
        {
            return false;
        }

        var usage = new Regex($@"\b{Regex.Escape(memberName)}\b");
        foreach (Match attribute in ProtectedBodyAttribute.Matches(content))
        {
            if (usage.IsMatch(GetMemberBody(content, attribute.Index + attribute.Length)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether this code block's file on disk already declares <paramref name="methodName"/> as <c>async</c>.
    /// <para>
    /// An operation is otherwise made async only when its name ends in "Async" or its generated body awaits, so a
    /// handler whose <c>async Task</c> came from elsewhere — MudBlazor 2.x's view-tree builders, or the developer — was
    /// regenerated as <c>void</c>. The weaver keeps the method's <c>async</c> modifier and its awaiting body, which left an
    /// <c>async void</c> handler: it compiles, but Blazor doesn't await it, so the screen isn't re-rendered when it finishes
    /// and its exceptions bypass the component. Keeping such a method <c>async Task</c> keeps the code behaving as it did,
    /// and repairs an <c>async void</c> an earlier run left behind. It reads the file as text, so it only answers whether a
    /// declaration of that name carries <c>async</c>.
    /// </para>
    /// </summary>
    public static bool ExistingMethodIsAsync(this IBuildsCSharpMembers block, string methodName)
    {
        if (block.Template is not IIntentTemplate template || !template.TryGetExistingFileContent(out var content))
        {
            return false;
        }

        var declaration = new Regex(
            $@"(?m)^[ \t]*(?:(?:private|protected|public|internal|static|override|virtual|new|sealed|unsafe)\s+)*async\s+[\w<>\[\],.?\s]+?\s+{Regex.Escape(methodName)}\s*\(");
        return declaration.IsMatch(content);
    }

    private static readonly Regex ProtectedBodyAttribute =
        new(@"\[\s*(?:IntentManaged\s*\([^\]]*Body\s*=\s*Mode\.Ignore[^\]]*\)|IntentIgnoreBody(?:\s*\(\s*\))?)\s*\]", RegexOptions.Compiled);

    /// <summary>
    /// The body of the member declared after <paramref name="start"/>: a braced block, matched brace for brace, or an
    /// expression body up to its semicolon.
    /// </summary>
    private static string GetMemberBody(string content, int start)
    {
        var brace = content.IndexOf('{', start);
        var arrow = content.IndexOf("=>", start, StringComparison.Ordinal);
        if (arrow >= 0 && (brace < 0 || arrow < brace))
        {
            var end = content.IndexOf(';', arrow);
            return end < 0 ? content[arrow..] : content[arrow..end];
        }

        if (brace < 0)
        {
            return string.Empty;
        }

        var depth = 0;
        for (var i = brace; i < content.Length; i++)
        {
            if (content[i] == '{')
            {
                depth++;
            }
            else if (content[i] == '}' && --depth == 0)
            {
                return content[brace..(i + 1)];
            }
        }

        return content[brace..];
    }

    public static void AddCodeBlockMembers(this IBuildsCSharpMembers block, IRazorComponentTemplate template, IElement componentElement)
    {
        foreach (var child in componentElement.ChildElements)
        {
            if (child.IsPropertyModel())
            {
                // Blazor binds an enum route or query parameter through a string, and can't bind some query types at
                // all: see BlazorParameterBinding.
                BlazorParameterBinding.EnsureQueryParameterIsBindable(child.AsPropertyModel());
                if (BlazorParameterBinding.IsStringBacked(child.AsPropertyModel()))
                {
                    BlazorParameterBinding.AddStringBackedProperty(block, child.AsPropertyModel());
                    continue;
                }

                block.AddProperty(block.Template.GetTypeName(child.TypeReference), child.Name.ToPropertyName(), property =>
                {
                    property.RepresentsModel(child);
                    if (!string.IsNullOrWhiteSpace(child.Value))
                    {
                        property.WithInitialValue(child.Value);
                    }
                    if (child.AsPropertyModel().HasBindable() || child.AsPropertyModel().HasRouteParameter())
                    {
                        property.AddAttribute(block.Template.UseType("Microsoft.AspNetCore.Components.Parameter"));
                    }
                    if (child.AsPropertyModel().HasQueryParameter())
                    {
                        property.AddAttribute(block.Template.UseType("Microsoft.AspNetCore.Components.SupplyParameterFromQuery"));
                    }
                });
            }

            if (child.IsEventEmitterModel())
            {
                block.AddProperty(GetEventCallbackType(block.Template, child.AsEventEmitterModel()), child.Name.ToPropertyName(), property =>
                {
                    if (child.AsEventEmitterModel().HasBindable())
                    {
                        property.AddAttribute(block.Template.UseType("Microsoft.AspNetCore.Components.Parameter"));
                    }
                });
            }

            if (child.IsComponentOperationModel())
            {
                var operation = child.AsComponentOperationModel();
                var methodName = operation.Name.ToPropertyName();
                if (methodName is "OnInitialized" && operation.CallServiceOperationActionTargets().Any())
                {
                    methodName += "Async";
                }
                block.AddMethod(block.Template.GetTypeName(operation.TypeReference), methodName, method =>
                {
                    method.Private();
                    method.RepresentsModel(child);
                    method.AddMetadata("model", operation);
                    // An existing async method stays async Task, see ExistingMethodIsAsync.
                    if (methodName.EndsWith("Async", StringComparison.InvariantCultureIgnoreCase)/* && operation.CallServiceOperationActionTargets().Any()*/
                        || block.ExistingMethodIsAsync(methodName))
                    {
                        method.Async();
                    }

                    if (methodName is "OnInitializedAsync" or "OnInitialized") // TODO: add the others...
                    {
                        method.Protected().Override();
                    }
                    foreach (var parameter in operation.Parameters)
                    {
                        method.AddParameter(block.Template.GetTypeName(parameter.TypeReference), parameter.Name.ToParameterName(), param =>
                        {
                            if (parameter.Value != null)
                            {
                                param.WithDefaultValue(parameter.Value);
                            }
                        });
                    }
                    // NOTE: Needs to be in an OnBuild so that service invocations have been built and can be found through the CSharp reference system:
                    template.RazorFile.OnBuild(file =>
                    {
                        var mappingManager = template.CreateMappingManager();
                        mappingManager.SetFromReplacement(operation, null);

                        // if the name of the opperation parameter is not "ParameterName case" (camel case)
                        // then setup a mapping replacement to make it so. This caters for the cases where the operation parameter in the designer
                        // is not added as camelcase
                        foreach (var parameter in operation.Parameters
                            .Where(p => !p.Name?.Equals(p.Name?.ToParameterName(), StringComparison.InvariantCulture) ?? false))
                        {
                            mappingManager.SetFromReplacement(parameter, parameter.Name.ToParameterName());
                        }

                        var mappings = template.BindingManager.ViewBinding?.MappedEnds.Where(x => x.SourceElement?.Id == operation.Id).ToList() ?? new();
                        //var mappedButton = mappings.FirstOrDefault(x => x.TargetPath.Any(p => p.Element.SpecializationType == "Button"));

                        // The body is generated whole or not at all. When any action can't be generated (no mapping
                        // to build it from, a route parameter with no value) or a returned value can't be determined,
                        // the body is handed to the developer or AI instead: see HandOverBody. Emitting the parts that
                        // could be generated would leave a body that does only some of what the model says, or one
                        // that doesn't compile, inside a method the AI instructions tell the AI not to touch.
                        var bodyIsComplete = true;
                        var needsAsync = false;
                        var returnsValue = operation.TypeReference?.Element != null;
                        string? returnValue = null;

                        // Without a mapping, a target's route parameter, query parameter or dialog input takes the
                        // operation parameter, else the property of this screen, with the same name in any casing.
                        // Exact names only (see the Navigation branch for why).
                        string? ValueByName(string name) =>
                            operation.Parameters.FirstOrDefault(x => name.Equals(x.Name, StringComparison.OrdinalIgnoreCase))?.Name.ToParameterName()
                            ?? componentElement.ChildElements.FirstOrDefault(x => x.IsPropertyModel() && name.Equals(x.Name, StringComparison.OrdinalIgnoreCase))?.Name.ToPropertyName();

                        string? MappedValue(IElementToElementMapping? targetMapping, string targetName)
                        {
                            var mappedEnd = targetMapping?.MappedEnds.FirstOrDefault(x => targetName.Equals(x.TargetElement.Name, StringComparison.OrdinalIgnoreCase));
                            return mappedEnd != null ? mappingManager.GenerateSourceStatementForMapping(targetMapping, mappedEnd).ToString() : null;
                        }

                        foreach (var action in operation.GetProcessingActions())
                        {
                            if (action.IsInvocationModel())
                            {
                                var operationMapping = action.Mappings.Count() == 1 ? action.Mappings.Single() : null;
                                var mappedEnd = operationMapping?.MappedEnds.FirstOrDefault(x => x.SourceElement.Id == action.Id);
                                if (operationMapping == null || mappedEnd == null)
                                {
                                    bodyIsComplete = false;
                                    continue;
                                }
                                var invocation = mappingManager.GenerateSourceStatementForMapping(operationMapping, mappedEnd);

                                var invStatement = invocation as CSharpInvocationStatement;
                                if (invStatement?.IsAsyncInvocation() == true || mappedEnd?.TargetElement.TypeReference?.Element?.Name == "Task")
                                {
                                    invocation = new CSharpAwaitExpression(invocation);
                                }
                                method.AddStatement(invocation);
                                continue;
                            }

                            if (action.IsCallServiceOperationActionTargetEndModel())
                            {
                                needsAsync = true;
                                // A call to a Modelers.UI 2.0 Proxy Operation is left to the developer or AI: the
                                // generated client (Intent.Blazor.HttpClients) is named after the Proxy and its
                                // methods take the endpoint's inputs, which no mapping here describes. The client
                                // itself is still injected, so the handed-over body has something to call. Its
                                // interface is resolved by role and the Proxy's id, so without HttpClients
                                // installed nothing is injected and this module takes no dependency on it.
                                if (action.AsCallServiceOperationActionTargetEndModel().Element?.SpecializationTypeId == ProxyOperationModel.SpecializationTypeId)
                                {
                                    var proxyId = ((IElement)action.AsCallServiceOperationActionTargetEndModel().Element).ParentElement?.Id;
                                    if (proxyId is not null &&
                                        block.Template.TryGetTemplate<ICSharpFileBuilderTemplate>(HttpClientsServiceContractRole, proxyId, out var proxyClientTemplate))
                                    {
                                        block.InjectServiceProperty(block.Template.GetTypeName(proxyClientTemplate));
                                    }

                                    bodyIsComplete = false;
                                    continue;
                                }

                                if (action.AsCallServiceOperationActionTargetEndModel().GetMapInvocationMapping() == null)
                                {
                                    bodyIsComplete = false;
                                    continue;
                                }

                                var serviceCall = action.AsCallServiceOperationActionTargetEndModel();
                                var parentElement = ((IElement)serviceCall.Element).ParentElement;
                                var invocationMapping = serviceCall.GetMapInvocationMapping();
                                var targetElement = (IElement)invocationMapping.TargetElement;

                                const string commandSpecializationTypeId = "ccf14eb6-3a55-4d81-b5b9-d27311c70cb9";
                                const string querySpecializationTypeId = "e71b0662-e29d-4db2-868b-8a12464b25d0";
                                const string dtoFieldTypeId = "7baed1fd-469b-4980-8fd9-4cefb8331eb2";
                                const string httpSettingsDefinitionId = "b4581ed2-42ec-4ae2-83dd-dcdd5f0837b6";

                                string? serviceName = null;
                                CSharpStatement? invocation = null;

                                if (template.ExecutionContext.GetSettings().GetBlazor().RenderMode().IsInteractiveServer() && IsLocalServiceInvocation(action, targetElement, parentElement))
                                {
                                    if (targetElement.SpecializationTypeId is commandSpecializationTypeId or querySpecializationTypeId)
                                    {
                                        serviceName = block.InjectServiceProperty(block.Template.GetScopedMediatorInterfaceTemplateName(), "Mediator");
                                        var csharpInvocationStatement = new CSharpInvocationStatement("Send");

                                        block.Template.AddTypeSource(TemplateRoles.Application.Command);
                                        block.Template.AddTypeSource(TemplateRoles.Application.Query);

                                        csharpInvocationStatement.AddArgument(mappingManager.GenerateCreationStatement(invocationMapping));
                                        invocation = csharpInvocationStatement;
                                    }
                                    else //Traditional Service
                                    {
                                        var executorServiceName = block.InjectServiceProperty(block.Template.GetScopedExecutorInterfaceTemplateName(), "ScopedExecutor");

                                        //Service Invocation
                                        if (!block.Template.TryGetTemplate<ICSharpFileBuilderTemplate>(TemplateRoles.Application.Services.Interface, targetElement.ParentId, out var serviceInterfaceTemplate))
                                        {
                                            bodyIsComplete = false;
                                            continue;
                                        }

                                        // So that the mapping system can resolve the name of the operation from the interface itself:
                                        block.Template.AddTypeSource(serviceInterfaceTemplate.Id);
                                        block.Template.AddTypeSource("Intent.Application.Dtos.DtoModel");
                                        block.Template.AddTypeSource(TemplateRoles.Application.Contracts.Enum);

                                        string tradServiceInterfaceName = block.Template.GetTypeName(serviceInterfaceTemplate);
                                        string tradServiceVariable = tradServiceInterfaceName.Substring(1).ToCamelCase();

                                        serviceName = tradServiceVariable;
                                        var csharpInvocationStatement = mappingManager.GenerateCreationStatement(invocationMapping);

                                        //Scoped Wrapper for Invocation
                                        var csharpInvocationStatementWrapper = new CSharpInvocationStatement($"await {executorServiceName}.ExecuteAsync");
                                        csharpInvocationStatementWrapper.AddArgument(new CSharpLambdaBlock("async sp")
                                            .AddStatement($"var {tradServiceVariable} = sp.GetRequiredService<{tradServiceInterfaceName}>();")
                                            .AddStatements(GetCallServiceOperation(serviceCall, mappingManager, serviceName, csharpInvocationStatement))
                                        );
                                        method.AddStatement(csharpInvocationStatementWrapper);
                                        continue;
                                    }
                                }
                                else
                                {
                                    serviceName = parentElement is not null ? block.InjectServiceProperty(block.Template.GetTypeName(parentElement)) :
                                        block.InjectServiceProperty(block.Template.GetTypeName(serviceCall.Package.AsTypeReference()));


                                    if (targetElement.SpecializationTypeId is commandSpecializationTypeId or querySpecializationTypeId)
                                    {
                                        if (!targetElement.HasStereotype(httpSettingsDefinitionId))
                                        {
                                            throw new ElementException(action, "Target CQRS request is not exposed with HTTP");
                                        }

                                        var nameOfMethodToInvoke = block.Template
                                            .GetAllTypeInfo(parentElement.AsTypeReference()?.Element is null ? serviceCall.Package.AsTypeReference() : parentElement.AsTypeReference())
                                            .Select(x => x.Template)
                                            .OfType<ICSharpTemplate>()
                                            .FirstOrDefault(x => x.RootCodeContext.TryGetReferenceForModel(targetElement.Id, out _))
                                            ?.RootCodeContext.GetReferenceForModel(targetElement.Id).Name;

                                        if (nameOfMethodToInvoke == null)
                                        {
                                            throw new FriendlyException("Unable to resolve the service type for the service call to `" + targetElement.DisplayText + "`. Try installing a module to realize this service (e.g. `Intent.Blazor.HttpClients`)");
                                        }

                                        var csharpInvocationStatement = new CSharpInvocationStatement(nameOfMethodToInvoke);
                                        if (targetElement.ChildElements.Any(x => x.SpecializationTypeId is dtoFieldTypeId))
                                        {
                                            csharpInvocationStatement.AddArgument(mappingManager.GenerateCreationStatement(invocationMapping));
                                        }

                                        invocation = csharpInvocationStatement;
                                    }
                                    else // Proxies
                                    {
                                        invocation = mappingManager.GenerateUpdateStatements(invocationMapping).First();
                                    }
                                }
                                // An operation that returns a value returns the result of the last service call whose
                                // response is that value's type and isn't mapped anywhere else. A call made through
                                // ScopedExecutor (a traditional service, above) can't supply it: its result stays inside
                                // the lambda.
                                if (returnsValue && serviceCall.GetMapResponseMapping() == null && ResponseMatchesReturnType(serviceCall, operation))
                                {
                                    returnValue = returnValue == null ? "response" : $"response{method.Statements.Count}";
                                    method.AddStatement(new CSharpAssignmentStatement($"var {returnValue}",
                                        new CSharpAwaitExpression(new CSharpAccessMemberStatement(serviceName, invocation))));
                                    continue;
                                }

                                method.AddStatements(GetCallServiceOperation(serviceCall, mappingManager, serviceName, invocation));

                                continue;
                            }

                            if (action.IsNavigationTargetEndModel())
                            {
                                var navigationModel = action.AsNavigationTargetEndModel();
                                if (!navigationModel.Element.IsPageModel())
                                {
                                    throw new ElementException(navigationModel.Element, "Navigation is targeting an element that is not a Page. Change the Navigation to target a Page, or convert the target to a Page.");
                                }
                                var route = new RouteManager($"\"{navigationModel.Element.AsPageModel().GetPage().Route()}\"");

                                // Injected because the operation models a navigation, before knowing whether the statement
                                // can be generated: a body handed over below still navigates, so whoever writes it needs
                                // the service, as a handed-over Proxy call still gets its client. Injecting only with the
                                // generated statement dropped it from upgraded 1.x screens whose bodies navigate
                                // (upgrade-path finding F29).
                                var serviceName = block.InjectServiceProperty("Microsoft.AspNetCore.Components.NavigationManager");

                                // Each route parameter takes its value from the Navigation Mapping, else by name (see
                                // ValueByName). Nothing looser: a guessed match such as orderId for {id} compiles and
                                // navigates to the wrong place, so an unmatched route parameter hands the body over.
                                var mapping = navigationModel.InternalElement.Mappings.FirstOrDefault();
                                var isRouteComplete = true;
                                foreach (var routeParameterName in route.GetParameterNames())
                                {
                                    var value = MappedValue(mapping, routeParameterName) ?? ValueByName(routeParameterName);
                                    if (value == null)
                                    {
                                        isRouteComplete = false;
                                        break;
                                    }

                                    route.ReplaceParameterExpression(routeParameterName, $"{{{value}}}");
                                }

                                if (!isRouteComplete)
                                {
                                    bodyIsComplete = false;
                                    continue;
                                }

                                // Query parameters are matched the same way, but one with no value is left out rather
                                // than handing the body over: they are usually optional filters, and a caller passing
                                // only some of them is normal.
                                var queryParameters = new List<(string Name, string Value)>();
                                foreach (var queryParameter in navigationModel.Element.AsPageModel().Properties.Where(x => x.HasQueryParameter()))
                                {
                                    var value = MappedValue(mapping, queryParameter.Name) ?? ValueByName(queryParameter.Name);
                                    if (value != null)
                                    {
                                        queryParameters.Add((queryParameter.Name, BlazorParameterBinding.GetQueryValueExpression(value, queryParameter.TypeReference)));
                                    }
                                }

                                method.AddStatement(BlazorParameterBinding.GetNavigateToStatement(block, serviceName, MakePathRelative(route.Route), queryParameters));

                                continue;
                            }

                            // TODO: This code needs to be in the MudBlazor module. Make this an injectable strategy:
                            if (action.IsShowDialogTargetEndModel())
                            {
                                needsAsync = true;
                                // A cancelled dialog ends the operation with a bare "return;", which an operation that
                                // returns a value can't do.
                                if (returnsValue)
                                {
                                    bodyIsComplete = false;
                                    continue;
                                }

                                // The statements below are MudBlazor's dialog API. Without MudBlazor there is no
                                // dialog service to call, so the body is handed over rather than emitting code that
                                // doesn't compile (and nothing is injected).
                                if (!TemplateHelper.MudBlazorInstalled(template.ExecutionContext))
                                {
                                    bodyIsComplete = false;
                                    continue;
                                }

                                var navigationModel = action.AsShowDialogTargetEndModel();

                                block.InjectServiceProperty("MudBlazor.IDialogService", "DialogService");

                                var mapping = navigationModel.InternalElement.Mappings.FirstOrDefault();

                                var dialogParameters = new CSharpStatementBlock($"new DialogParameters<{block.Template.GetTypeName(navigationModel)}>");
                                var mappedInputIds = new HashSet<string>();
                                if (mapping != null && mapping.MappedEnds.Count > 0)
                                {
                                    mappingManager.SetToReplacement(navigationModel.Element, null);
                                    foreach (var mappedEnd in mapping.MappedEnds)
                                    {
                                        mappedInputIds.Add(mappedEnd.TargetElement.Id);
                                        dialogParameters.AddStatement($"{{ x => x.{mappingManager.GenerateTargetStatementForMapping(mapping, mappedEnd)}, {mappingManager.GenerateSourceStatementForMapping(mapping, mappedEnd)} }},");
                                    }
                                }

                                // A dialog input (a Bindable Property, so a [Parameter]) the Open Dialog Mapping doesn't
                                // supply is matched by name, as for navigation. One with no match is left unset, as an
                                // input with a default may be.
                                foreach (var input in ((IElement)navigationModel.Element).ChildElements
                                    .Where(x => x.IsPropertyModel() && x.AsPropertyModel().HasBindable() && !mappedInputIds.Contains(x.Id)))
                                {
                                    var value = ValueByName(input.Name);
                                    if (value != null)
                                    {
                                        dialogParameters.AddStatement($"{{ x => x.{input.Name.ToPropertyName()}, {value} }},");
                                    }
                                }

                                var hasDialogParameters = dialogParameters.Statements.Count > 0;
                                if (hasDialogParameters)
                                {
                                    method.AddStatement(new CSharpAssignmentStatement("var parameters", dialogParameters.WithSemicolon()));
                                }

                                method.AddStatement(new CSharpAssignmentStatement("var dialog", new CSharpAwaitExpression(new CSharpInvocationStatement($"DialogService.ShowAsync<{block.Template.GetTypeName(navigationModel)}>")
                                    // The dialog's title, left blank deliberately. This used to be the association
                                    // end's name, which was empty in 1.x; Modelers.UI 2.0 gives the Show Dialog end a
                                    // default name ("ShowUpdateProductDialog"), and emitting that showed an element
                                    // name as a user-visible title. The title belongs to the dialog's own markup.
                                    .AddArgument("\"\"")
                                    .AddArgument("parameters", a =>
                                    {
                                        if (!hasDialogParameters)
                                            a.Remove();
                                    })
                                    .AddArgument("new DialogOptions() { FullWidth = true, MaxWidth=MaxWidth.Large, BackdropClick = false }")
                                )));
                                method.AddStatement(new CSharpAssignmentStatement("var result", new CSharpAwaitExpression(new CSharpStatement($"dialog.Result;"))));
                                method.AddStatement(new CSharpIfStatement("result.Canceled").AddStatement("return;"));

                                const string StaticMappableResponseId = "f815a2ce-59e4-4e53-bea1-dd4ba46a8b7a";

                                mappingManager.SetFromReplacement(navigationModel, null);
                                mappingManager.SetFromReplacement(new StaticMetadata(StaticMappableResponseId), "result.Data");

                                continue;
                            }
                        }

                        if (bodyIsComplete && returnsValue)
                        {
                            if (returnValue != null)
                            {
                                method.AddStatement($"return {returnValue};");
                            }
                            else
                            {
                                bodyIsComplete = false;
                            }
                        }

                        if (!bodyIsComplete)
                        {
                            HandOverBody(method, block.Template, returnsValue, needsAsync);
                            return;
                        }

                        if (method.Statements.Any(x => x.ToString().Contains("await ")))
                        {
                            method.Async();
                        }
                    });
                });
            }

            if (child.IsContractModel())
            {
                var contract = child.AsContractModel();
                block.AddClass(contract.Name, @class =>
                {
                    foreach (var genericType in contract.GenericTypes)
                    {
                        @class.AddGenericParameter(genericType);
                    }
                    foreach (var propertyModel in contract.Properties)
                    {
                        @class.AddProperty(propertyModel);
                    }
                });
            }
        }

        // for layouts, we don't want the navigate to methods to be generated
        // the navigations will be directly in the razor file
        if(template.Id == RazorLayoutTemplate.TemplateId)
        {
            return;
        }

        foreach (var associationEnd in componentElement.AssociatedElements)
        {
            if (associationEnd.IsNavigationEndModel() && associationEnd.IsNavigable)
            {
                if (associationEnd.MappedToElements.Any())
                {
                    continue;
                }
                var navigationModel = associationEnd.AsNavigationEndModel();
                // A Navigation always targets a Page in Modelers.UI 2.0; Dialogs are reached through Show Dialog.
                var toComponent = navigationModel.Element.AsPageModel();
                block.AddMethod("void", associationEnd.Name?.ToPropertyName() ?? $"NavigateTo{toComponent.Name.ToSanitized()}", method =>
                {
                    method.Private();
                    var routeManager = new RouteManager($"\"{toComponent.GetPage().Route()}\"");
                    var queryParameters = new List<(string Name, string Value)>();
                    var parameters = toComponent.Properties.Where(x => x.HasRouteParameter() || x.HasQueryParameter());
                    foreach (var parameter in parameters)
                    {
                        // block.Template, not template: with a code-behind the method lives in the .razor.cs, and
                        // resolving through the .razor template put the parameter type's using in the wrong file.
                        method.AddParameter(block.Template.GetTypeName(parameter.TypeReference), parameter.Name.ToParameterName(), param =>
                        {
                            if (parameter.Value != null)
                            {
                                param.WithDefaultValue(parameter.Value);
                            }
                        });
                        if (routeManager.HasParameterExpression(parameter.Name))
                        {
                            routeManager.ReplaceParameterExpression(parameter.Name, $"{{{parameter.Name.ToParameterName()}}}");
                        }
                        else
                        {
                            queryParameters.Add((parameter.Name, BlazorParameterBinding.GetQueryValueExpression(parameter.Name.ToParameterName(), parameter.TypeReference)));
                        }
                    }

                    block.InjectServiceProperty("NavigationManager");
                    method.AddStatement(BlazorParameterBinding.GetNavigateToStatement(block, "NavigationManager", MakePathRelative(routeManager.Route), queryParameters));
                });
            }
        }
    }

    /// <summary>
    /// Leaves an operation's body to the developer or AI: the signature stays generated, the body is ignored from now
    /// on, and it starts empty, or throwing for an operation that returns a value so the file still compiles. The
    /// operation's comment in the model says what the body should do. The hand-over is one-way: modelling the missing
    /// mappings later does not take the body back until the attribute is removed.
    /// </summary>
    private static void HandOverBody(ICSharpClassMethodDeclaration method, ICSharpTemplate template, bool returnsValue, bool needsAsync)
    {
        method.Statements.Clear();
        method.AddAttribute(CSharpIntentManagedAttribute.IgnoreBody());
        if (returnsValue)
        {
            method.AddStatement($"throw new {template.UseType("System.NotImplementedException")}();");
        }

        // The signature is still managed, so it must already be what the hand-written body needs: anything that calls
        // a service or shows a dialog awaits.
        if (needsAsync)
        {
            method.Async();
        }
    }

    private static bool ResponseMatchesReturnType(CallServiceOperationActionTargetEndModel serviceCall, ComponentOperationModel operation)
    {
        var responseType = serviceCall.TypeReference?.Element?.TypeReference;
        var returnType = operation.TypeReference;
        return responseType?.Element != null &&
            returnType?.Element != null &&
            responseType.Element.Id == returnType.Element.Id &&
            responseType.IsCollection == returnType.IsCollection;
    }

    /// <summary>
    /// An Event Emitter's payload is its type reference when it has one, otherwise its Parameters: one Parameter is
    /// the payload itself, several become a named tuple. <c>EventCallback</c> carries at most one argument, so
    /// <see cref="Mappings.RazorEventEmitterInvocationMapping"/> packs several arguments into the same tuple.
    /// </summary>
    private static string GetEventCallbackType(ICSharpTemplate template, EventEmitterModel eventEmitter)
    {
        if (eventEmitter.TypeReference?.Element != null)
        {
            return $"EventCallback<{template.GetTypeName(eventEmitter.TypeReference)}>";
        }

        return eventEmitter.Parameters.Count switch
        {
            0 => "EventCallback",
            1 => $"EventCallback<{template.GetTypeName(eventEmitter.Parameters[0].TypeReference)}>",
            _ => $"EventCallback<({string.Join(", ", eventEmitter.Parameters.Select(p => $"{template.GetTypeName(p.TypeReference)} {p.Name.ToPropertyName()}"))})>"
        };
    }

    static string MakePathRelative(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Length < 3) // minimum string we care about is 3 chars { "/" }
            return path;

        int position = path[0] == '$' ? 2 : 1;// $"/..." vs "/..."

        return path[position] == '/'
            ? "\"" + path[(position + 1)..]
            : path;
    }


    // The "response" static element of the Call Service Response Mapping. Modelers.UI 2.0 defines the mapping per
    // screen type, so a Component, a Page and a Dialog each have their own element for the same thing. Testing for the
    // Component's alone left a Page or Dialog with a mapped response generating `Model = GetXQuery.response`.
    private static readonly HashSet<string> CallServiceResponseStaticElementIds =
    [
        "2f68b1a4-a523-4987-b3da-f35e6e8e146b", // Component
        "616f2c2d-8bb0-4bfc-8833-30fa38c1f667", // Page
        "bb0d8f94-05a0-4192-a882-4487c3a3a743"  // Dialog
    ];

    private static IEnumerable<CSharpStatement> GetCallServiceOperation(CallServiceOperationActionTargetEndModel serviceCall
        , CSharpClassMappingManager mappingManager
        , string serviceName
        , CSharpStatement invocation)
    {
        var result = new List<CSharpStatement>();
        if (serviceCall.GetMapResponseMapping() != null)
        {
            if (serviceCall.GetMapResponseMapping().MappedEnds.Count == 1 && CallServiceResponseStaticElementIds.Contains(serviceCall.GetMapResponseMapping().MappedEnds.Single().SourceElement.Id))
            {
                result.Add(new CSharpAssignmentStatement(
                    lhs: mappingManager.GenerateTargetStatementForMapping(serviceCall.GetMapResponseMapping(), serviceCall.GetMapResponseMapping().MappedEnds.Single()),
                    rhs: new CSharpAwaitExpression(new CSharpAccessMemberStatement($"{serviceName}", invocation))));
            }
            else
            {
                var variableName = serviceCall.TypeReference.Element.TypeReference.IsCollection ? serviceCall.TypeReference.Element.TypeReference.Element.Name.Pluralize().ToLocalVariableName() : serviceCall.TypeReference.Element.TypeReference.Element.Name.ToLocalVariableName();
                result.Add(new CSharpAssignmentStatement($"var {variableName}", new CSharpAwaitExpression(new CSharpAccessMemberStatement($"{serviceName}", invocation))));
                foreach (var responseStaticElementId in CallServiceResponseStaticElementIds)
                {
                    mappingManager.SetFromReplacement(new StaticMetadata(responseStaticElementId), variableName);
                }
                var response = mappingManager.GenerateUpdateStatements(serviceCall.GetMapResponseMapping());
                foreach (var statement in response)
                {
                    statement.WithSemicolon();
                }

                result.AddRange(response);
            }
        }
        else
        {
            result.Add(new CSharpAwaitExpression(new CSharpAccessMemberStatement($"{serviceName}", invocation)));
        }
        return result;
    }

    private static bool IsLocalServiceInvocation(IElement? action, IElement targetElement, IElement parentElement)
    {
        const string commandSpecializationTypeId = "ccf14eb6-3a55-4d81-b5b9-d27311c70cb9";
        const string querySpecializationTypeId = "e71b0662-e29d-4db2-868b-8a12464b25d0";
        const string serviceOperationSpecializationTypeId = "e030c97a-e066-40a7-8188-808c275df3cb";

        if (targetElement.SpecializationTypeId is not (commandSpecializationTypeId or querySpecializationTypeId or serviceOperationSpecializationTypeId))
        {
            return false;
        }
        
        if (parentElement.Package.ApplicationId == action?.Application?.Id)
        {
            return true;
        }
        return false;
    }

    private static List<IElement> GetProcessingActions(this ComponentOperationModel operation)
    {
        var processingActions = operation.InternalElement.ChildElements.ToList();
        foreach (var associationEnd in operation.InternalElement.AssociatedElements.OrderBy(x => x.Order))
        {
            processingActions.Insert(associationEnd.Order, associationEnd);
        }

        return processingActions;
    }

    public static void AddMappingReplacement(this IRazorFileNode node, IMetadataModel model, string replacementString)
    {
        var registry = node.HasMetadata("mapping-replacements")
            ? node.GetMetadata<IDictionary<IMetadataModel, string>>("mapping-replacements")
            : new Dictionary<IMetadataModel, string>();

        registry.TryAdd(model, replacementString);

        node.AddMetadata("mapping-replacements", registry);
    }

    public static string? GetHrefRoute(this BindingManager bindingManager, IList<IElementToElementMappedEnd> mappingEnds)
    {
        if (mappingEnds.Any(e => e.TargetElement is not null))
        {
            var route = new RouteManager(mappingEnds[0].SourcePath != null
                ? $"{mappingEnds[0].SourcePath.Last().Element.AsNavigationTargetEndModel().TypeReference.Element.AsPageModel().GetPage().Route()}"
                : mappingEnds[0].MappingExpression);
            var complexRoute = false;
            foreach (var mappedEnd in mappingEnds)
            {
                var routeParameter = ((IElement)mappedEnd.TargetElement).MappedToElements.FirstOrDefault()?.TargetElement;

                if (routeParameter != null && route.HasParameterExpression(routeParameter.Name))
                {
                    var binding = bindingManager.GetBinding(mappedEnd);
                    route.ReplaceParameterExpression(routeParameter.Name, $"{{{binding}}}");
                    complexRoute = true;
                }
            }

            return complexRoute ? $"@($\"{route.Route}\")" : route.Route;
        }

        return null;
    }

    public static IDictionary<IMetadataModel, string> GetMappingReplacements(this IRazorFileNode node)
    {
        var result = new Dictionary<IMetadataModel, string>();
        foreach (var n in GetAllNodesInHierarchy(node))
        {
            if (n.HasMetadata("mapping-replacements"))
            {
                foreach (var mappingReplacement in n.GetMetadata<IDictionary<IMetadataModel, string>>("mapping-replacements"))
                {
                    result.TryAdd(mappingReplacement.Key, mappingReplacement.Value);
                }
            }
        }

        return result;
    }

    public static IEnumerable<IRazorFileNode> GetAllNodesInHierarchy(this IRazorFileNode node)
    {
        yield return node;
        if (node.Parent != null)
        {
            foreach (var parentNode in GetAllNodesInHierarchy(node.Parent))
            {
                yield return parentNode;
            }
        }
    }

    public static string AddProcessingFieldName(this ICSharpClassMethodDeclaration method)
    {
        var parent = ((IBuildsCSharpMembers)method.Parent);
        var processingFieldName = $"{method.Name}Processing".ToPrivateMemberName();
        parent.AddField("bool", processingFieldName, f => f.WithAssignment("false"));
        //parent.InsertField(parent.IndexOf(method), "bool", processingFieldName, f => f.WithAssignment("false"));
        ((CSharpTryBlock)method.FindStatement(x => x is CSharpTryBlock))?.InsertStatement(0, new CSharpAssignmentStatement(processingFieldName, "true").WithSemicolon());
        ((CSharpFinallyBlock)method.FindStatement(x => x is CSharpFinallyBlock))?.InsertStatement(0, new CSharpAssignmentStatement(processingFieldName, "false").WithSemicolon());
        return processingFieldName;
    }
}

public record StaticMetadata(string id) : IMetadataModel
{
    public string Id { get; } = id;
}
