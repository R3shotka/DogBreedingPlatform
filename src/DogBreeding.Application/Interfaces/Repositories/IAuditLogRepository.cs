using DogBreeding.Domain.Entities;

namespace DogBreeding.Application.Interfaces.Repositories;

public interface IAuditLogRepository
{
    void Add(AuditLog auditLog);
}