using Microsoft.AspNetCore.Identity;

namespace GDRFireArms.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;

    public bool IsArchived { get; set; }

    public string FullName => $"{FirstName} {LastName}";
}
