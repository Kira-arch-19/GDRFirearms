using System.ComponentModel.DataAnnotations;
using GDRFireArms.Domain.Entities;
namespace GDRFireArms.Web.Models;
public sealed class CustomerArchiveForm
{
    public Guid CustomerId { get; set; }
    [Required] public DateOnly? OperationDate { get; set; }
    public List<CustomerArchiveRow> Rows { get; set; } = [new()];
}
public sealed class CustomerArchiveRow
{
    [Required, StringLength(100)] public string Category { get; set; } = "";
    [Required, StringLength(100)] public string Product { get; set; } = "";
    [StringLength(100)] public string? ProductType { get; set; }
    [StringLength(100)] public string? Brand { get; set; }
    [StringLength(100)] public string? Model { get; set; }
    [StringLength(100)] public string? Caliber { get; set; }
    [StringLength(100)] public string? SerialNumber { get; set; }
    [Required] public string Quantity { get; set; } = "1";
    [Range(0,int.MaxValue)] public int? RoundCount { get; set; }
    public List<Guid> DocumentIds { get; set; } = [];
}
public sealed record CustomerArchiveDetails(Customer Customer, CustomerOperation Operation,
    CustomerOperationDetail? Detail, IReadOnlyList<ArchiveDocumentSnapshot> Documents);
public sealed record CustomerDocumentOverview(CustomerDocument Document, int AttachmentCount);
