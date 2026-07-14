using DogBreeding.Domain.Entities;

namespace DogBreeding.Application.Interfaces.Repositories;

public interface IBreederBenefitRepository
{
    Task<BreederBenefit?> GetByBreederIdAsync(Guid breederId, CancellationToken ct = default);
}