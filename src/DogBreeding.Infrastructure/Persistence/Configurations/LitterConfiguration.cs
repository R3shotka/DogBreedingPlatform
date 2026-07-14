using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DogBreeding.Infrastructure.Persistence.Configurations;

public class LitterConfiguration : IEntityTypeConfiguration<Litter>
{
    public void Configure(EntityTypeBuilder<Litter> builder)
    {
        builder.ToTable("Litters");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.BreederId)
            .IsRequired();

        builder.Property(l => l.Status)
            .IsRequired()
            .HasConversion<int>(); // enum зберігається як число (0,1,2,3), а не як текст

        builder.Property(l => l.CreatedAt)
            .IsRequired();

        builder.HasIndex(l => l.BreederId); // прискорює GetPagedAsync/фільтрацію по заводчику
        
        builder.HasData(
            new
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Status = LitterStatus.Approved,
                CreatedAt = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Status = LitterStatus.Draft,
                CreatedAt = new DateTime(2026, 7, 2, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}