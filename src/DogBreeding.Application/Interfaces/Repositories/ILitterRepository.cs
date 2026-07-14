using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Enums;

namespace DogBreeding.Application.Interfaces.Repositories;

public interface ILitterRepository
{
    Task<Litter?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<(IReadOnlyList<Litter> Items, int TotalCount)> GetPagedAsync(
        Guid breederId,
        LitterStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);
}