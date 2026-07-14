using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Enums;
using DogBreeding.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DogBreeding.Infrastructure.Repositories;

public class LitterRepository : ILitterRepository
{
    private readonly AppDbContext _context;

    public LitterRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Litter?> GetByIdAsync(Guid id)
    {
        return await _context.Litters.FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<(IReadOnlyList<Litter> Items, int TotalCount)> GetPagedAsync(
        Guid breederId,
        LitterStatus? status,
        int pageNumber,
        int pageSize)
    {
        var query = _context.Litters
            .AsNoTracking()
            .Where(l => l.BreederId == breederId);

        if (status.HasValue)
            query = query.Where(l => l.Status == status.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }
}