namespace GDRFireArms.Web.Middleware;
public sealed class GdrSecurityHeaders(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.TryAdd("X-Content-Type-Options", "nosniff");
            headers.TryAdd("X-Frame-Options", "SAMEORIGIN");
            headers.TryAdd("Referrer-Policy", "no-referrer");
            if (path.StartsWithSegments("/Admin", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWithSegments("/Account", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWithSegments("/AccountSecurity", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWithSegments("/TwoFactor", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWithSegments("/MfaDevice", StringComparison.OrdinalIgnoreCase))
            {
                headers["Cache-Control"] = "no-store, private";
                headers["Pragma"] = "no-cache";
            }
            return Task.CompletedTask;
        });
        await next(context);
    }
}