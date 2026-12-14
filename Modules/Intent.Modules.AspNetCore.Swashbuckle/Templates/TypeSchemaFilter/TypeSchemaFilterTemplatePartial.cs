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

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.AspNetCore.Swashbuckle.Templates.TypeSchemaFilter
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class TypeSchemaFilterTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.AspNetCore.Swashbuckle.TypeSchemaFilter";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public TypeSchemaFilterTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            var isMicrosoftOpenApi_2_4_1 = OutputTarget.GetMaxNetAppVersion().Major >= 8;
            var openApiNamespace = isMicrosoftOpenApi_2_4_1 ? "Microsoft.OpenApi" : "Microsoft.OpenApi.Models";
            // Microsoft.OpenApi 2.x writes Example on OpenAPI 3.0 and ignores Examples.
            // 3.x marks Example obsolete and writes Examples on OpenAPI 3.1 and later.
            // Set both so one generated filter keeps the sample on Swashbuckle 10 and 11.
            void AddExample(IHasCSharpStatements target, string value)
            {
                if (!isMicrosoftOpenApi_2_4_1)
                {
                    target.AddStatement($"concreteSchema.Example = JsonValue.Create({value});");
                    return;
                }

                target.AddStatement("#pragma warning disable CS0618 // Example is obsolete on Microsoft.OpenApi 3.x; the OpenAPI 3.0 writer still reads it.");
                target.AddStatement($"concreteSchema.Example = JsonValue.Create({value});");
                target.AddStatement("#pragma warning restore CS0618");
                target.AddStatement($"concreteSchema.Examples = [JsonValue.Create({value})];");
            }

            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddUsing("System")
                .AddUsing(openApiNamespace)
                .AddUsing("Swashbuckle.AspNetCore.SwaggerGen");
            
            if (isMicrosoftOpenApi_2_4_1)
            {
                CSharpFile.AddUsing("System.Text.Json.Nodes");
            }
            else
            {
                CSharpFile.AddUsing("Microsoft.OpenApi.Any");
            }
            
            CSharpFile.AddClass("TypeSchemaFilter", @class =>
                {
                    @class.ImplementsInterface("ISchemaFilter");
                    @class.AddMethod("void", "Apply", method =>
                    {
                        if (isMicrosoftOpenApi_2_4_1)
                        {
                            method
                                .AddParameter("IOpenApiSchema", "schema")
                                .AddParameter("SchemaFilterContext", "context");
                            method.AddIfStatement("schema is OpenApiSchema concreteSchema", outerIf =>
                            {
                                outerIf.AddIfStatement("context.Type == typeof(TimeSpan) || context.Type == typeof(TimeSpan?)", stmt =>
                                {
                                    AddExample(stmt, "\"00:00:00\"");
                                });
                                outerIf.AddIfStatement("context.Type == typeof(DateOnly) || context.Type == typeof(DateOnly?)", stmt =>
                                {
                                    AddExample(stmt, "DateTime.Today.ToString(\"yyyy-MM-dd\")");
                                });
                            });
                        }
                        else
                        {
                            method
                                .AddParameter("OpenApiSchema", "schema")
                                .AddParameter("SchemaFilterContext", "context");
                            method.AddIfStatement("context.Type == typeof(TimeSpan) || context.Type == typeof(TimeSpan?)", stmt =>
                            {
                                stmt.AddStatement("schema.Example = new OpenApiString(\"00:00:00\"); // Set your desired format here");
                                stmt.AddStatement("schema.Type = \"string\"; // Override the default representation to be a string");
                            });
                            method.AddIfStatement("context.Type == typeof(DateOnly) || context.Type == typeof(DateOnly?)", stmt =>
                            {
                                stmt.AddStatement("schema.Example = new OpenApiString(DateTime.Today.ToString(\"yyyy-MM-dd\")); // Set your desired format here");
                                stmt.AddStatement("schema.Type = \"string\"; // Override the default representation to be a string");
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