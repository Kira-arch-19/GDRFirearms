namespace GDRFireArms.Domain.Entities;

public class CustomerActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CustomerId { get; set; }

    public string Action { get; set; } = "";

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
