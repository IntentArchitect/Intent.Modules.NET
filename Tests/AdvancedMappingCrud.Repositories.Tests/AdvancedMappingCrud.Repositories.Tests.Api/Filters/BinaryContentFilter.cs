using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedMappingCrud.Repositories.Tests.Api.Controllers.FileTransfer;
using Intent.RoslynWeaver.Attributes;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.AspNetCore.Controllers.BinaryContentFilter", Version = "1.0")]

namespace AdvancedMappingCrud.Repositories.Tests.Api.Filters
{
    public class BinaryContentFilter : IOperationFilter
    {
        /// <summary>
        /// Configures operations decorated with the <see cref="BinaryContentAttribute" />.
        /// </summary>
        /// <param name="operation">The operation.</param>
        /// <param name="context">The context.</param>
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var attribute = context.MethodInfo.GetCustomAttributes(typeof(BinaryContentAttribute), false).FirstOrDefault();

            if (attribute == null)
            {
                return;
            }
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "Content-Disposition",
                In = ParameterLocation.Header,
                Required = false,
                Schema = new OpenApiSchema
                {
                    Type = JsonSchemaType.String
                },
                Description = "e.g. form-data; name=\"file\"; filename=example.txt"
            });
            var requestBody = new OpenApiRequestBody()
            {
                Required = true,
            };
            var contentProperty = typeof(OpenApiRequestBody).GetProperty(nameof(OpenApiRequestBody.Content))!;
            var content = (System.Collections.IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(contentProperty.PropertyType.GetGenericArguments()))!;
            content.Add("application/octet-stream", new OpenApiMediaType()
            {
                Schema = new OpenApiSchema()
                {
                    Type = JsonSchemaType.String,
                    Format = "binary",
                },
            });
            contentProperty.SetValue(requestBody, content);
            operation.RequestBody = requestBody;
        }
    }
}