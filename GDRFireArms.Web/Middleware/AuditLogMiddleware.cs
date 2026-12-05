using System.Security.Claims;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;

namespace GDRFireArms.Web.Middleware;

public class AuditLogMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLogMiddleware> _logger;

    public AuditLogMiddleware(
        RequestDelegate next,
        ILogger<AuditLogMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ApplicationDbContext db)
    {
        await _next(context);

        if (context.User.Identity?.IsAuthenticated != true)
            return;

        var controller = context.Request.RouteValues["controller"]
            ?.ToString();

        var area = context.Request.RouteValues["area"]
            ?.ToString();

        if (area != "Admin" || controller != "Users")
            return;

        if (!HttpMethods.IsPost(context.Request.Method))
            return;

        var action = context.Request.RouteValues["action"]
            ?.ToString();

        var userIdValue = context.User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        Guid? userId = Guid.TryParse(
            userIdValue, out var parsedId)
                ? parsedId
                : null;

        var log = new AuditLog
        {
            UserId = userId,
            UserName = context.User.Identity.Name ?? "Unknown",
            Controller = controller,
            Action = action ?? "Unknown",
            HttpMethod = context.Request.Method,
            StatusCode = context.Response.StatusCode,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            db.AuditLogs.Add(log);
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex, "Registrazione audit non riuscita.");
        }
    }
}
