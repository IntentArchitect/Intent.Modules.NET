using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Intent.Metadata.Models;
using Intent.Modelers.Services.Api;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Exceptions;
using Intent.Modelers.Services.CQRS.Api;
using Intent.Modules.Common.CSharp.Interactions;
using Intent.Modules.Common.CSharp.Mapping;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Constants;
using Intent.Templates;

namespace Intent.Modules.Application.Contracts.InteractionStrategies;

public class SendOnMediatorInteractionStrategy : IInteractionStrategy
{
    public bool IsMatch(IElement interaction)
    {
        return interaction.IsPerformInvocationTargetEndModel() &&
               (interaction.TypeReference.Element.IsCommandModel() || interaction.TypeReference.Element.IsQueryModel()) &&
               (interaction as IAssociationEnd)?.Mappings.Count() == 1;
    }

    public void ImplementInteraction(ICSharpClassMethodDeclaration method, IElement interactionElement)
    {
        var interaction = (IAssociationEnd)interactionElement;
        var handlerClass = method.Class;
        var template = (ICSharpFileBuilderTemplate)handlerClass.File.Template;
        template.AddTypeSource(TemplateRoles.Application.Query);
        template.AddTypeSource(TemplateRoles.Application.Command);
        template.AddTypeSource(TemplateRoles.Application.Contracts.Dto);
        
        var csharpMapping = method.GetMappingManager();
        csharpMapping.AddMappingResolver(new CommandQueryMappingResolver(template));
        var @class = handlerClass;
        var ctor = @class.Constructors.First();
        if (ctor.Parameters.All(x => x.Type != template.UseType("MediatR.ISender")))
        {
            ctor.AddParameter(template.UseType("MediatR.ISender"), "mediator",
                param => { param.IntroduceReadonlyField((_, s) => s.ThrowArgumentNullException()); });
        }

        var requestName =
            interaction.TypeReference.Element.IsCommandModel() ? "command" : "query"; // ? interaction.TypeReference.Element.Name.ToLocalVariableName();

        var statements = new List<CSharpStatement>();
        statements.Add(new CSharpAssignmentStatement(new CSharpVariableDeclaration(requestName),
            csharpMapping.GenerateCreationStatement(interaction.Mappings.Single())).WithSemicolon().SeparatedFromPrevious());
        var response = GetResponseElement(interaction);
        var mediatorSendCall = new CSharpInvocationStatement("await _mediator.Send").AddArgument(requestName);
        if (method.Parameters.Any(x => x.Type == "CancellationToken"))
        {
            mediatorSendCall.AddArgument(method.Parameters.Single(x => x.Type == "CancellationToken").Name);
        }

        if (response != null && interaction.TypeReference.Element.IsQueryModel())
        {
            var responseStaticElementId = "9acdd519-a45a-469d-89f1-00896a31ca61";
            csharpMapping.SetFromReplacement(interaction, response.Name.ToLocalVariableName());
            csharpMapping.SetToReplacement(interaction, response.Name.ToLocalVariableName());
            csharpMapping.SetFromReplacement(new StaticMetadata(responseStaticElementId), "");
            csharpMapping.SetToReplacement(new StaticMetadata(responseStaticElementId), "");

            statements.Add(new CSharpAssignmentStatement(new CSharpVariableDeclaration(response.Name.ToLocalVariableName()), mediatorSendCall));
            method.TrackedEntities().Add(response.Id, new EntityDetails((IElement)response, response.Name.ToLocalVariableName(), null, false));
        }
        else if (response != null && interaction.TypeReference.Element.IsCommandModel())
        {
            var variableName = interaction.Name.ToLocalVariableName();
            if (string.IsNullOrWhiteSpace(variableName))
            {
                variableName = interaction.TypeReference.Element!.Name.ToLocalVariableName() + "Result";
            }

            csharpMapping.SetFromReplacement(interaction, variableName);
            csharpMapping.SetToReplacement(interaction, variableName);

            statements.Add(new CSharpAssignmentStatement(new CSharpVariableDeclaration(variableName), mediatorSendCall));
            method.TrackedEntities().Add(response.Id, new EntityDetails((IElement)response, variableName, null, false));
        }
        else
        {
            statements.Add(mediatorSendCall);
        }

        method.AddStatements(ExecutionPhases.BusinessLogic, statements);
    }

    /// <summary>
    /// The element the invoked request returns, or <c>null</c> when it returns nothing. A generic request can return one
    /// of its own generic parameters (<c>IdentifiedCommand&lt;T, R&gt; : R</c>). Intent can't load an element's type
    /// reference to its own generic parameter, and reading its <see cref="ITypeReference.Element"/> throws "Failed to
    /// find type-reference element", which stops the Software Factory. So that case is matched by id, as
    /// <c>CqrsGenericRequestHelpers.GetResponseTypeName</c> does, and resolved from the type arguments the invocation
    /// closes the request with (<c>R</c> becomes <c>bool</c>).
    /// </summary>
    private static ICanBeReferencedType? GetResponseElement(IAssociationEnd interaction)
    {
        if (interaction.TypeReference.Element is not IElement request)
        {
            return null;
        }

        var responseReference = request.TypeReference;
        if (responseReference == null || string.IsNullOrEmpty(responseReference.ElementId))
        {
            return null;
        }

        var genericTypeIndex = request.GenericTypes.ToList().FindIndex(x => x.Id == responseReference.ElementId);
        if (genericTypeIndex < 0)
        {
            return responseReference.Element;
        }

        var typeArguments = interaction.TypeReference.GenericTypeParameters.ToList();
        return genericTypeIndex < typeArguments.Count ? typeArguments[genericTypeIndex].Element : null;
    }
}

internal class CommandQueryMappingResolver : IMappingTypeResolver
{
    private readonly ICSharpFileBuilderTemplate _template;

    public CommandQueryMappingResolver(ICSharpFileBuilderTemplate template)
    {
        _template = template;
    }

    public ICSharpMapping? ResolveMappings(MappingModel mappingModel)
    {
        if (mappingModel.Model.SpecializationType == "Command" || mappingModel.Model.SpecializationType == "Query")
        {
            return new ConstructorMapping(mappingModel, _template);
        }

        if (mappingModel.Model.TypeReference?.Element?.SpecializationType == "DTO")
        {
            return new ObjectInitializationMapping(mappingModel, _template);
        }

        //if (mappingModel.Model.TypeReference?.Element?.IsTypeDefinitionModel() == true
        //    || mappingModel.Model.TypeReference?.Element?.IsEnumModel() == true)
        //{
        //    return new TypeConvertingCSharpMapping(mappingModel, _template);
        //}
        return null;
    }
}

internal record StaticMetadata(string Id) : IMetadataModel;