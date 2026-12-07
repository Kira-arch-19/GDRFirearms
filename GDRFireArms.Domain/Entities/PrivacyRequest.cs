namespace GDRFireArms.Domain.Entities;

public sealed class PrivacyRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = "";
    public DateOnly ReceivedOn { get; set; }
    public string Reference { get; set; } = "";
    public string Status { get; set; } = "Ricevuta";
    public DateOnly? ExtensionNotifiedOn { get; set; }
    public string? ExtensionReason { get; set; }
    public DateOnly? CompletedOn { get; set; }
    public string? Outcome { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public DateOnly Deadline => ReceivedOn.AddMonths(ExtensionNotifiedOn.HasValue ? 3 : 1);
}
