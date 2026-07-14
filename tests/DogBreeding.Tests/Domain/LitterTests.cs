using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Enums;

namespace DogBreeding.Tests.Domain;

public class LitterTests
{
    [Fact]
    public void Publish_SetsStatusToPublished()
    {
        var litter = new Litter(Guid.NewGuid(), LitterStatus.Approved);

        litter.Publish();

        Assert.Equal(LitterStatus.Published, litter.Status);
    }
}
