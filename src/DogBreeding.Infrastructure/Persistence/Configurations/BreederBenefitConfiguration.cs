using DogBreeding.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DogBreeding.Infrastructure.Persistence.Configurations;

public class BreederBenefitConfiguration : IEntityTypeConfiguration<BreederBenefit>
{
    public void Configure(EntityTypeBuilder<BreederBenefit> builder)
    {
        builder.ToTable("BreederBenefits");

        builder.HasKey(b => b.BreederId); // тут первинний ключ - сам BreederId, окремого Id немає

        builder.Property(b => b.FreeLimit)
            .IsRequired();

        builder.Property(b => b.UsedCount)
            .IsRequired();
        
        builder.HasData(new
        {
            BreederId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            FreeLimit = 3,
            UsedCount = 0
        });
    }
}