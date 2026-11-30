#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Intent.Exceptions;
using Intent.Metadata.Models;
using Intent.Modelers.UI.Api;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;

namespace Intent.Modules.Blazor.Api;

/// <summary>
/// How a Page's route and query parameters are bound, given what Blazor itself can bind. The User Interface designer is
/// framework-agnostic, so a route parameter carries no constraint and a query parameter may be any type; the limits
/// below are Blazor's, so they are dealt with here rather than in the designer.
/// <list type="bullet">
/// <item>A route value arrives as a string unless the route constrains it, so a typed route parameter gets the
/// constraint for its type (<c>{id}</c> on a <c>guid</c> becomes <c>{id:guid}</c>).</item>
/// <item>Neither a route constraint nor <c>[SupplyParameterFromQuery]</c> exists for an enum. An enum parameter binds a
/// string instead, and the modelled property reads and writes the enum through it, so code keeps using the modelled
/// name and type.</item>
/// <item>A query parameter of any other type Blazor can't bind (a Contract or DTO) is an error on the property.</item>
/// </list>
/// </summary>
internal static class BlazorParameterBinding
{
    // Intent Common Types name -> Blazor route constraint.
    private static readonly Dictionary<string, string> RouteConstraints = new(StringComparer.OrdinalIgnoreCase)
    {
        ["guid"] = "guid",
        ["int"] = "int",
        ["long"] = "long",
        ["bool"] = "bool",
        ["datetime"] = "datetime",
        ["decimal"] = "decimal",
        ["double"] = "double",
        ["float"] = "float",
    };

