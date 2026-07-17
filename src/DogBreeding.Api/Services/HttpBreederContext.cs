using DogBreeding.Application.Interfaces;

namespace DogBreeding.Api.Services;

public class HttpBreederContext : IBreederContext
{
    private readonly IHttpContextAccessor _accessor;

    public HttpBreederContext(IHttpContextAccessor accessor) => _accessor = accessor;

    public Guid BreederId => (Guid)_accessor.HttpContext!.Items["BreederId"]!;
}