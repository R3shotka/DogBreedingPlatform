using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DogBreeding.Infrastructure.Repositories;

public class BreederBenefitRepository : IBreederBenefitRepository
{
    private readonly AppDbContext _context;

    public BreederBenefitRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> TryUseFreeSlotAsync(Guid breederId, CancellationToken ct = default)
    {
        var rowsAffected = await _context.BreederBenefits
            .Where(b => b.BreederId == breederId && b.UsedCount < b.FreeLimit)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.UsedCount, b => b.UsedCount + 1), ct);
        return rowsAffected == 1;
    }

    public async Task<bool> ExistsAsync(Guid breederId, CancellationToken ct = default)
    {
        return await _context.BreederBenefits.AnyAsync(b => b.BreederId == breederId, ct);
    }
}