using GDRFireArms.Domain.Common;
using GDRFireArms.Domain.Exceptions;

namespace GDRFireArms.Domain.Entities;

public class AdministrativeDocument : BaseEntity
{
    public Guid CustomerId { get; private set; }

    public string Title { get; private set; }

    public string IssuePlace { get; private set; }

    public DateTime IssuedAt { get; private set; }

    private AdministrativeDocument()
    {
        Title = string.Empty;
        IssuePlace = string.Empty;
    }

    public AdministrativeDocument(
        Guid customerId,
        string title)
    {
        if (customerId == Guid.Empty)
            throw new DomainException(
                "Il cliente è obbligatorio.");

        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException(
                "Il titolo è obbligatorio.");

        CustomerId = customerId;
        Title = title.Trim();
        IssuePlace = "Brissago Valtravaglia";
        IssuedAt = DateTime.UtcNow;
    }
}