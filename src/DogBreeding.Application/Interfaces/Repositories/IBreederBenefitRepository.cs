namespace DogBreeding.Application.Interfaces.Repositories;

public interface IBreederBenefitRepository
{
    Task<bool> TryUseFreeSlotAsync(Guid breederId, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid breederId, CancellationToken ct = default);
}