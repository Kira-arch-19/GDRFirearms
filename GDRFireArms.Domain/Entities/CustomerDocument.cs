using GDRFireArms.Domain.Common;
using GDRFireArms.Domain.Enums;

namespace GDRFireArms.Domain.Entities;

public class CustomerDocument : BaseEntity
{
    public Guid CustomerId { get; set; }

    public DocumentType Type { get; set; }

    public string DocumentNumber { get; set; } = "";

    public string IssuedBy { get; set; } = "";

    public DateOnly IssueDate { get; set; }

    public DateOnly? ExpirationDate { get; set; }

    public Customer Customer { get; set; } = null!;
}
