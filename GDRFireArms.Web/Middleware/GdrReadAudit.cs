using System.Security.Claims;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;

namespace GDRFireArms.Web.Middleware;
public sealed class GdrReadAudit(RequestDelegate next, ILogger<GdrReadAudit> logger)
{
    private static readonly HashSet<string> Controllers = new(StringComparer.OrdinalIgnoreCase)
    { "Customer", "CustomerProfile", "CustomerDocuments", "CustomerDocumentAttachments", "CustomerArchive", "GeneralHistory", "CompanyAttachments", "Documents", "AdministrativeDocuments", "Privacy" };
    public async Task InvokeAsync(HttpContext context, IServiceScopeFactory scopes)
    {
        var controller = context.Request.RouteValues["controller"]?.ToString() ?? "";
        var action = context.Request.RouteValues["action"]?.ToString() ?? "";
        var record = HttpMethods.IsGet(context.Request.Method) && context.User.Identity?.IsAuthenticated == true &&
            string.Equals(context.Request.RouteValues["area"]?.ToString(), "Admin", StringComparison.OrdinalIgnoreCase) && Controllers.Contains(controller);
        await next(context);
        if (!record || context.Response.StatusCode is < 200 or >= 300) return;
        try
        {
            Guid? target = null;
            foreach (var name in new[]{"id", "attachmentId", "documentId", "customerId", "batchId"})
            {
                var value = context.Request.RouteValues[name]?.ToString() ?? context.Request.Query[name].FirstOrDefault();
                if (Guid.TryParse(value, out var guid)) { target = guid; break; }
            }
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var actor = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var actorName = context.User.Identity?.Name ?? "Utente autenticato";
            db.Set<AdministrativeAuditEvent>().Add(new AdministrativeAuditEvent
            {
                ActorId = Guid.TryParse(actor, out var actorId) ? actorId : null,
                ActorName = actorName[..Math.Min(actorName.Length, 256)],
                Category = "Consultazioni",
                // Separate namespace: read events must not invalidate existing undo rules.
                EntityName = "Consultazione/" + controller,
                TargetId = target,
                Action = "Consultazione: " + action[..Math.Min(action.Length, 70)]
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex) { logger.LogError("Audit consultazione non salvato: {ErrorType}", ex.GetType().Name); }
    }
}
