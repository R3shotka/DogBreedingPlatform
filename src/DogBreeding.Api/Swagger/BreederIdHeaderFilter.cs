using DogBreeding.Api.Middleware;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace DogBreeding.Api.Swagger;

// Суто для документації в Swagger UI: додає поле X-Breeder-Id для ендпоінтів,
// позначених [RequireBreederContext]. На реальну обробку запиту не впливає —
// заголовок як і раніше читає BreederContextMiddleware.
public class BreederIdHeaderFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var requiresBreederContext = context.MethodInfo.DeclaringType?
            .GetCustomAttributes(true)
            .OfType<RequireBreederContextAttribute>()
            .Any() ?? false;

        if (!requiresBreederContext)
            return;

        operation.Parameters ??= new List<OpenApiParameter>();

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-Breeder-Id",
            In = ParameterLocation.Header,
            Required = true,
            Description = "Ідентифікатор поточного заводчика (імітація авторизації).",
            Schema = new OpenApiSchema { Type = "string", Format = "uuid" }
        });
    }
}