using System.Security.Claims;
using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Maintenance;

public static class GdrReleaseChecks
{
    private static readonly HashSet<string> AdminOnly = new(StringComparer.OrdinalIgnoreCase)
    {
        "CustomerArchive", "CustomerDocuments", "CustomerDocumentAttachments", "GeneralHistory", "AuditLogs", "Users", "AccountArchive", "OperationRevisions", "CompanyAttachments", "Privacy" };
    public static async Task<int> CheckAuthorizationAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        ClaimsPrincipal Principal(string role) => new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "synthetic-test"), new Claim(ClaimTypes.Role, role) }, "release-test"));
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        int count = 0, errors = 0;
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var endpoint in ((IEndpointRouteBuilder)app).DataSources.SelectMany(s => s.Endpoints))
        {
            var action = endpoint.Metadata.GetMetadata<ControllerActionDescriptor>();
            if (action is null || !action.RouteValues.TryGetValue("area", out var area) || !string.Equals(area, "Admin", StringComparison.OrdinalIgnoreCase)) continue;
            count++; found.Add(action.ControllerName);
            var name = action.ControllerName + "/" + action.ActionName;
            var policy = await AuthorizationPolicy.CombineAsync(provider, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>());
            bool good = policy is not null && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null;
            if (good)
            {
                good = !(await auth.AuthorizeAsync(anonymous, null, policy!)).Succeeded
                    && !(await auth.AuthorizeAsync(Principal("UnknownRole"), null, policy!)).Succeeded;
                if (action.ControllerName == "Privacy")
                    good &= (await auth.AuthorizeAsync(Principal("Admin"), null, policy!)).Succeeded;
                if (AdminOnly.Contains(action.ControllerName))
                    good &= !(await auth.AuthorizeAsync(Principal("Employee"), null, policy!)).Succeeded;
            }
            if (!good) { errors++; Console.WriteLine("FAIL " + name); }
            else Console.WriteLine("OK " + name);
        }
        foreach (var required in new[] {"Dashboard", "CustomerArchive", "CustomerDocuments", "GeneralHistory", "AuditLogs", "Users", "Privacy" })
            if (!found.Contains(required)) { errors++; Console.WriteLine("FAIL: controller non trovato: " + required); }
        Console.WriteLine($"Endpoint amministrativi: {count}; anomalie: {errors}. Controllo policy, non simulazione di login o IDOR.");
        return count > 0 && errors == 0 ? 0 : 1;
    }

    public static async Task<int> DatabaseAsync(IServiceProvider services, bool bootstrap)
    {
        try
        {
            await using var scope = services.CreateAsyncScope();
            if (bootstrap)
            {
                var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
                if (string.IsNullOrWhiteSpace(config["Admin:Email"]) || string.IsNullOrWhiteSpace(config["Admin:Password"]))
                    throw new InvalidOperationException("Credenziali bootstrap mancanti.");
                await IdentitySeeder.SeedAsync(services);
                Console.WriteLine("Bootstrap Identity concluso. Rimuovere i segreti bootstrap.");
            }
            else
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await db.Database.MigrateAsync();
                Console.WriteLine("Migrazioni completate.");
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("Manutenzione DB fallita: " + ex.GetType().Name); return 1; }
    }
}
