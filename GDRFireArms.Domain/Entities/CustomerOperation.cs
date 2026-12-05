using GDRFireArms.Domain.Common;

namespace GDRFireArms.Domain.Entities;

public class CustomerOperation : BaseEntity
{
    public Guid CustomerId { get; set; }

    public string Category { get; set; } = "";

    public string Reference { get; set; } = "";

    public DateOnly OperationDate { get; set; }

    public Guid? RecordedByUserId { get; set; }
}

