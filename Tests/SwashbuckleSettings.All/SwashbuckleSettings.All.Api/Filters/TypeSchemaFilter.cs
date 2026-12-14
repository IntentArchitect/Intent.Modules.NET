using System;
using System.Text.Json.Nodes;
using Intent.RoslynWeaver.Attributes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.AspNetCore.Swashbuckle.TypeSchemaFilter", Version = "1.0")]

namespace SwashbuckleSettings.All.Api.Filters
{
    public class TypeSchemaFilter : ISchemaFilter
    {
        public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
        {
            if (schema is OpenApiSchema concreteSchema)
            {
                if (context.Type == typeof(TimeSpan) || context.Type == typeof(TimeSpan?))
                {
                    #pragma warning disable CS0618 // Example is obsolete on Microsoft.OpenApi 3.x; the OpenAPI 3.0 writer still reads it.
                    concreteSchema.Example = JsonValue.Create("00:00:00");
                    #pragma warning restore CS0618
                    concreteSchema.Examples = [JsonValue.Create("00:00:00")];
                }

                if (context.Type == typeof(DateOnly) || context.Type == typeof(DateOnly?))
                {
                    #pragma warning disable CS0618 // Example is obsolete on Microsoft.OpenApi 3.x; the OpenAPI 3.0 writer still reads it.
                    concreteSchema.Example = JsonValue.Create(DateTime.Today.ToString("yyyy-MM-dd"));
                    #pragma warning restore CS0618
                    concreteSchema.Examples = [JsonValue.Create(DateTime.Today.ToString("yyyy-MM-dd"))];
                }
            }
        }
    }
}