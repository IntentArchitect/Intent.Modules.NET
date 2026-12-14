#nullable enable
using System.Collections.Generic;
using System.Linq;
using Intent.Metadata.Models;
using Intent.Modules.Application.Cqrs.Shared;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;

namespace Intent.Modules.FluentValidation.Shared;

/// <summary>
/// Validators for generic Commands and Queries and for their closed uses, for every CQRS dispatcher's validation module.
/// Compiled only into a project that also imports <c>Intent.Modules.Application.Cqrs.Shared</c> (see this project's
/// <c>.projitems</c>).
/// <list type="bullet">
/// <item>A generic request gets a generic validator, <c>IdentifiedCommandValidator&lt;T, R&gt;</c>, for its own fields,
/// with the request's generic parameters and the dispatcher's constraints. FluentValidation's assembly scan skips an open
/// generic validator, so it never runs on its own.</item>
/// <item>A closed use's validator includes it, closed over the same type arguments:
/// <c>Include(new IdentifiedCommandValidator&lt;ShipOrderCommand, bool&gt;(provider));</c>. Each dispatcher's validation
/// step asks only for the sent type's validators, and Microsoft DI doesn't apply variance, so the base type's rules run
/// only through this include.</item>
/// </list>
/// </summary>
internal static class GenericRequestValidators
{
    private const string ValidatorProviderParameterName = "provider";
    private const string ValidatorProviderInterfaceTemplateId = "Application.Common.ValidatorProviderInterface";

    /// <summary>
    /// The type arguments of a closed use, and the response type of a generic request, are usually Commands, Queries
    /// or DTOs.
    /// </summary>
    public static void AddTypeSources(IntentTemplateBase template, IElement request)
    {
        if (!request.GenericTypes.Any() && CqrsGenericRequestHelpers.GetClosedUse(request) == null)
        {
            return;
        }

        template.AddTypeSource(TemplateRoles.Application.Command);
        template.AddTypeSource(TemplateRoles.Application.Query);
        template.AddTypeSource(TemplateRoles.Application.Contracts.Dto);
    }

    /// <summary>
    /// For a generic request, declares the request's generic parameters and the dispatcher's constraints on the
    /// validator class and returns the open validated type (<c>IdentifiedCommand&lt;T, R&gt;</c>). Any other request is
    /// unchanged.
    /// </summary>
    public static string ConfigureGenericParameters(
        ICSharpTemplate template,
        CSharpClass @class,
        IElement request,
        string toValidateTypeName,
        CqrsGenericConstraintRule constraintRule)
    {
        if (!request.GenericTypes.Any())
        {
            return toValidateTypeName;
        }

        CqrsGenericRequestHelpers.AddGenericParameters(template, @class, request, constraintRule);
        return toValidateTypeName + CqrsGenericRequestHelpers.GetGenericTypeParameterList(request);
    }

    /// <summary>
    /// For a closed use, makes the validator's constructor include the base request's validator, closed over the use's
    /// type arguments, before its own rules. The constructor takes whatever the base validator's constructor takes. If
    /// the base request has no validator (no rules, with stubs turned off), nothing is included.
    /// </summary>
    /// <param name="template">The template whose file holds the closed use's validator: its validator template, or its
    /// request template when Commands and Queries are consolidated into a single file.</param>
    public static void IncludeClosedBaseValidator(
        ICSharpFileBuilderTemplate template,
        IElement request,
        string validatorTemplateId,
        string requestTemplateId)
    {
        var closedUse = CqrsGenericRequestHelpers.GetClosedUse(request);
        if (closedUse == null)
        {
            return;
        }

        // AfterBuild: the base validator's constructor parameters are only complete once every OnBuild has run.
        template.CSharpFile.AfterBuild(file =>
        {
            var validator = FindValidatorClass(file);
            if (validator == null || !TryFindBaseValidator(template, closedUse.Base, validatorTemplateId, requestTemplateId, out var baseValidator, out var baseValidatorName))
            {
                return;
            }

            var ctor = validator.Constructors.First();
            var arguments = new List<string>();
            foreach (var parameter in baseValidator.Constructors.FirstOrDefault()?.Parameters ?? [])
            {
                if (ctor.Parameters.All(x => x.Name != parameter.Name))
                {
                    ctor.AddParameter(
                        parameter.Name == ValidatorProviderParameterName
                            ? template.GetTypeName(ValidatorProviderInterfaceTemplateId)
                            : parameter.Type,
                        parameter.Name);
                }

                arguments.Add(parameter.Name);
            }

            var typeArguments = CqrsGenericRequestHelpers.GetClosedTypeArguments(template, closedUse);
            ctor.InsertStatement(0, new CSharpInvocationStatement("Include")
                .AddArgument($"new {baseValidatorName}<{typeArguments}>({string.Join(", ", arguments)})")
                .AddMetadata("include-base-validator", true));
        });
    }

    private static bool TryFindBaseValidator(
        ICSharpFileBuilderTemplate template,
        IElement @base,
        string validatorTemplateId,
        string requestTemplateId,
        out CSharpClass baseValidator,
        out string baseValidatorName)
    {
        // The base request's validator in its own file
        var validatorTemplate = template.ExecutionContext.FindTemplateInstance<ICSharpFileBuilderTemplate>(
            TemplateDependency.OnModel(validatorTemplateId, @base));
        if (validatorTemplate?.CanRunTemplate() == true && FindValidatorClass(validatorTemplate.CSharpFile) is { } separate)
        {
            baseValidator = separate;
            baseValidatorName = template.TryGetTypeName(validatorTemplateId, @base, out var typeName) ? typeName : separate.Name;
            return true;
        }

        // Consolidated: the base request's validator sits in the base request's file
        var requestTemplate = template.ExecutionContext.FindTemplateInstance<ICSharpFileBuilderTemplate>(
            TemplateDependency.OnModel(requestTemplateId, @base));
        if (requestTemplate != null && FindValidatorClass(requestTemplate.CSharpFile) is { } consolidated)
        {
            // Resolving the base request adds the using for the namespace both classes share
            template.GetTypeName(requestTemplateId, @base);
            baseValidator = consolidated;
            baseValidatorName = consolidated.Name;
            return true;
        }

        baseValidator = null!;
        baseValidatorName = null!;
        return false;
    }

    private static CSharpClass? FindValidatorClass(CSharpFile file)
    {
        return file.Classes.FirstOrDefault(x => x.HasMetadata("validator"));
    }
}
