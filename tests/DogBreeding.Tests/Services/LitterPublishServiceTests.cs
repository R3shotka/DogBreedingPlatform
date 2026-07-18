using DogBreeding.Application.Interfaces;
using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Application.Services;
using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Enums;
using DogBreeding.Domain.Exceptions;
using Moq;

namespace DogBreeding.Tests.Services;

public class LitterPublishServiceTests
{
    private readonly Mock<ILitterRepository> _litterRepository = new();
    private readonly Mock<IBreederBenefitRepository> _benefitRepository = new();
    private readonly Mock<IAuditLogRepository> _auditLogRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<INotificationService> _notificationService = new();

    private LitterPublishService CreateService() => new(
        _litterRepository.Object,
        _benefitRepository.Object,
        _auditLogRepository.Object,
        _unitOfWork.Object,
        _notificationService.Object);

    private void SetupTransactions()
    {
        _unitOfWork
            .Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _unitOfWork
            .Setup(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _unitOfWork
            .Setup(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task PublishAsync_LitterDoesNotExist_ThrowsNotFoundException()
    {
        var litterId = Guid.NewGuid();
        var breederId = Guid.NewGuid();
        _litterRepository
            .Setup(r => r.GetByIdAsync(litterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Litter?)null);

        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(() => service.PublishAsync(litterId, breederId));

        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _auditLogRepository.Verify(a => a.Add(It.IsAny<AuditLog>()), Times.Never);
        _notificationService.Verify(
            n => n.NotifyLitterPublishedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PublishAsync_BreederIsNotOwner_ThrowsForbiddenException()
    {
        var owner = Guid.NewGuid();
        var otherBreeder = Guid.NewGuid();
        var litter = new Litter(owner, LitterStatus.Approved);
        _litterRepository
            .Setup(r => r.GetByIdAsync(litter.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);

        var service = CreateService();

        await Assert.ThrowsAsync<ForbiddenException>(() => service.PublishAsync(litter.Id, otherBreeder));

        _benefitRepository.Verify(
            b => b.TryUseFreeSlotAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _auditLogRepository.Verify(a => a.Add(It.IsAny<AuditLog>()), Times.Never);
    }

    [Theory]
    [InlineData(LitterStatus.Draft)]
    [InlineData(LitterStatus.Submitted)]
    [InlineData(LitterStatus.Published)]
    public async Task PublishAsync_LitterStatusIsNotApproved_ThrowsDomainException(LitterStatus status)
    {
        var breederId = Guid.NewGuid();
        var litter = new Litter(breederId, status);
        _litterRepository
            .Setup(r => r.GetByIdAsync(litter.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);

        var service = CreateService();

        await Assert.ThrowsAsync<DomainException>(() => service.PublishAsync(litter.Id, breederId));

        Assert.Equal(status, litter.Status);
        _auditLogRepository.Verify(a => a.Add(It.IsAny<AuditLog>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _notificationService.Verify(
            n => n.NotifyLitterPublishedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PublishAsync_BreederBenefitNotFound_ThrowsNotFoundException()
    {
        var breederId = Guid.NewGuid();
        var litter = new Litter(breederId, LitterStatus.Approved);
        _litterRepository
            .Setup(r => r.GetByIdAsync(litter.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);
        _benefitRepository
            .Setup(b => b.TryUseFreeSlotAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _benefitRepository
            .Setup(b => b.ExistsAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        SetupTransactions();

        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(() => service.PublishAsync(litter.Id, breederId));

        Assert.Equal(LitterStatus.Approved, litter.Status);
        _auditLogRepository.Verify(a => a.Add(It.IsAny<AuditLog>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_FreeSlotAvailable_PublishesLitter()
    {
        var breederId = Guid.NewGuid();
        var litter = new Litter(breederId, LitterStatus.Approved);
        _litterRepository
            .Setup(r => r.GetByIdAsync(litter.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);
        _benefitRepository
            .Setup(b => b.TryUseFreeSlotAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        SetupTransactions();

        var service = CreateService();
        await service.PublishAsync(litter.Id, breederId);

        Assert.Equal(LitterStatus.Published, litter.Status);
    }

    [Fact]
    public async Task PublishAsync_FreeSlotAvailable_WritesAuditLogAndSavesOnceAndSendsNotification()
    {
        var breederId = Guid.NewGuid();
        var litter = new Litter(breederId, LitterStatus.Approved);
        _litterRepository
            .Setup(r => r.GetByIdAsync(litter.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);
        _benefitRepository
            .Setup(b => b.TryUseFreeSlotAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        SetupTransactions();

        AuditLog? capturedLog = null;
        _auditLogRepository
            .Setup(a => a.Add(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(log => capturedLog = log);

        var service = CreateService();
        await service.PublishAsync(litter.Id, breederId);

        Assert.NotNull(capturedLog);
        Assert.Equal("Published for free", capturedLog!.Action);
        Assert.Equal(litter.Id, capturedLog.EntityId);

        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _notificationService.Verify(
            n => n.NotifyLitterPublishedAsync(litter.Id, breederId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task PublishAsync_FreeLimitExceeded_DoesNotChangeStatusButLogsFailedAttempt()
    {
        var breederId = Guid.NewGuid();
        var litter = new Litter(breederId, LitterStatus.Approved);
        _litterRepository
            .Setup(r => r.GetByIdAsync(litter.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);
        _benefitRepository
            .Setup(b => b.TryUseFreeSlotAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _benefitRepository
            .Setup(b => b.ExistsAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        SetupTransactions();

        AuditLog? capturedLog = null;
        _auditLogRepository
            .Setup(a => a.Add(It.IsAny<AuditLog>()))
            .Callback<AuditLog>(log => capturedLog = log);

        var service = CreateService();

        await Assert.ThrowsAsync<DomainException>(() => service.PublishAsync(litter.Id, breederId));

        Assert.Equal(LitterStatus.Approved, litter.Status);

        Assert.NotNull(capturedLog);
        Assert.Equal("Publish attempt failed - limits exceeded", capturedLog!.Action);
        Assert.Equal(litter.Id, capturedLog.EntityId);

        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _notificationService.Verify(
            n => n.NotifyLitterPublishedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PublishAsync_NotificationIsSentAfterCommit()
    {
        var breederId = Guid.NewGuid();
        var litter = new Litter(breederId, LitterStatus.Approved);
        _litterRepository
            .Setup(r => r.GetByIdAsync(litter.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(litter);
        _benefitRepository
            .Setup(b => b.TryUseFreeSlotAsync(breederId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var callOrder = new List<string>();
        _unitOfWork
            .Setup(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _unitOfWork
            .Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("SaveChanges"))
            .ReturnsAsync(1);
        _unitOfWork
            .Setup(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("Commit"))
            .Returns(Task.CompletedTask);
        _unitOfWork
            .Setup(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _notificationService
            .Setup(n => n.NotifyLitterPublishedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("Notify"))
            .Returns(Task.CompletedTask);

        var service = CreateService();
        await service.PublishAsync(litter.Id, breederId);

        Assert.Equal(new[] { "SaveChanges", "Commit", "Notify" }, callOrder);
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
