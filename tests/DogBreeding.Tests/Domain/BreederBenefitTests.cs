using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Exceptions;

namespace DogBreeding.Tests.Domain;

public class BreederBenefitTests
{
    [Fact]
    public void UseFreeSlot_WhenSlotAvailable_IncrementsUsedCount()
    {
        var benefit = new BreederBenefit(Guid.NewGuid(), freeLimit: 3);

        benefit.UseFreeSlot();

        Assert.Equal(1, benefit.UsedCount);
        Assert.True(benefit.HasFreeSlot());
    }

    [Fact]
    public void UseFreeSlot_WhenLimitExhausted_ThrowsDomainException()
    {
        var benefit = new BreederBenefit(Guid.NewGuid(), freeLimit: 1);
        benefit.UseFreeSlot();

        Assert.Throws<DomainException>(() => benefit.UseFreeSlot());
        Assert.Equal(1, benefit.UsedCount);
    }

    [Fact]
    public void HasFreeSlot_AtExactLimitBoundary_ReturnsFalse()
    {
        var benefit = new BreederBenefit(Guid.NewGuid(), freeLimit: 1);
        benefit.UseFreeSlot();

        Assert.False(benefit.HasFreeSlot());
    }

    [Fact]
    public void Constructor_NegativeFreeLimit_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new BreederBenefit(Guid.NewGuid(), freeLimit: -1));
    }
}
