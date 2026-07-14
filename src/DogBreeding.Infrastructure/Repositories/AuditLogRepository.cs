using DogBreeding.Application.Interfaces.Repositories;
using DogBreeding.Domain.Entities;
using DogBreeding.Infrastructure.Persistence;

namespace DogBreeding.Infrastructure.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _context;

    public AuditLogRepository(AppDbContext context)
    {
        _context = context;
    }

    public void Add(AuditLog auditLog)
    {
        _context.AuditLogs.Add(auditLog);
    }
}