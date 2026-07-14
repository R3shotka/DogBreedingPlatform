using DogBreeding.Application.DTOs;

namespace DogBreeding.Application.Services;

public interface ILitterQueryService
{
    Task<PagedResult<LitterDto>> GetLittersAsync(Guid breederId, LitterListQuery query, CancellationToken ct = default);
}