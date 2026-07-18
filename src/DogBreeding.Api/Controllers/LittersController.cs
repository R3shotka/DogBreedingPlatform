using DogBreeding.Api.Middleware;
using DogBreeding.Application.DTOs;
using DogBreeding.Application.Interfaces;
using DogBreeding.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace DogBreeding.Api.Controllers;

// TODO: X-Breeder-Id header імітує авторизацію згідно з умовою завдання.
// У production тут мав би бути [Authorize] + JWT
[RequireBreederContext]
[ApiController]
[Route("api/litters")]
public class LittersController : ControllerBase
{
    private readonly ILitterPublishService _publishService;
    private readonly ILitterQueryService _queryService;
    private readonly IBreederContext _breederContext;

    public LittersController(
        ILitterPublishService publishService,
        ILitterQueryService queryService,
        IBreederContext breederContext)
    {
        _publishService = publishService;
        _queryService = queryService;
        _breederContext = breederContext;
    }

    [HttpPost("{litterId:guid}/publish")]
    public async Task<IActionResult> Publish(Guid litterId, CancellationToken ct)
    {
        await _publishService.PublishAsync(litterId, _breederContext.BreederId, ct);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<LitterDto>>> GetLitters(
        [FromQuery] LitterListQuery query,
        CancellationToken ct)
    {
        var result = await _queryService.GetLittersAsync(_breederContext.BreederId, query, ct);
        return Ok(result);
    }
}