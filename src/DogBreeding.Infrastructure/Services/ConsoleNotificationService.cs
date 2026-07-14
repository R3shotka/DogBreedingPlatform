using DogBreeding.Application.Interfaces;

namespace DogBreeding.Infrastructure.Services;

public class ConsoleNotificationService : INotificationService
{
    public Task NotifyLitterPublishedAsync(Guid litterId, Guid breederId, CancellationToken ct = default)
    {
        Console.WriteLine($"[EMAIL SIMULATION] Litter {litterId} published successfully for breeder {breederId}. " +
                          $"Notification email would be sent here.");
        return Task.CompletedTask;
    }
}