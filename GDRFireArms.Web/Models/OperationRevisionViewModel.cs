using System.ComponentModel.DataAnnotations;
namespace GDRFireArms.Web.Models;
public sealed class OperationRevisionViewModel
{
    public Guid OperationId { get; set; }
    public int ExpectedVersion { get; set; }
    [Required] public string Action { get; set; } = "Annullamento";
    [Required, StringLength(500)] public string Reason { get; set; } = "";
    [StringLength(2000)] public string? Correction { get; set; }
}
