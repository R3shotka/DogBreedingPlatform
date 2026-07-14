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

    public async Task PublishAsync(Guid litterId, Guid breederId)
    {
        var litter = await _litterRepository.GetByIdAsync(litterId)
            ?? throw new NotFoundException(nameof(Litter), litterId);

        if (litter.BreederId != breederId)
            throw new ForbiddenException("You can only publish your own litters.");

        if (litter.Status != LitterStatus.Approved)
            throw new DomainException(
                $"Cannot publish litter with status '{litter.Status}'. Only 'Approved' litters can be published.");

        var benefit = await _benefitRepository.GetByBreederIdAsync(breederId);

        // TODO: наразі відсутність BreederBenefit трактується як "немає безкоштовних слотів".
        // В майбутньому тут має підключитись платний флоу публікації (окремий use case),
        // якщо заводчик вичерпав або не має бонусної програми.
        if (benefit is not null && benefit.HasFreeSlot())
        {
            benefit.UseFreeSlot();
            litter.Publish();
            _auditLogRepository.Add(new AuditLog(litter.Id, "Published for free"));

            await _unitOfWork.SaveChangesAsync();

            await _notificationService.NotifyLitterPublishedAsync(litter.Id, breederId);
        }
        else
        {
            _auditLogRepository.Add(new AuditLog(litter.Id, "Publish attempt failed - limits exceeded"));

            await _unitOfWork.SaveChangesAsync();

            throw new DomainException("Free publish limit exceeded");
        }
    }
}