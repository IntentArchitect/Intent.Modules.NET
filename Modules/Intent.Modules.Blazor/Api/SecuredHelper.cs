using Intent.Modelers.UI.Api;
using Intent.Modules.Common.CSharp.Templates;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Intent.Modules.Blazor.Api;
public static partial class SecuredHelper
{
    /// <summary>
    /// Removes every "@attribute [Authorize]" and "@attribute [AllowAnonymous]" directive line from Razor
    /// content, so the Secured and Unsecured stereotypes stay the single source of truth for them. See
    /// <see cref="AuthorizeAttributeDirectiveRegex"/> for the forms recognised. Everything else in the
    /// content is preserved byte-for-byte.
    /// </summary>
    internal static string RemoveAuthorizeAttributeDirectives(string razorContent)
    {
        return AuthorizeAttributeDirectiveRegex().Replace(razorContent, string.Empty);
    }

    // Matches a whole "@attribute [Authorize...]" or "@attribute [AllowAnonymous...]" directive line, including its line break:
    // - any whitespace (or none) around "@attribute", "[", the name and "]"
    // - Authorize or AllowAnonymous, each optionally followed by "Attribute", optionally namespace-qualified and/or "global::"-prefixed
    // - optional constructor/named arguments, which may span several lines
    // - anything trailing on the closing line (e.g. a "@* comment *@")
    // Deliberately NOT matched: other attributes whose name merely contains "Authorize" (e.g. [MyAuthorize]),
    // commented-out directives, and combined lists such as [Authorize, StreamRendering], since removing that
    // line would also delete the developer's other attribute.
    [GeneratedRegex(@"^[ \t]*@attribute[ \t]*\[\s*(?:global::)?(?:[A-Za-z_]\w*\s*\.\s*)*(?:Authorize|AllowAnonymous)(?:Attribute)?\s*(?:\([^)]*\))?\s*\][^\r\n]*(?:\r\n|\n|\r)?", RegexOptions.Multiline)]
    private static partial Regex AuthorizeAttributeDirectiveRegex();

    /// <summary>
    /// The attributes an element's effective security calls for, one <c>[Authorize]</c> per requirement
    /// (ASP.NET Core ANDs several of them, which is the rule), or <c>[AllowAnonymous]</c> when an Unsecured
    /// was reached before any Secured. Unspecified security yields none: the module's own default applies.
    /// </summary>
    internal static IEnumerable<string> AuthorizationAttributes(this UISecurity security, ICSharpTemplate template)
    {
        if (security.IsSecured)
        {
            return security.Requirements.Select(requirement => requirement.AuthorizationAttribute(template));
        }

        if (security.IsUnsecured)
        {
            return [$"[{template.UseType("Microsoft.AspNetCore.Authorization.AllowAnonymous")}]"];
        }

        return [];
    }

    internal static string AuthorizationAttribute(this UISecurityRequirement requirement, ICSharpTemplate template)
    {
        var authorize = template.UseType("Microsoft.AspNetCore.Authorization.Authorize");

        if (requirement.IsAuthenticatedOnly)
        {
            return $"[{authorize}]";
        }

        var parameters = new List<string>();
        if (requirement.Policy is not null)
        {
            parameters.Add($"Policy = \"{requirement.Policy}\"");
        }

        if (requirement.Roles.Count > 0)
        {
            // Roles within one requirement are alternatives, and ASP.NET Core reads a comma-separated list as "any of".
            parameters.Add($"Roles = \"{string.Join(",", requirement.Roles)}\"");
        }

        return $"[{authorize}({string.Join(", ", parameters)})]";
    }
}
