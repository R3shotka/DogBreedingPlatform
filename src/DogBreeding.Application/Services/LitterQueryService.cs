using DogBreeding.Application.DTOs;
using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Domain.Entities;

namespace DogBreeding.Application.Services;

public class LitterQueryService : ILitterQueryService
{
    private readonly ILitterRepository _litterRepository;

    public LitterQueryService(ILitterRepository litterRepository)
    {
        _litterRepository = litterRepository;
    }

    public async Task<PagedResult<LitterDto>> GetLittersAsync(Guid breederId, LitterListQuery query, CancellationToken ct = default)
    {
        var (pageNumber, pageSize) = query.GetSafePagination();

        var (items, totalCount) = await _litterRepository.GetPagedAsync(
            breederId, query.Status, pageNumber, pageSize, ct);

        return new PagedResult<LitterDto>
        {
            Items = items.Select(MapToDto).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    private static LitterDto MapToDto(Litter litter) => new()
    {
        Id = litter.Id,
        BreederId = litter.BreederId,
        Status = litter.Status.ToString(),
        CreatedAt = litter.CreatedAt
    };
}