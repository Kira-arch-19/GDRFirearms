using System.ComponentModel.DataAnnotations;
using GDRFireArms.Domain.Enums;
namespace GDRFireArms.Web.Models;
public sealed class CustomerEnrollmentViewModel : CustomerViewModel
{
    public List<EnrollmentDocumentRow> Documents { get; set; } = [];
}
public sealed class EnrollmentDocumentRow
{
    [Required] public DocumentType? Type { get; set; }
    [Required, StringLength(100)] public string DocumentNumber { get; set; } = "";
    [Required, StringLength(200)] public string IssuedBy { get; set; } = "";
    [Required] public DateOnly? IssueDate { get; set; }
    public DateOnly? ExpirationDate { get; set; }
    public List<IFormFile> Files { get; set; } = [];
}
