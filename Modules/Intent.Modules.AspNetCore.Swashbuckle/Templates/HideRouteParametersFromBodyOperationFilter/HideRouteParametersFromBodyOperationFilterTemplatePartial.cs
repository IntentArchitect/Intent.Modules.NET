using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;
using Newtonsoft.Json.Schema;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.AspNetCore.Swashbuckle.Templates.HideRouteParametersFromBodyOperationFilter
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class HideRouteParametersFromBodyOperationFilterTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.AspNetCore.Swashbuckle.HideRouteParametersFromBodyOperationFilter";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public HideRouteParametersFromBodyOperationFilterTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            var isMicrosoftOpenApi_2_4_1 = OutputTarget.GetMaxNetAppVersion().Major >= 8;
            // The 3.x content shape compiles on Microsoft.OpenApi 2.x as well, so a project that stays on
            // Swashbuckle 10 or moves to 11 gets the same filter. QUERY wiring stays on MicrosoftOpenApiVersion.IsV3.
            var usesMicrosoftOpenApiV3 = isMicrosoftOpenApi_2_4_1;
            var openApiNamespace = isMicrosoftOpenApi_2_4_1 ? "Microsoft.OpenApi" : "Microsoft.OpenApi.Models";

            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddUsing("System.Linq")
                .AddUsing(openApiNamespace)
                .AddUsing("Swashbuckle.AspNetCore.SwaggerGen")
                .AddUsing("System.Collections.Generic")
                .AddClass($"HideRouteParametersFromBodyOperationFilter", @class =>
                {
                    @class.ImplementsInterface("IOperationFilter");
                    @class.WithComments(new[]
                    {
                        "/// <summary>",
                        "/// Operation filter that removes properties from request body schema when they are already defined as route parameters.",
                        "/// This prevents duplicate documentation of parameters that are supplied via the URL.",
                        "/// </summary>"
                    });
                    /*We must exclude strings because when non-null reference types are not supplied in the body, asp.net validation will reject the request since a default value cannot be inferred
                    By removing this you will break typical requests for applications using documentDBs like Mongo, or edge cases like where a user supplied primary key is a string
                    If this becomes problematic, consider removing this file entirely and instead using request-to-command mapping pattern as described in CQRS guidance */
                    @class.AddMethod("bool", "IsPlainStringSchema", method =>
                    {
                        method.Private();
                        method.Static();
                        if (isMicrosoftOpenApi_2_4_1)
                        {
                            method.AddParameter("IOpenApiSchema", "schema");
                            method.AddReturn("""schema is OpenApiSchema openApiSchema && (openApiSchema.Type & JsonSchemaType.String) == JsonSchemaType.String && openApiSchema.Format != "uuid" """);
                        }
                        else
                        {
                            method.AddParameter("OpenApiSchema", "schema");
                            method.AddReturn("""schema.Type == "string" && schema.Format != "uuid" """);
                        }
                    });
                    @class.AddMethod("void", "Apply", method =>
                    {
                        method
                            .AddParameter("OpenApiOperation", "operation")
                            .AddParameter("OperationFilterContext", "context");

                        method.AddStatement("// Only process operations with both route parameters and a request body");
                        method.AddIfStatement("operation.Parameters == null || operation.RequestBody?.Content == null", stmt =>
                        {
                            stmt.AddReturn("");
                            stmt.BeforeSeparator = CSharpCodeSeparatorType.None;
                        });

                        if (isMicrosoftOpenApi_2_4_1)
                        {
                            method.AddStatement("var parameters = operation.Parameters;");
                            method.AddStatement("var requestBody = operation.RequestBody;");
                            method.AddIfStatement("requestBody?.Content == null", stmt =>
                            {
                                stmt.AddReturn("");
                            });
                            method.AddStatement("var requestBodyContent = requestBody.Content;");

                            method.AddStatement("// Get all route parameter names (case-insensitive for matching)", c => c.SeparatedFromPrevious());
                            method.AddStatements(
                                """
                var routeParameters = parameters
                    .Where(p => p.In == ParameterLocation.Path && !string.IsNullOrEmpty(p.Name))
                    .Select(p => p.Name!.ToLowerInvariant())
                    .ToHashSet();
                """.ConvertToStatements());
                        }
                        else
                        {
                            method.AddStatement("// Get all route parameter names (case-insensitive for matching)", c => c.SeparatedFromPrevious());
                            method.AddStatements(
                                """
                var routeParameters = operation.Parameters
                    .Where(p => p.In == ParameterLocation.Path)
                    .Select(p => p.Name.ToLowerInvariant())
                    .ToHashSet();
                """.ConvertToStatements());
                        }
                        method.AddIfStatement("routeParameters.Count == 0", stmt =>
                        {
                            stmt.AddReturn("");
                        });
                        method.AddStatement("// Process each content type in the request body", c => c.SeparatedFromPrevious());
                        if (isMicrosoftOpenApi_2_4_1)
                        {
                            method.AddForEachStatement("contentType", "requestBodyContent.Keys.ToList()", forEach =>
                            {
                                forEach.BeforeSeparator = CSharpCodeSeparatorType.None;
                                if (usesMicrosoftOpenApiV3)
                                {
                                    // Schema can only be set on the concrete OpenApiMediaType
                                    forEach.AddIfStatement("requestBodyContent[contentType] is not OpenApiMediaType content", stmt =>
                                    {
                                        stmt.AddStatement("continue;");
                                    });
                                }
                                else
                                {
                                    forEach.AddStatement("var content = requestBodyContent[contentType];");
                                    forEach.AddIfStatement("content == null", stmt =>
                                    {
                                        stmt.AddStatement("continue;");
                                    });
                                }
                                forEach.AddStatement("var schema = content.Schema;");
                                forEach.AddIfStatement("schema == null", stmt =>
                                {
                                    stmt.AddStatement("continue;");
                                });
                                forEach.AddStatement("// Handle schema references - resolve them from the schema repository", s => s.SeparatedFromPrevious());
                                forEach.AddStatement("OpenApiSchema? concreteSchema = null;");
                                forEach.AddIfStatement("schema is OpenApiSchemaReference schemaReference", stmt =>
                                {
                                    stmt.BeforeSeparator = CSharpCodeSeparatorType.None;
                                    stmt.AddStatement("// Resolve the referenced schema from the schema repository");
                                    stmt.AddStatement("var schemaId = schemaReference.Reference.Id;");
                                    stmt.AddIfStatement("schemaId == null", ifStmt => ifStmt.AddStatement("continue;"));
                                    stmt.AddIfStatement("context.SchemaRepository.Schemas.TryGetValue(schemaId, out var resolvedSchema)", innerStmt =>
                                    {
                                        innerStmt.AddStatement("concreteSchema = resolvedSchema as OpenApiSchema;");
                                    });
                                });
                                forEach.AddElseIfStatement("schema is OpenApiSchema directSchema", elseIf =>
                                {
                                    elseIf.AddStatement("concreteSchema = directSchema;");
                                });
                                forEach.AddIfStatement("concreteSchema?.Properties == null || !concreteSchema.Properties.Any()", stmt =>
                                {
                                    stmt.AddStatement("continue;");
                                });
                                forEach.AddStatement("// Find properties that match route parameter names (case-insensitive)", s => s.SeparatedFromPrevious());
                                forEach.AddStatements(
                                    """
                var propertyKeysToRemove = concreteSchema.Properties
                    .Where(property => routeParameters.Contains(property.Key.ToLowerInvariant()) && !IsPlainStringSchema(property.Value))
                    .Select(property => property.Key)
                    .ToList();
                """.ConvertToStatements());
                                forEach.AddIfStatement("propertyKeysToRemove.Count == 0", stmt =>
                                {
                                    stmt.AddStatement("continue;");
                                });
                                forEach.AddStatement("// Clone the schema before mutating - concreteSchema is cached and shared across every operation that references the same DTO", s => s.SeparatedFromPrevious());
                                forEach.AddStatement("var clonedSchema = (OpenApiSchema)concreteSchema.CreateShallowCopy();");
                                forEach.AddIfStatement("clonedSchema.Properties == null", stmt =>
                                {
                                    stmt.AddStatement("continue;");
                                });
                                forEach.AddStatement("// Remove matching properties from the clone only", s => s.SeparatedFromPrevious());
                                forEach.AddForEachStatement("propertyKey", "propertyKeysToRemove", innerForEach =>
                                {
                                    innerForEach.BeforeSeparator = CSharpCodeSeparatorType.None;
                                    innerForEach.AddStatement("clonedSchema.Properties.Remove(propertyKey);");
                                    innerForEach.AddIfStatement("clonedSchema.Required != null", ifStmt =>
                                    {
                                        ifStmt.AddStatement("clonedSchema.Required.Remove(propertyKey);");
                                    });
                                });
                                forEach.AddStatement("// Point this operation's content at the clone instead of the shared original", s => s.SeparatedFromPrevious());
                                forEach.AddStatement("content.Schema = clonedSchema;");
                            });
                        }
                        else
                        {
                            method.AddForEachStatement("contentType", "operation.RequestBody.Content.Keys.ToList()", forEach =>
                            {
                                forEach.BeforeSeparator = CSharpCodeSeparatorType.None;
                                forEach.AddStatement("var content = operation.RequestBody.Content[contentType];");
                                forEach.AddStatement("var schema = content.Schema;");
                                forEach.AddIfStatement("schema == null", stmt =>
                                {
                                    stmt.AddStatement("continue;");
                                });
                                forEach.AddStatement("// Handle schema references", s => s.SeparatedFromPrevious());
                                forEach.AddIfStatement("schema.Reference != null", stmt =>
                                {
                                    stmt.BeforeSeparator = CSharpCodeSeparatorType.None;
                                    stmt.AddStatement("// Get the actual schema from the context");
                                    stmt.AddStatement("var schemaRepository = context.SchemaRepository.Schemas;");
                                    stmt.AddStatement("var schemaId = schema.Reference.Id;");
                                    stmt.AddIfStatement("schemaRepository.TryGetValue(schemaId, out var referencedSchema)", innerStmt =>
                                    {
                                        innerStmt.AddStatement("schema = referencedSchema;");
                                    });
                                });
                                forEach.AddIfStatement("schema.Properties == null || !schema.Properties.Any()", stmt =>
                                {
                                    stmt.AddStatement("continue;");
                                });
                                forEach.AddStatement("// Find properties that match route parameter names (case-insensitive)", s => s.SeparatedFromPrevious());
                                forEach.AddStatements(
                                    """
                var propertiesToRemove = schema.Properties.Keys
                    .Where(key => routeParameters.Contains(key.ToLowerInvariant()) && !IsPlainStringSchema(schema.Properties[key]))
                    .ToList();
                """.ConvertToStatements());
                                forEach.AddIfStatement("propertiesToRemove.Count == 0", stmt =>
                                {
                                    stmt.AddStatement("continue;");
                                });
                                forEach.AddStatement("// Create a new schema with the filtered properties", s => s.SeparatedFromPrevious());

                                forEach.AddStatements(
                                    """
                var newSchema = new OpenApiSchema
                {
                    Type = schema.Type,
                    Format = schema.Format,
                    Description = schema.Description,
                    Nullable = schema.Nullable,
                    Properties = new Dictionary<string, OpenApiSchema>(schema.Properties),
                    Required = new HashSet<string>(schema.Required),
                    AdditionalPropertiesAllowed = schema.AdditionalPropertiesAllowed,
                    AdditionalProperties = schema.AdditionalProperties
                };
                """.ConvertToStatements());
                                forEach.AddStatement("// Remove matching properties from the new schema", s => s.SeparatedFromPrevious());
                                forEach.AddForEachStatement("propertyName", "propertiesToRemove", innerForEach =>
                                {
                                    innerForEach.BeforeSeparator = CSharpCodeSeparatorType.None;
                                    innerForEach.AddStatement("newSchema.Properties.Remove(propertyName);");
                                    innerForEach.AddStatement("newSchema.Required.Remove(propertyName);");
                                });
                                forEach.AddStatement("// Replace the content schema with the new filtered schema", s => s.SeparatedFromPrevious());
                                forEach.AddStatement("operation.RequestBody.Content[contentType].Schema = newSchema;");
                            });
                        }
                    });
                });
        }

        public override bool CanRunTemplate()
        {
            return base.CanRunTemplate() &&
            ExecutionContext.FindTemplateInstances<ICSharpFileBuilderTemplate>(TemplateDependency.OnTemplate("Distribution.SwashbuckleConfiguration")).Any();
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Fully)]
        protected override CSharpFileConfig DefineFileConfig()
        {
            return CSharpFile.GetConfig();
        }

        [IntentManaged(Mode.Fully)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }
    }
}
