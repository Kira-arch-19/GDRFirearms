using System.ComponentModel.DataAnnotations;

namespace GDRFireArms.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Inserisci l'indirizzo email.")]
    [EmailAddress(ErrorMessage = "Email non valida.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Inserisci la password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}