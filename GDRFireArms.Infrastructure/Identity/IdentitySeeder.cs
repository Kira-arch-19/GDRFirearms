using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GDRFireArms.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        string[] roles =
        [
            ApplicationRoles.Admin,
            ApplicationRoles.Employee
        ];

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole<Guid>(role));

                EnsureSuccess(result);
            }
        }

        var email = configuration["Admin:Email"];

        if (string.IsNullOrWhiteSpace(email))
            return;

        var admin = await userManager.FindByEmailAsync(email);

        if (admin is not null)
        {
            if (!await userManager.IsInRoleAsync(
                admin, ApplicationRoles.Admin))
            {
                throw new InvalidOperationException(
                    "L'email amministratore è già utilizzata.");
            }

            return;
        }

        var password = configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "Password amministratore non configurata.");

        admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = "Admin",
            LastName = "GDR",
            IsActive = true
        };

        EnsureSuccess(
            await userManager.CreateAsync(admin, password));

        EnsureSuccess(
            await userManager.AddToRoleAsync(
                admin, ApplicationRoles.Admin));
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ",
                    result.Errors.Select(e => e.Description)));
        }
    }
}