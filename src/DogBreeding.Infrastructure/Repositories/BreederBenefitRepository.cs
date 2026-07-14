using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Domain.Entities;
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

    public async Task<BreederBenefit?> GetByBreederIdAsync(Guid breederId, CancellationToken ct = default)
    {
        return await _context.BreederBenefits.FirstOrDefaultAsync(b => b.BreederId == breederId, ct);
    }
}