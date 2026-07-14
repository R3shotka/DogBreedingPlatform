using DogBreeding.Application.DTOs;
using DogBreeding.Application.Services;
using DogBreeding.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace DogBreeding.Api.Controllers;

// TODO: X-Breeder-Id header імітує авторизацію згідно з умовою завдання.
// У production тут мав би бути [Authorize] + JWT
[ApiController]
[Route("api/litters")]
public class LittersController : ControllerBase
{
    private readonly ILitterPublishService _publishService;
    private readonly ILitterQueryService _queryService;

    public LittersController(ILitterPublishService publishService, ILitterQueryService queryService)
    {
        _publishService = publishService;
        _queryService = queryService;
    }

    [HttpPost("{litterId:guid}/publish")]
    public async Task<IActionResult> Publish(
        Guid litterId,
        [FromHeader(Name = "X-Breeder-Id")] Guid? breederId,
        CancellationToken ct)
    {
        EnsureBreederIdProvided(breederId);
        await _publishService.PublishAsync(litterId, breederId!.Value, ct);
        return NoContent();
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<LitterDto>>> GetLitters(
        [FromQuery] LitterListQuery query,
        [FromHeader(Name = "X-Breeder-Id")] Guid? breederId,
        CancellationToken ct)
    {
        EnsureBreederIdProvided(breederId);
        var result = await _queryService.GetLittersAsync(breederId!.Value, query, ct);
        return Ok(result);
    }

    // TODO: Перевірка обов'язковості заголовка продубльована виклик-у-виклик
    // в обох екшенах цього контролера. При збільшенні кількості ендпоінтів
    // варто винести це в окремий ActionFilter (RequireBreederIdHeaderAttribute),
    // застосований на рівні класу, щоб уникнути повторення в кожному новому методі.
    private static void EnsureBreederIdProvided(Guid? breederId)
    {
        if (breederId is null || breederId == Guid.Empty)
            throw new DomainException("X-Breeder-Id header is required.");
    }
}