using System.ComponentModel.DataAnnotations;

namespace GDRFireArms.Web.Models;

public class ResetPasswordViewModel
{
    public Guid Id { get; set; }

    [Required]
    [MinLength(12)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = "";
}
