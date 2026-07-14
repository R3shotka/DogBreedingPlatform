using DogBreeding.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DogBreeding.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Litter> Litters => Set<Litter>();
    public DbSet<BreederBenefit> BreederBenefits => Set<BreederBenefit>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}