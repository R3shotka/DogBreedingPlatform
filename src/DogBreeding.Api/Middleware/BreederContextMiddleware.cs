using DogBreeding.Domain.Exceptions;

namespace DogBreeding.Api.Middleware;

public class BreederContextMiddleware
{
    private readonly RequestDelegate _next;

    public BreederContextMiddleware(RequestDelegate next) => _next = next;

    
    public async Task InvokeAsync(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<RequireBreederContextAttribute>() is null)
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue("X-Breeder-Id", out var value)
            || !Guid.TryParse(value, out var breederId)
            || breederId == Guid.Empty)
        {
            throw new DomainException("X-Breeder-Id header is required.");
        }

        context.Items["BreederId"] = breederId;
        await _next(context);
    }
}