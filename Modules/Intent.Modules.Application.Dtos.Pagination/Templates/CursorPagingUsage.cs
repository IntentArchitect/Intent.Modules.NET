using System.Linq;
using Intent.Engine;
using Intent.Metadata.Models;
using Intent.Modelers.Services.Api;
using Intent.Modelers.Services.CQRS.Api;

namespace Intent.Modules.Application.Dtos.Pagination.Templates;

/// <summary>
/// Whether any Query or Service Operation in the application returns <c>CursorPagedResult</c>.
/// </summary>
internal static class CursorPagingUsage
{
    private const string CursorPagedResultName = "CursorPagedResult";

    public static bool IsUsed(ISoftwareFactoryExecutionContext executionContext)
    {
        var services = executionContext.MetadataManager.Services(executionContext.GetApplicationConfig().Id);
        return services.GetQueryModels().Any(x => ReturnsCursorPagedResult(x.InternalElement)) ||
               services.GetServiceModels().Any(x => x.Operations.Any(o => ReturnsCursorPagedResult(o.InternalElement)));
    }

    /// <summary>
    /// Intent can't load an element's type reference to its own generic parameter: reading
    /// <see cref="ITypeReference.Element"/> on <c>IdentifiedQuery&lt;T, R&gt; : R</c>, or on an Operation
    /// <c>Echo&lt;T&gt;() : T</c>, throws "Failed to find type-reference element" and stops the Software Factory.
    /// Such a return type is never <c>CursorPagedResult</c>, so it's recognised by id and skipped without reading
    /// <see cref="ITypeReference.Element"/>.
    /// </summary>
    private static bool ReturnsCursorPagedResult(IElement element)
    {
        var typeReference = element.TypeReference;
        if (string.IsNullOrEmpty(typeReference?.ElementId) ||
            element.GenericTypes.Any(x => x.Id == typeReference.ElementId))
        {
            return false;
        }

        return typeReference.Element?.Name == CursorPagedResultName;
    }
}
