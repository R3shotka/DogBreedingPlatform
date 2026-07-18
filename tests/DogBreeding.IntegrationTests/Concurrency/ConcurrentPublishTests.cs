using DogBreeding.Application.Interfaces;
using DogBreeding.Application.Services;
using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Enums;
using DogBreeding.Domain.Exceptions;
using DogBreeding.Infrastructure.Persistence;
using DogBreeding.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DogBreeding.IntegrationTests.Concurrency;

public class ConcurrentPublishTests : IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.db");
    private static readonly Guid BreederId = Guid.NewGuid();

    private const int FreeLimit = 2;
    private const int LitterCount = 4;

    public async Task InitializeAsync()
    {
        using var ctx = CreateDbContext();
        await ctx.Database.EnsureCreatedAsync();

        // WAL mode зберігається в файлі БД — достатньо встановити один раз
        await ctx.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL");

        ctx.BreederBenefits.Add(new BreederBenefit(BreederId, freeLimit: FreeLimit));
        for (var i = 0; i < LitterCount; i++)
            ctx.Litters.Add(new Litter(BreederId, LitterStatus.Approved));

        await ctx.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await Task.CompletedTask;
        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }

    [Fact]
    public async Task PublishAsync_ConcurrentRequests_OnlyFreeSlotCountSucceed()
    {
        // Arrange: отримуємо Id тільки тестових виводків (EnsureCreated також вставляє HasData-seed)
        using var setupCtx = CreateDbContext();
        var savedLitterIds = await setupCtx.Litters
            .Where(l => l.BreederId == BreederId)
            .Select(l => l.Id)
            .ToListAsync();

        var barrier = new Barrier(participantCount: LitterCount);

        var tasks = savedLitterIds.Select(litterId => Task.Run(async () =>
        {
            var service = CreateService();
            barrier.SignalAndWait();
            try
            {
                await service.PublishAsync(litterId, BreederId);
                return (Success: true, Exception: (Exception?)null);
            }
            catch (DomainException ex)
            {
                return (Success: false, Exception: (Exception?)ex);
            }
        })).ToList();

        var results = await Task.WhenAll(tasks);

        // Assert: результати задач
        var successCount = results.Count(r => r.Success);
        var failCount = results.Count(r => !r.Success);

        Assert.Equal(FreeLimit, successCount);
        Assert.Equal(LitterCount - FreeLimit, failCount);
        Assert.All(
            results.Where(r => !r.Success),
            r => Assert.Equal("Free publish limit exceeded", r.Exception!.Message)
        );

        // Assert: стан БД через окремий DbContext
        using var verifyCtx = CreateDbContext();

        var benefit = await verifyCtx.BreederBenefits.SingleAsync(b => b.BreederId == BreederId);
        Assert.Equal(FreeLimit, benefit.UsedCount);

        var publishedCount = await verifyCtx.Litters.CountAsync(l => l.BreederId == BreederId && l.Status == LitterStatus.Published);
        Assert.Equal(FreeLimit, publishedCount);

        var auditPublished = await verifyCtx.AuditLogs.CountAsync(a => a.Action == "Published for free");
        var auditFailed = await verifyCtx.AuditLogs.CountAsync(a => a.Action == "Publish attempt failed - limits exceeded");
        Assert.Equal(FreeLimit, auditPublished);
        Assert.Equal(LitterCount - FreeLimit, auditFailed);
    }

    // EF Core сам керує життєвим циклом з'єднання (відкриває/закриває разом з DbContext).
    // Default Timeout у connection string встановлює PRAGMA busy_timeout, потрібний
    // для коректної роботи кількох конкурентних з'єднань до одного SQLite-файлу.
    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_dbPath};Default Timeout=30;")
            .Options;
        return new AppDbContext(options);
    }

    private LitterPublishService CreateService()
    {
        var ctx = CreateDbContext();
        return new LitterPublishService(
            new LitterRepository(ctx),
            new BreederBenefitRepository(ctx),
            new AuditLogRepository(ctx),
            new UnitOfWork(ctx),
            new NoOpNotificationService()
        );
    }

    private sealed class NoOpNotificationService : INotificationService
    {
        public Task NotifyLitterPublishedAsync(Guid litterId, Guid breederId, CancellationToken ct = default)
            => Task.CompletedTask;
    }
}
