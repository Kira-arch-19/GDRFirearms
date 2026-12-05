using GDRFireArms.Domain.Entities;

namespace GDRFireArms.Web.Models;

public record CustomerDetailsViewModel(
    Customer Customer,
    IReadOnlyList<CustomerActivity> Activities)
{
    public IReadOnlyList<CustomerOperation> Operations
        { get; init; } = [];
}
