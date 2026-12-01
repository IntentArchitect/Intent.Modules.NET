using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Exceptions;
using Intent.Metadata.Models;
using Intent.Modelers.Eventing.Api;
using Intent.Modelers.Services.EventInteractions;
using Intent.Modules.Common.Types.Api;
using Intent.Modules.Modelers.Eventing;

namespace Intent.Modules.Eventing.Contracts.Templates.IntegrationEventDataContract;

/// <summary>
/// Finds the Domain Data Contracts used by the integration events and commands an application touches, so that the
/// application can generate its own copy of each, the way <c>IntegrationEventEnum</c> copies enums.
/// </summary>
/// <remarks>
/// Data Contracts are read as <see cref="IElement"/> by specialization type id, so this module needs no dependency on
/// Intent.Modelers.Domain. The ids below are that module's <c>DataContractModel</c> and <c>AttributeModel</c> ids.
/// </remarks>
public static class DataContractCopyModels
{
    public const string DataContractSpecializationTypeId = "4464fabe-c59e-4d90-81fc-c9245bdd1afd";
    private const string AttributeSpecializationTypeId = "0090fb93-483e-41af-a11d-5ad2dc796adf";
    private const string DataContractGeneralizationSpecializationType = "Data Contract Generalization";
    private const string ValueObjectSpecializationType = "Value Object";

    /// <summary>
    /// The Data Contracts this application needs its own copy of: every one reachable from a subscribed, published or
    /// associated integration event or integration command, directly, through Eventing DTOs, through a base contract or
    /// through a contract-typed attribute, except those in this application's own Domain designer (it uses those directly).
    /// </summary>
    public static IReadOnlyCollection<IElement> GetDataContractsToCopy(IMetadataManager metadataManager, IApplication application)
    {
        var messageProperties = metadataManager.GetSubscribedToMessageModels(application)
            .Concat(metadataManager.GetPublishedMessageModels(application))
            .Concat(metadataManager.GetAssociatedMessageModels(application))
            .Distinct()
            .SelectMany(x => x.Properties)
            .Select(x => x.InternalElement)
            .Concat(metadataManager.GetAssociatedIntegrationCommandModels(application)
                .SelectMany(x => x.Properties)
                .Select(x => x.InternalElement));

        // Data Contract id -> (Data Contract, the message property it was first reached from)
        var found = new Dictionary<string, (IElement DataContract, IElement MessageProperty)>();
        var visitedDtoIds = new HashSet<string>();
        foreach (var messageProperty in messageProperties)
        {
            Visit(messageProperty.TypeReference?.Element as IElement, messageProperty, found, visitedDtoIds);
        }

        var ownDomainDataContractIds = metadataManager
            .GetDesigner(application.Id, "Domain")
            .GetElementsOfType(DataContractSpecializationTypeId)
            .Select(x => x.Id)
            .ToHashSet();

        var toCopy = found.Values
            .Where(x => !ownDomainDataContractIds.Contains(x.DataContract.Id))
            .ToArray();

        foreach (var (dataContract, messageProperty) in toCopy)
        {
            var valueObjectAttribute = GetAttributes(dataContract)
                .FirstOrDefault(x => (x.TypeReference?.Element as IElement)?.SpecializationType == ValueObjectSpecializationType);
            if (valueObjectAttribute != null)
            {
                throw new ElementException(messageProperty,
                    $"Property '{messageProperty.Name}' uses Data Contract '{dataContract.Name}', whose attribute " +
                    $"'{valueObjectAttribute.Name}' is the Value Object '{valueObjectAttribute.TypeReference.Element.Name}'. " +
                    "A subscribing application generates its own copy of a Data Contract, but not of a Value Object. " +
                    "Type this property with an Eventing DTO instead.");
            }
        }

        return toCopy.Select(x => x.DataContract).ToArray();
    }

    /// <summary>
    /// The enums used by the attributes of the Data Contracts this application copies, so it gets its own copy of
    /// those enums too.
    /// </summary>
    public static IReadOnlyCollection<EnumModel> GetEnumModelsOfDataContractsToCopy(IMetadataManager metadataManager, IApplication application)
    {
        return GetDataContractsToCopy(metadataManager, application)
            .SelectMany(GetAttributes)
            .Select(x => x.TypeReference?.Element as IElement)
            .Where(x => x != null && x.IsEnumModel())
            .Select(x => x.AsEnumModel())
            .Distinct()
            .ToArray();
    }

    public static IElement GetBaseDataContract(IElement dataContract)
    {
        return dataContract.AssociatedElements
            .Where(x => x.Association.SpecializationType == DataContractGeneralizationSpecializationType && x.IsTargetEnd())
            .Select(x => x.TypeReference?.Element as IElement)
            .FirstOrDefault(x => x != null);
    }

    public static IReadOnlyList<IElement> GetAttributes(IElement dataContract)
    {
        return dataContract.ChildElements
            .Where(x => x.SpecializationTypeId == AttributeSpecializationTypeId)
            .ToArray();
    }

    private static void Visit(
        IElement element,
        IElement messageProperty,
        Dictionary<string, (IElement DataContract, IElement MessageProperty)> found,
        HashSet<string> visitedDtoIds)
    {
        if (element == null)
        {
            return;
        }

        if (element.IsEventingDTOModel())
        {
            if (!visitedDtoIds.Add(element.Id))
            {
                return;
            }

            var dto = element.AsEventingDTOModel();
            Visit(dto.ParentDtoTypeReference?.Element as IElement, messageProperty, found, visitedDtoIds);
            foreach (var field in dto.Fields)
            {
                Visit(field.TypeReference?.Element as IElement, messageProperty, found, visitedDtoIds);
            }

            return;
        }

        if (element.SpecializationTypeId != DataContractSpecializationTypeId || found.ContainsKey(element.Id))
        {
            return;
        }

        found.Add(element.Id, (element, messageProperty));

        Visit(GetBaseDataContract(element), messageProperty, found, visitedDtoIds);
        foreach (var attribute in GetAttributes(element))
        {
            Visit(attribute.TypeReference?.Element as IElement, messageProperty, found, visitedDtoIds);
        }
    }
}
