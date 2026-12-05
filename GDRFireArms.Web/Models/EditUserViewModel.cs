using System.ComponentModel.DataAnnotations;

namespace GDRFireArms.Web.Models;

public class EditUserViewModel
{
    public Guid Id { get; set; }

    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = "";

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = "";
}
