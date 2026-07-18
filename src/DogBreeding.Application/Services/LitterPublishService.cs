using DogBreeding.Application.Interfaces;
using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Domain.Entities;
using DogBreeding.Domain.Enums;
using DogBreeding.Domain.Exceptions;

namespace DogBreeding.Application.Services;

public class LitterPublishService : ILitterPublishService
{
    private readonly ILitterRepository _litterRepository;
    private readonly IBreederBenefitRepository _benefitRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;

    public LitterPublishService(
        ILitterRepository litterRepository,
        IBreederBenefitRepository benefitRepository,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        INotificationService notificationService)
    {
        _litterRepository = litterRepository;
        _benefitRepository = benefitRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    
    public async Task PublishAsync(Guid litterId, Guid breederId, CancellationToken ct = default)
    {
        var litter = await _litterRepository.GetByIdAsync(litterId, ct)
                     ?? throw new NotFoundException(nameof(Litter), litterId);

        if (litter.BreederId != breederId)
            throw new ForbiddenException("You can only publish your own litters.");

        if (litter.Status != LitterStatus.Approved)
            throw new DomainException(
                $"Cannot publish litter with status '{litter.Status}'. Only 'Approved' litters can be published.");

        // Атомарний UPDATE + явна транзакція захищають від lost update при паралельних запитах.
        bool committed = false;
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var slotReserved = await _benefitRepository.TryUseFreeSlotAsync(breederId, ct);

            if (slotReserved)
            {
                litter.Publish();
                _auditLogRepository.Add(new AuditLog(litter.Id, "Published for free"));

                await _unitOfWork.SaveChangesAsync(ct);
                await _unitOfWork.CommitTransactionAsync(ct);
                committed = true;

                await _notificationService.NotifyLitterPublishedAsync(litter.Id, breederId, ct);
            }
            else
            {
                var benefitExists = await _benefitRepository.ExistsAsync(breederId, ct);

                if (!benefitExists)
                {
                    await _unitOfWork.RollbackTransactionAsync(ct);
                    committed = true; // позначаємо як "закрита", щоб finally не rollback-ав повторно
                    throw new NotFoundException(nameof(BreederBenefit), breederId);
                }

                _auditLogRepository.Add(new AuditLog(litter.Id, "Publish attempt failed - limits exceeded"));

                await _unitOfWork.SaveChangesAsync(ct);
                await _unitOfWork.CommitTransactionAsync(ct);
                committed = true;

                throw new DomainException("Free publish limit exceeded");
            }
        }
        finally
        {
            if (!committed)
                await _unitOfWork.RollbackTransactionAsync(ct);
        }
    }
}