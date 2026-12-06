using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;

namespace GDRFireArms.Web.Security;

public static class GdrMfaConfiguration
{
    public static IServiceCollection AddGdrMfa(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("gdr-auth", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 12,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        });

        services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = true;
        });
        services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.TwoFactorUserIdScheme, options =>
        {
            options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
            options.SlidingExpiration = false;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });
        services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.TwoFactorRememberMeScheme, options =>
        {
            // Never accept a remembered-device cookie, including a previously issued one.
            options.Events.OnValidatePrincipal = context =>
            {
                context.RejectPrincipal();
                return Task.CompletedTask;
            };
        });
        services.PostConfigure<SecurityStampValidatorOptions>(options =>
        {
            // Identity reconstructs the principal on security-stamp validation.
            // Preserve only the authentication-method claim from the validated cookie.
            var previous = options.OnRefreshingPrincipal;
            options.OnRefreshingPrincipal = async context =>
            {
                if (previous is not null) await previous(context);
                var method = context.CurrentPrincipal?.FindFirst("amr");
                if (method?.Value is ("mfa" or "pwd") &&
                    context.NewPrincipal?.Identity is ClaimsIdentity identity &&
                    !identity.HasClaim(c => c.Type == "amr"))
                    identity.AddClaim(new Claim("amr", method.Value));
                // Preserve the timestamp only from the already validated MFA session.
                if (method?.Value == "mfa" && context.NewPrincipal?.Identity is ClaimsIdentity newIdentity)
                {
                    var proof = context.CurrentPrincipal?.FindFirst("gdr:mfa-recovery-at");
                    if (proof is not null && !newIdentity.HasClaim(c => c.Type == proof.Type))
                        newIdentity.AddClaim(new Claim(proof.Type, proof.Value));
                }
            };
        });
        return services;
    }
}
