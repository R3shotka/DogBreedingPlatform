namespace DogBreeding.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; private set; }
    public Guid EntityId { get; private set; }
    public string Action { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private AuditLog() { } // для EF Core

    public AuditLog(Guid entityId, string action)
    {
        Id = Guid.NewGuid();
        EntityId = entityId;
        Action = action;
        CreatedAt = DateTime.UtcNow;
    }
}