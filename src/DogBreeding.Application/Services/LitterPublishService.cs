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

    // TODO: Потенційний race condition (lost update) при паралельних публікаціях
    // одного заводчика. Читання BreederBenefit.UsedCount і подальший SaveChanges
    // не захищені від конкурентного доступу: два одночасні запити можуть обидва
    // побачити один вільний слот і обидва його використати, тоді як реально
    // у базі буде збережено лише +1 замість +2 (друге збереження перезаписує перше).
    // У production варто додати RowVersion (concurrency token) на BreederBenefit
    // і обробляти DbUpdateConcurrencyException, або перейти на atomic SQL
    // UPDATE BreederBenefits SET UsedCount = UsedCount + 1 WHERE BreederId = @id
    // AND UsedCount < FreeLimit, перевіряючи кількість affected rows.
    public async Task PublishAsync(Guid litterId, Guid breederId, CancellationToken ct = default)
    {
        var litter = await _litterRepository.GetByIdAsync(litterId, ct)
                     ?? throw new NotFoundException(nameof(Litter), litterId);

        if (litter.BreederId != breederId)
            throw new ForbiddenException("You can only publish your own litters.");

        if (litter.Status != LitterStatus.Approved)
            throw new DomainException(
                $"Cannot publish litter with status '{litter.Status}'. Only 'Approved' litters can be published.");

        var benefit = await _benefitRepository.GetByBreederIdAsync(breederId, ct)
                      ?? throw new NotFoundException(nameof(BreederBenefit), breederId);

        if (benefit.HasFreeSlot())
        {
            benefit.UseFreeSlot();
            litter.Publish();
            _auditLogRepository.Add(new AuditLog(litter.Id, "Published for free"));

            await _unitOfWork.SaveChangesAsync(ct);

            await _notificationService.NotifyLitterPublishedAsync(litter.Id, breederId, ct);
        }
        else
        {
            _auditLogRepository.Add(new AuditLog(litter.Id, "Publish attempt failed - limits exceeded"));

            await _unitOfWork.SaveChangesAsync(ct);

            throw new DomainException("Free publish limit exceeded");
        }
    }
}