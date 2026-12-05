using System.ComponentModel.DataAnnotations;
using GDRFireArms.Domain.Enums;

namespace GDRFireArms.Web.Models;

public class CustomerDocumentViewModel
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    [Required]
    public DocumentType Type { get; set; }

    [Required]
    [StringLength(100)]
    public string DocumentNumber { get; set; } = "";

    [Required]
    [StringLength(200)]
    public string IssuedBy { get; set; } = "";

    [DataType(DataType.Date)]
    public DateOnly IssueDate { get; set; }
        = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    public DateOnly? ExpirationDate { get; set; }
}

