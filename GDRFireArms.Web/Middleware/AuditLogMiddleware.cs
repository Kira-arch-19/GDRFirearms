using System.Security.Claims;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
namespace GDRFireArms.Web.Middleware;

public sealed class AuditLogMiddleware(RequestDelegate next, ILogger<AuditLogMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, ApplicationDbContext db,
        IDataProtectionProvider protection, IServiceScopeFactory scopes)
    {
        var user = context.User;
        var authenticated = user.Identity?.IsAuthenticated == true;
        Guid? actor = Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        var name = user.Identity?.Name ?? "Sistema";
        if (name.Length > 256) name = name[..256];
        db.AuditActorId = actor;
        db.AuditActorName = name;
        db.AuditProtector = protection.CreateProtector(AdministrativeAuditRecorder.ProtectionPurpose);
        var controller = context.Request.RouteValues["controller"]?.ToString() ?? "";
        var area = context.Request.RouteValues["area"]?.ToString();
        var action = context.Request.RouteValues["action"]?.ToString() ?? "";
        var isWrite = HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method) || HttpMethods.IsPatch(context.Request.Method) || HttpMethods.IsDelete(context.Request.Method);
        var record = authenticated && area == "Admin" && isWrite && controller.Length > 0;
        var failed = false;
        try { await next(context); }
        catch { failed = true; throw; }
        finally
        {
            if (record)
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var auditDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    auditDb.AuditLogs.Add(new AuditLog { UserId = actor, UserName = name, Controller = controller,
                        Action = action, HttpMethod = context.Request.Method, StatusCode = failed ? 500 : context.Response.StatusCode, CreatedAt = DateTime.UtcNow });
                    await auditDb.SaveChangesAsync();
                }
                catch (Exception ex) { logger.LogError("Audit richiesta non salvato: {ErrorType}", ex.GetType().Name); }
            }
        }
    }
}
