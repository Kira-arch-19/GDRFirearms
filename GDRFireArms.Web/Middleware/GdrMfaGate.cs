using GDRFireArms.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace GDRFireArms.Web.Middleware;

public sealed class GdrMfaGate(RequestDelegate next, IConfiguration configuration, IWebHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            !(context.User.IsInRole("Admin") || context.User.IsInRole("Employee")))
        {
            await next(context);
            return;
        }
        var controller = context.Request.RouteValues["controller"]?.ToString();
        var action = context.Request.RouteValues["action"]?.ToString();
        var area = context.Request.RouteValues["area"]?.ToString();
        bool Is(string? a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        var logout = (Is(controller, "Account") || Is(controller, "Session")) && Is(action, "Logout");
        if (logout) { await next(context); return; }

        var account = await users.GetUserAsync(context.User);
        if (account is null || !account.IsActive)
        {
            await signIn.SignOutAsync();
            Redirect("/Account/Login");
            return;
        }
        var enabled = await users.GetTwoFactorEnabledAsync(account);
        if (enabled && !context.User.HasClaim("amr", "mfa"))
        {
            await signIn.SignOutAsync();
            await signIn.ForgetTwoFactorClientAsync();
            Redirect("/Account/Login");
            return;
        }
        var required = configuration.GetValue<bool?>("Security:RequireAdminMfa") ?? !environment.IsDevelopment();
        var setup = string.IsNullOrEmpty(area) && Is(controller, "AccountSecurity") &&
            (Is(action, "Index") || Is(action, "Start") || Is(action, "Enable"));
        if (required && context.User.IsInRole("Admin") && !enabled && !setup)
        {
            Redirect("/AccountSecurity/Index");
            return;
        }
        await next(context);

        void Redirect(string path)
        {
            context.Response.Headers["Cache-Control"] = "no-store";
            if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
                context.Response.Redirect(context.Request.PathBase.Add(new PathString(path)).ToString());
            else context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }
    }
}