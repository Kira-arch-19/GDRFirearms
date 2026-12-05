using System.ComponentModel.DataAnnotations;

namespace GDRFireArms.Web.Models;

public class CustomerViewModel
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Nome")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Cognome")]
    public string LastName { get; set; } = string.Empty;

    [StringLength(30)]
    [Phone]
    [Display(Name = "Telefono")]
    public string? PhoneNumber { get; set; }
}
