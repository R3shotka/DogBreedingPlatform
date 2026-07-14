using DogBreeding.Domain.Exceptions;

namespace DogBreeding.Domain.Entities;

public class BreederBenefit
{
    public Guid BreederId { get; private set; }
    public int FreeLimit { get; private set; }
    public int UsedCount { get; private set; }

    private BreederBenefit() { } // для EF Core

    public BreederBenefit(Guid breederId, int freeLimit)
    {
        if (freeLimit < 0)
            throw new DomainException("Free limit cannot be negative");

        BreederId = breederId;
        FreeLimit = freeLimit;
        UsedCount = 0;
    }

    public bool HasFreeSlot() => UsedCount < FreeLimit;

    public void UseFreeSlot()
    {
        if (!HasFreeSlot())
            throw new DomainException("Free publish limit exceeded");

        UsedCount++;
    }
}