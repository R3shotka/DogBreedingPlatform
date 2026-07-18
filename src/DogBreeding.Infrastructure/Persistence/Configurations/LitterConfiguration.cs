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
    },
    new
    {
        Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Submitted,
        CreatedAt = new DateTime(2026, 7, 3, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Published,
        CreatedAt = new DateTime(2026, 7, 4, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("66666666-6666-6666-6666-666666666666"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Draft,
        CreatedAt = new DateTime(2026, 7, 5, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("77777777-7777-7777-7777-777777777777"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Approved,
        CreatedAt = new DateTime(2026, 7, 6, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("88888888-8888-8888-8888-888888888888"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Submitted,
        CreatedAt = new DateTime(2026, 7, 7, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("99999999-9999-9999-9999-999999999999"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Published,
        CreatedAt = new DateTime(2026, 7, 8, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Draft,
        CreatedAt = new DateTime(2026, 7, 9, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Approved,
        CreatedAt = new DateTime(2026, 7, 10, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Submitted,
        CreatedAt = new DateTime(2026, 7, 11, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Published,
        CreatedAt = new DateTime(2026, 7, 12, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Draft,
        CreatedAt = new DateTime(2026, 7, 13, 0, 0, 0, DateTimeKind.Utc)
    },
    new
    {
        Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
        BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Status = LitterStatus.Approved,
        CreatedAt = new DateTime(2026, 7, 14, 0, 0, 0, DateTimeKind.Utc)
    }
);
    }
}