    // Intent Common Types names that [SupplyParameterFromQuery] can bind.
    private static readonly HashSet<string> QueryBindableTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "string", "bool", "guid", "int", "long", "decimal", "double", "float", "datetime", "date", "time"
    };

    public static bool IsEnum(ITypeReference? typeReference)
    {
        return typeReference?.Element?.SpecializationType == "Enum";
    }

    /// <summary>
    /// An enum route or query parameter, which binds a string and is exposed as the enum over it.
    /// </summary>
    public static bool IsStringBacked(PropertyModel property)
    {
        return (property.HasRouteParameter() || property.HasQueryParameter()) && IsEnum(property.TypeReference);
    }

    /// <summary>
    /// The string property an enum parameter binds to: <c>StatusQuery</c> for a query parameter (bound to the query
    /// name <c>Status</c>, so URLs don't change), <c>StatusRouteValue</c> for a route parameter (the route placeholder
    /// is renamed to match; placeholder names never appear in a URL).
    /// </summary>
    public static string GetStringBackingName(PropertyModel property)
    {
        return property.HasQueryParameter()
            ? $"{property.Name.ToPropertyName()}Query"
            : $"{property.Name.ToPropertyName()}RouteValue";
    }

    /// <summary>
    /// The Page's route as Blazor needs it: leading slash, a type constraint on each typed route parameter, and an enum
    /// route parameter's placeholder renamed to its string backing property. A placeholder that already has a constraint,
    /// or matches no modelled property, is left as it is.
    /// </summary>
    public static string GetBlazorRoute(PageModel page)
    {
        var route = page.GetPage().Route() ?? string.Empty;
        route = route.StartsWith('/') ? route : "/" + route;

        var routeProperties = page.Properties.Where(x => x.HasRouteParameter()).ToArray();
        return Regex.Replace(route, @"\{(?<name>[^}:?]+)(?<optional>\?)?\}", match =>
        {
            var name = match.Groups["name"].Value;
            var optional = match.Groups["optional"].Value;
            var property = routeProperties.FirstOrDefault(x => name.Equals(x.Name, StringComparison.OrdinalIgnoreCase));
            if (property == null)
            {
                return match.Value;
            }

            if (IsStringBacked(property))
            {
                return $"{{{GetStringBackingName(property)}{optional}}}";
            }

            var element = property.TypeReference?.Element;
            return element?.SpecializationType == "Type-Definition" &&
                !property.TypeReference!.IsCollection &&
                RouteConstraints.TryGetValue(element.Name, out var constraint)
                ? $"{{{name}:{constraint}{optional}}}"
                : match.Value;
        });
    }

    /// <summary>
    /// Throws when a query parameter is of a type Blazor can't bind and that isn't an enum.
    /// </summary>
    public static void EnsureQueryParameterIsBindable(PropertyModel property)
    {
        if (!property.HasQueryParameter() || IsEnum(property.TypeReference))
        {
            return;
        }

        var element = property.TypeReference?.Element;
        if (element?.SpecializationType == "Type-Definition" && QueryBindableTypes.Contains(element.Name))
        {
            return;
        }

        throw new ElementException(property.InternalElement,
            $"Blazor can't bind query parameter '{property.Name}' of type {element?.Name ?? "(none)"}. " +
            "Use a basic type or an enum, or one query parameter per field.");
    }

    /// <summary>
    /// Adds an enum parameter as a string property bound to the route or query string, and the modelled enum property
    /// over it. Unrecognised text reads as null (or the enum's default when the property isn't nullable) rather than
    /// failing, since a user can edit a URL by hand.
    /// </summary>
    public static void AddStringBackedProperty(IBuildsCSharpMembers block, PropertyModel property)
    {
        var template = block.Template;
        var typeName = template.GetTypeName(property.TypeReference);
        var enumTypeName = typeName.TrimEnd('?');
        var isNullable = property.TypeReference.IsNullable;
        var backingName = GetStringBackingName(property);

        block.AddProperty("string?", backingName, backing =>
        {
            if (property.HasQueryParameter())
            {
                backing.AddAttribute(template.UseType("Microsoft.AspNetCore.Components.SupplyParameterFromQuery"),
                    attribute => attribute.AddArgument($"Name = \"{property.Name}\""));
            }
            else
            {
                backing.AddAttribute(template.UseType("Microsoft.AspNetCore.Components.Parameter"));
            }
        });

        block.AddProperty(typeName, property.Name.ToPropertyName(), typed =>
        {
            typed.RepresentsModel(property);
            // Fully managed, unlike the rest of the Merge-mode code-behind: under Merge, an existing auto-property of
            // this name (what earlier versions generated) keeps its own accessors, so the enum would never be read
            // from the string and the parameter would silently do nothing.
            typed.AddAttribute(CSharpIntentManagedAttribute.Fully());
            typed.Getter.WithExpressionImplementation(
                $"{template.UseType("System.Enum")}.TryParse<{enumTypeName}>({backingName}, true, out var parsed) ? parsed : {(isNullable ? "null" : "default")}");
            typed.Setter.WithExpressionImplementation($"{backingName} = value{(isNullable ? "?" : "")}.ToString()");
        });
    }

    /// <summary>
    /// The expression a navigation passes for a query parameter. An enum goes as its name, which the target's
    /// string-backed property parses back; boxing first makes this right whether or not the value is nullable.
    /// </summary>
    public static string GetQueryValueExpression(string valueExpression, ITypeReference? targetType)
    {
        return IsEnum(targetType) ? $"((object?){valueExpression})?.ToString()" : valueExpression;
    }

    /// <summary>
    /// A <c>NavigateTo</c> statement for a route (a quoted C# string literal that may contain <c>{expression}</c>
    /// placeholders) and its query parameters. Query parameters go through <c>GetUriWithQueryParameters</c>, which
    /// leaves out a null value instead of sending an empty <c>name=</c>.
    /// </summary>
    /// <remarks>
    /// The dictionary type is resolved through the code-behind's template so its <c>using</c> is added: a project
    /// without implicit usings (the Standalone template's client) otherwise fails with CS0246.
    /// </remarks>
    public static string GetNavigateToStatement(IBuildsCSharpMembers block, string navigationManager, string relativeRoute, IReadOnlyCollection<(string Name, string Value)> queryParameters)
    {
        var path = relativeRoute.Contains('{') ? $"${relativeRoute}" : relativeRoute;
        if (queryParameters.Count == 0)
        {
            return $"{navigationManager}.NavigateTo({path});";
        }

        var dictionary = block.Template.UseType("System.Collections.Generic.Dictionary");
        var values = string.Join(", ", queryParameters.Select(x => $"[\"{x.Name}\"] = {x.Value}"));
        return $"{navigationManager}.NavigateTo({navigationManager}.GetUriWithQueryParameters({path}, new {dictionary}<string, object?> {{ {values} }}));";
    }
}
