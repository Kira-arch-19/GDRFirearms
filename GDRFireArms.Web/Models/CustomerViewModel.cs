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

    [StringLength(150)]
    [Display(Name = "Nato a")]
    public string? BirthPlace { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Data di nascita")]
    public DateOnly? BirthDate { get; set; }

    [StringLength(150)]
    [Display(Name = "Residente in")]
    public string? ResidenceCity { get; set; }

    [StringLength(250)]
    [Display(Name = "Via e numero civico")]
    public string? Address { get; set; }

    [Phone]
    [StringLength(30)]
    [Display(Name = "Telefono")]
    public string? PhoneNumber { get; set; }
}
