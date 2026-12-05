using GDRFireArms.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GDRFireArms.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<CustomerService>();

        return services;
    }
}