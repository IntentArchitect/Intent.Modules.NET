using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Modules.AspNetCore.Swashbuckle.Settings;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.Modules.Common.VisualStudio;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.AspNetCore.Swashbuckle.Templates.SwashbuckleConfiguration;

[IntentManaged(Mode.Merge, Signature = Mode.Merge)]
public partial class SwashbuckleConfigurationTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
{
    [IntentManaged(Mode.Fully)]
    public const string TemplateId = "Intent.AspNetCore.Swashbuckle.SwashbuckleConfiguration";

    [IntentManaged(Mode.Merge, Signature = Mode.Fully)]
    public SwashbuckleConfigurationTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
    {
        var isMicrosoftOpenApi_2_4_1 = OutputTarget.GetMaxNetAppVersion().Major >= 8;
        var useSimpleSchemaIdentifiers = ExecutionContext.Settings.GetSwaggerSettings().UseSimpleSchemaIdentifiers();
        var markNonNullableFieldsAsRequired = ExecutionContext.Settings.GetSwaggerSettings().MarkNonNullableFieldsAsRequired();

        AddNugetDependency(NugetPackages.SwashbuckleAspNetCore(OutputTarget));
        AddUsing("System");
        AddUsing("System.Collections.Generic");
        AddUsing("System.IO");
        AddUsing("System.Reflection");
        AddUsing("Microsoft.AspNetCore.Builder");
        AddUsing("Microsoft.Extensions.Configuration");
        AddUsing("Microsoft.Extensions.DependencyInjection");
        AddUsing("Swashbuckle.AspNetCore.SwaggerUI");
        
        if (isMicrosoftOpenApi_2_4_1)
        {
            AddUsing("Microsoft.OpenApi");
        }
        else
        {
            AddUsing("Microsoft.OpenApi.Models");
        }

        CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
            .AddClass("SwashbuckleConfiguration", @class =>
            {
                @class.Static();
                @class.AddMethod("IServiceCollection", "ConfigureSwagger",
                    method =>
                    {
                        method.Static();
                        method.AddParameter("IServiceCollection", "services", param => { param.WithThisModifier(); });
                        method.AddParameter("IConfiguration", "configuration");

                        method.AddStatement(new CSharpInvocationStatement("services.AddSwaggerGen")
                            .AddArgument(new CSharpLambdaBlock("options"), argument =>
                            {
                                var lambdaBlock = (CSharpLambdaBlock)argument;

                                lambdaBlock.AddStatement(new CSharpInvocationStatement("options.SwaggerDoc")
                                        .AddArgument(@"""v1""")
                                        .AddArgument(new CSharpObjectInitializerBlock("new OpenApiInfo")
                                            .AddInitStatement("Version", @"""v1""")
                                            .AddInitStatement("Title", $@"""{OutputTarget.ApplicationName()} API""")
                                        )
                                        .WithArgumentsOnNewLines()
                                    );

                                if (markNonNullableFieldsAsRequired)
                                {
                                    lambdaBlock.AddStatement("options.SchemaFilter<RequireNonNullablePropertiesSchemaFilter>();");
                                    lambdaBlock.AddStatement("options.SupportNonNullableReferenceTypes();");
                                }

                                lambdaBlock.AddStatement("options.CustomSchemaIds(SchemaIdSelector);");

                                var path = UseType("System.IO.Path");
                                lambdaBlock.AddStatement(
                                    $"var apiXmlFile = {path}.Combine(AppContext.BaseDirectory, $\"{{Assembly.GetExecutingAssembly().GetName().Name}}.xml\");",
                                    s => s.SeparatedFromPrevious());
                                lambdaBlock.AddIfStatement("File.Exists(apiXmlFile)", @if =>
                                {
                                    @if
                                        .AddStatement("options.IncludeXmlComments(apiXmlFile);")
                                        .SeparatedFromPrevious(false);
                                }).SeparatedFromNext();

                                if (TryGetTemplate<ICSharpTemplate>("Intent.Application.DependencyInjection.DependencyInjection", out _))
                                {
                                    lambdaBlock.AddStatement(
                                        $"var applicationXmlFile = {path}.Combine(AppContext.BaseDirectory," +
                                        $" $\"{{typeof({GetTypeName("Intent.Application.DependencyInjection.DependencyInjection")}).Assembly.GetName().Name}}.xml\");",
                                        s => s.SeparatedFromPrevious());
                                    lambdaBlock.AddIfStatement("File.Exists(applicationXmlFile)", @if =>
                                    {
                                        @if
                                            .AddStatement("options.IncludeXmlComments(applicationXmlFile);")
                                            .SeparatedFromPrevious(false);
                                    });
                                    lambdaBlock.AddStatement("");
                                }

                                if (TryGetTemplate<ICSharpTemplate>("Intent.Entities.NotFoundException", out _))
                                {
                                    lambdaBlock.AddStatement(
                                        $"var domainXmlFile = {path}.Combine(AppContext.BaseDirectory," +
                                        $" $\"{{typeof({GetTypeName("Intent.Entities.NotFoundException")}).Assembly.GetName().Name}}.xml\");");

                                    lambdaBlock.AddIfStatement("File.Exists(domainXmlFile)", @if =>
                                    {
                                        @if
                                            .AddStatement("options.IncludeXmlComments(domainXmlFile);")
                                            .SeparatedFromPrevious(false);
                                    });
                                    lambdaBlock.AddStatement("");
                                }
                            })
                            .WithArgumentsOnNewLines()
                            .AddMetadata("AddSwaggerGen", true)
                        );
                        method.AddStatement($@"return services;");
                    });

                @class.AddMethod("void", "UseSwashbuckle", method =>
                {
                    method.Static();
                    method.AddParameter("IApplicationBuilder", "app", conf => conf.WithThisModifier());
                    method.AddParameter("IConfiguration", "configuration");

                    method.AddStatement(new CSharpInvocationStatement("app.UseSwagger")
                        .AddMetadata("UseSwagger", true));

                    method.AddStatement(new CSharpInvocationStatement("app.UseSwaggerUI")
                        .AddArgument(new CSharpLambdaBlock("options")
                            .AddStatement($@"options.RoutePrefix = ""swagger"";")
                            .AddStatement(
                                $@"options.SwaggerEndpoint(""/swagger/v1/swagger.json"", ""{OutputTarget.ApplicationName()} API V1"");")
                            .AddStatement($@"options.OAuthAppName(""{OutputTarget.ApplicationName()} API"");")
                            .AddStatement($@"options.EnableDeepLinking();")
                            .AddStatement($@"options.DisplayOperationId();")
                            .AddStatement($@"options.DefaultModelsExpandDepth(2);")
                            .AddStatement($@"options.DefaultModelRendering(ModelRendering.Example);")
                            .AddStatement($@"options.DocExpansion(DocExpansion.List);")
                            .AddStatement($@"options.ShowExtensions();")
                            .AddStatement($@"options.EnableFilter(string.Empty);"))
                        .WithArgumentsOnNewLines()
                        .AddMetadata("UseSwaggerUI", true));
                });

                if (useSimpleSchemaIdentifiers)
                {
                    @class.AddMethod("string", "SchemaIdSelector", method =>
                    {
                        method.Private().Static();
                        method.AddParameter(UseType("System.Type"), "modelType");

                        method.AddIfStatement("modelType.IsArray", @if =>
                        {
                            @if.AddStatement(@"var elementType = modelType.GetElementType()!;");
                            @if.AddStatement(@"return $""{SchemaIdSelector(elementType)}Array"";");
                        });

                        method.AddStatement(@"var modelName = modelType.Name.Replace(""+"", ""."");", s => s.SeparatedFromPrevious());

                        method.AddIfStatement("!modelType.IsConstructedGenericType", @if =>
                        {
                            @if.AddStatement("return modelName;");
                        });

                        method.AddStatement(@"var baseName = modelName.Split('`').First();", s => s.SeparatedFromPrevious());

                        method.AddStatement(new CSharpAssignmentStatement(
                                new CSharpVariableDeclaration("genericArgs"),
                                new CSharpInvocationStatement("modelType.GetGenericArguments")
                                    .AddInvocation("Select", s => s.OnNewLine().AddArgument("SchemaIdSelector"))
                                    .AddInvocation("ToArray", s => s.OnNewLine())
                            )
                            .SeparatedFromPrevious());

                        method.AddStatement(@"return $""{baseName}Of{string.Join(""And"", genericArgs)}"";", s => s.SeparatedFromPrevious());
                    });
                }
                else
                {
                    @class.AddMethod("string", "SchemaIdSelector", method =>
                    {
                        method.Private().Static();
                        method.AddParameter(UseType("System.Type"), "modelType");

                        method.AddIfStatement("modelType.IsArray", @if =>
                        {
                            @if.AddStatement(@"var elementType = modelType.GetElementType()!;");
                            @if.AddStatement(@"return $""{SchemaIdSelector(elementType)}Array"";");
                        });

                        method.AddStatement(@"var typeName = modelType.FullName?.Replace(""+"", ""."") ?? modelType.Name.Replace(""+"", ""."");", s => s.SeparatedFromPrevious());

                        method.AddIfStatement("!modelType.IsConstructedGenericType", @if =>
                        {
                            @if.AddStatement("return typeName;");
                        });

                        method.AddStatement(@"var genericTypeDefName = modelType.GetGenericTypeDefinition().FullName;", s => s.SeparatedFromPrevious());
                        method.AddStatement(@"var baseName = (genericTypeDefName?.Split('`')[0] ?? modelType.Name.Split('`')[0]).Replace(""+"", ""."");");

                        method.AddStatement(new CSharpAssignmentStatement(
                                new CSharpVariableDeclaration("genericArgs"),
                                new CSharpInvocationStatement("modelType.GetGenericArguments")
                                    .AddInvocation("Select", s => s.OnNewLine().AddArgument("SchemaIdSelector"))
                                    .AddInvocation("ToArray", s => s.OnNewLine())
                            )
                            .SeparatedFromPrevious());

                        method.AddStatement(@"return $""{baseName}_Of_{string.Join(""_And_"", genericArgs)}"";", s => s.SeparatedFromPrevious());
                    });
                }
            });

        if (markNonNullableFieldsAsRequired)
        {
            CreateRequireNonNullablePropertiesSchemaFilter(CSharpFile);
        }

        if (HttpQueryHelper.NeedsHttpQueryOpenApi(OutputTarget))
        {
            CSharpFile.OnBuild(AddHttpQueryOpenApi);
        }
    }

