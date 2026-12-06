namespace GDRFireArms.Domain.Entities;

public sealed class CustomerOperationRevision
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OperationId { get; set; }
    public int Version { get; set; }
    public string Action { get; set; } = "";
    public string Reason { get; set; } = "";
    public string? Correction { get; set; }
    public Guid ActorId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
