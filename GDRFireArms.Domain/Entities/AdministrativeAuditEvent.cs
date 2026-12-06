namespace GDRFireArms.Domain.Entities;

public sealed class AdministrativeAuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ActorId { get; set; }
    public string ActorName { get; set; } = "Sistema";
    public string Category { get; set; } = "Sistema";
    public string EntityName { get; set; } = "";
    public Guid? TargetId { get; set; }
    public string Action { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? UndoKind { get; set; }
    public string? BeforeProtected { get; set; }
    public string? AfterProtected { get; set; }
    public Guid? RevertsId { get; set; }
}