    private void AddHttpQueryOpenApi(CSharpFile file)
    {
        var @class = file.Classes.First();
        var addSwaggerGen = @class.FindMethod("ConfigureSwagger")?.FindStatement(s => s.HasMetadata("AddSwaggerGen")) as CSharpInvocationStatement;
        if (addSwaggerGen?.Statements.FirstOrDefault() is not CSharpLambdaBlock swaggerGenOptions)
        {
            throw new InvalidOperationException("Could not find the AddSwaggerGen options lambda to register the HTTP QUERY OpenAPI support in.");
        }

        if (MicrosoftOpenApiVersion.IsV3(OutputTarget))
        {
            // Swashbuckle 11 describes QUERY actions itself and writes OpenAPI 3.2 natively once asked to.
            file.AddUsing("Microsoft.OpenApi");
            addSwaggerGen.InsertBelow(new CSharpInvocationStatement("services.Configure<SwaggerOptions>")
                .AddArgument(new CSharpLambdaBlock("options")
                    .AddStatement("options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_2;")));
        }
        else
        {
            var documentFilterName = this.GetHttpQueryDocumentFilterName();
            var documentSerializerName = this.GetOpenApi32DocumentSerializerName();

            // The .NET 10 package stays 10.2.3 at generation time. A project that later loads Swashbuckle 11
            // must take the native QUERY path: the 10.x serializer writes QUERY as x-oai-additionalOperations
            // on Microsoft.OpenApi 3.x while still labelling the document 3.2.0.
            swaggerGenOptions.AddIfStatement("(typeof(SwaggerGenerator).Assembly.GetName().Version?.Major ?? 0) < 11", stmt =>
            {
                stmt.AddStatement($"options.DocInclusionPredicate({documentFilterName}.ExcludeFromMainPass);");
                stmt.AddStatement($"options.DocumentFilter<{documentFilterName}>();");
            });

            addSwaggerGen.InsertBelow(new CSharpInvocationStatement("services.Configure<SwaggerOptions>")
                .AddArgument(new CSharpLambdaBlock("options")
                    .AddIfStatement("(typeof(SwaggerGenerator).Assembly.GetName().Version?.Major ?? 0) >= 11", stmt =>
                        // OpenApi3_2 is absent from Microsoft.OpenApi 2.x, so the name cannot appear in a .NET 10 build.
                        stmt.AddStatement("options.OpenApiVersion = Enum.Parse<OpenApiSpecVersion>(\"OpenApi3_2\");"))
                    .AddElseStatement(stmt =>
                        stmt.AddStatement($"options.CustomDocumentSerializer = new {documentSerializerName}();"))));
        }
        addSwaggerGen.InsertBelow(new CSharpInvocationStatement("services.Configure<SwaggerUIOptions>")
            .AddArgument(new CSharpLambdaBlock("options")
                .AddStatement("options.IndexStream = () => new MemoryStream(Encoding.UTF8.GetBytes(SwaggerUiIndex));")));

        file.AddUsing("System.Text");
        file.AddUsing("Swashbuckle.AspNetCore.Swagger");

        // Swagger UI shows QUERY operations from 5.34.0; Swashbuckle 10.3.1 still bundles 5.33.3.
        @class.AddField("string", "SwaggerUiVersion", field => field.PrivateConstant("\"5.34.1\""));
        @class.AddField("string", "SwaggerUiIndex", field =>
        {
            field.Private().Static().ReadOnly();
            field.WithComments("// Swashbuckle's own index page, with the Swagger UI assets taken from swagger-ui-dist instead of the bundled copy.");
            field.WithAssignment(""""
                $$"""
                <!DOCTYPE html>
                <html lang="en">
                <head>
                    <meta charset="UTF-8">
                    <title>%(DocumentTitle)</title>
                    <link rel="stylesheet" type="text/css" href="https://unpkg.com/swagger-ui-dist@{{SwaggerUiVersion}}/swagger-ui.css">
                    %(HeadContent)
                </head>
                <body>
                    <div id="swagger-ui"></div>
                    <script src="https://unpkg.com/swagger-ui-dist@{{SwaggerUiVersion}}/swagger-ui-bundle.js"></script>
                    <script src="https://unpkg.com/swagger-ui-dist@{{SwaggerUiVersion}}/swagger-ui-standalone-preset.js"></script>
                    <script>
                        window.onload = function () {
                            var configObject = JSON.parse('%(ConfigObject)');
                            // Swashbuckle's SubmitMethod enum has no QUERY, so "Try it out" would be hidden for QUERY operations.
                            configObject.supportedSubmitMethods = (configObject.supportedSubmitMethods || []).concat(["query"]);
                            configObject.dom_id = "#swagger-ui";
                            configObject.presets = [SwaggerUIBundle.presets.apis, SwaggerUIStandalonePreset];
                            configObject.layout = "StandaloneLayout";
                            window.ui = SwaggerUIBundle(configObject);
                        };
                    </script>
                </body>
                </html>
                """
                """");
        });
    }

    private void CreateRequireNonNullablePropertiesSchemaFilter(CSharpFile cSharpFile)
    {
        var isMicrosoftOpenApi_2_4_1 = OutputTarget.GetMaxNetAppVersion().Major >= 8;
        cSharpFile.AddUsing("System.Linq");
        if (!isMicrosoftOpenApi_2_4_1)
        {
            cSharpFile.AddUsing("System.Text.Json.Nodes");
        }
        cSharpFile
            .AddClass("RequireNonNullablePropertiesSchemaFilter", @class =>
            {
                @class.Internal();
                @class.ExtendsClass(UseType("Swashbuckle.AspNetCore.SwaggerGen.ISchemaFilter"));
                @class.AddMethod("void", "Apply", method =>
                {
                    if (isMicrosoftOpenApi_2_4_1)
                    {
                        method.AddParameter("IOpenApiSchema", "schema");
                        method.AddParameter("SchemaFilterContext", "context");
                        method.AddIfStatement("schema is not OpenApiSchema concreteSchema", stmt =>
                        {
                            stmt.AddStatement("return;");
                        });
                        method.AddIfStatement("concreteSchema.Properties == null || concreteSchema.Required == null", stmt =>
                        {
                            stmt.AddStatement("return;");
                        });
                        method.AddObjectInitStatement("var additionalRequiredProps", @"concreteSchema.Properties
                .Where(x => (x.Value is OpenApiSchema propSchema)
                    && (propSchema.Type & JsonSchemaType.Null) == 0
                    && !concreteSchema.Required.Contains(x.Key))
                .Select(x => x.Key);");
                    }
                    else
                    {
                        method.AddParameter("OpenApiSchema", "schema");
                        method.AddParameter("SchemaFilterContext", "context");
                        method.AddObjectInitStatement("var additionalRequiredProps", @"schema.Properties
                .Where(x => !x.Value.Nullable && !schema.Required.Contains(x.Key))
                .Select(x => x.Key);");
                    }

                    method.AddForEachStatement("propKey", "additionalRequiredProps", @foreach =>
                    {
                        if (isMicrosoftOpenApi_2_4_1)
                        {
                            @foreach.AddStatement("concreteSchema.Required.Add(propKey);");
                        }
                        else
                        {
                            @foreach.AddStatement("schema.Required.Add(propKey);");
                        }
                    });
                });
            });
    }

    [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
    protected override CSharpFileConfig DefineFileConfig()
    {
        return CSharpFile.GetConfig();
    }

    [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
    public override string TransformText()
    {
        return CSharpFile.ToString();
    }

    public CSharpFile CSharpFile { get; }
}