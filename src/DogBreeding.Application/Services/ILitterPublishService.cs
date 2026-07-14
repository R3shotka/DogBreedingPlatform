namespace DogBreeding.Application.Services;

public interface ILitterPublishService
{
    Task PublishAsync(Guid litterId, Guid breederId);
}