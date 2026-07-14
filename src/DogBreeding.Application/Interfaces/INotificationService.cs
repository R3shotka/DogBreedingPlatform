namespace DogBreeding.Application.Interfaces;

public interface INotificationService
{
    Task NotifyLitterPublishedAsync(Guid litterId, Guid breederId, CancellationToken ct = default);
}