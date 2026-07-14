using DogBreeding.Domain.Enums;
using DogBreeding.Domain.Exceptions;

namespace DogBreeding.Domain.Entities;

public class Litter
{
    public Guid Id { get; private set; }
    public Guid BreederId { get; private set; }
    public LitterStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Litter() { } // для EF Core

    public Litter(Guid breederId, LitterStatus initialStatus = LitterStatus.Draft)
    {
        Id = Guid.NewGuid();
        BreederId = breederId;
        Status = initialStatus;
        CreatedAt = DateTime.UtcNow;
    }

    public void Publish()
    {
        Status = LitterStatus.Published;
    }
}