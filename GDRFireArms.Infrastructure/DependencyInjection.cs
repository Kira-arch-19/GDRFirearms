using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using GDRFireArms.Application.Interfaces;
using GDRFireArms.Infrastructure.Persistence.Repositories;
namespace GDRFireArms.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string non configurata.");

        services.AddDbContext<ApplicationDbContext>(
            options =>
                options.UseNpgsql(connectionString));

        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(
            options =>
            {
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;

                options.User.RequireUniqueEmail = true;

                options.Lockout.DefaultLockoutTimeSpan =
                    TimeSpan.FromMinutes(15);

                options.Lockout.MaxFailedAccessAttempts = 5;

                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";

            options.AccessDeniedPath = "/Account/AccessDenied";

            options.Cookie.Name = "GDRFireArms.Auth";

            options.Cookie.HttpOnly = true;

            options.Cookie.SecurePolicy =
                CookieSecurePolicy.Always;

            options.Cookie.SameSite = SameSiteMode.Lax;

            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);

            options.SlidingExpiration = true;
        });

     services.AddScoped<ICustomerRepository, CustomerRepository>();
services.AddScoped<IUnitOfWork, UnitOfWork>();

services.AddSingleton<IDateTimeService, GDRFireArms.Infrastructure.Services.DateTimeService>();
        services.AddScoped<GDRFireArms.Infrastructure.Storage.FileValidationService>();
        services.AddScoped<IPdfService, GDRFireArms.Infrastructure.Pdf.PdfService>();
        services.AddOptions<GDRFireArms.Infrastructure.Storage.StorageOptions>()
    .BindConfiguration("Storage")
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.RootPath)
                   && Path.IsPathFullyQualified(options.RootPath),
        "Il percorso dello storage deve essere assoluto.")
    .ValidateOnStart();

        services.AddScoped<IAntivirusService, GDRFireArms.Infrastructure.Security.ClamAvService>();
        services.AddScoped<IFileStorageService, GDRFireArms.Infrastructure.Storage.FileStorageService>();
        return services;
}
}





