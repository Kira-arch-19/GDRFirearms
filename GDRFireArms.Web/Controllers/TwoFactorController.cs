using GDRFireArms.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GDRFireArms.Web.Controllers;

[AllowAnonymous, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TwoFactorController(SignInManager<ApplicationUser> signIn,
    UserManager<ApplicationUser> users, ILogger<TwoFactorController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? returnUrl = null, bool recovery = false)
    {
        if (await PendingUser() is null) return RedirectToAction("Login", "Account");
        return Form(returnUrl, recovery);
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("gdr-auth")]
    public async Task<IActionResult> Verify(string? code, string? returnUrl, bool recovery = false)
    {
        var account = await PendingUser();
        if (account is null) return RedirectToAction("Login", "Account");
        if (string.IsNullOrWhiteSpace(code) || code.Length > 64)
            return Form(returnUrl, recovery, "Inserisci un codice valido.");
        var normalized = code.Trim().Replace(" ", "");
        Microsoft.AspNetCore.Identity.SignInResult result;
        if (recovery)
        {
            result = await signIn.TwoFactorRecoveryCodeSignInAsync(normalized);
            // The recovery-code API does not increment the failed-attempt counter itself.
            if (!result.Succeeded)
            {
                var failure = await users.AccessFailedAsync(account);
                if (!failure.Succeeded || await users.IsLockedOutAsync(account))
                {
                    await signIn.SignOutAsync();
                    return RedirectToAction("Login", "Account");
                }
            }
        }
        else
        {
            normalized = normalized.Replace("-", "");
            if (normalized.Length != 6 || !normalized.All(char.IsAsciiDigit))
                return Form(returnUrl, false, "Inserisci le sei cifre del codice.");
            result = await signIn.TwoFactorAuthenticatorSignInAsync(normalized, false, false);
        }
        if (result.Succeeded)
        {
            logger.LogInformation("Accesso MFA riuscito per account {AccountId}; recupero={Recovery}", account.Id, recovery);
            if (recovery)
            {
                // Issue a short-lived reauthentication proof only after a successful recovery login.
                await signIn.SignInWithClaimsAsync(account, false, new System.Security.Claims.Claim[]
                {
                    new("amr", "mfa"),
                    new("gdr:mfa-recovery-at", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture))
                });
                return RedirectToAction("Index", "MfaDevice", new { area = "" });
            }
            if (Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl!);
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }
        logger.LogWarning("Verifica MFA fallita per account {AccountId}", account.Id);
        if (result.IsLockedOut || result.IsNotAllowed)
        {
            await signIn.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }
        return Form(returnUrl, recovery, "Codice non valido o scaduto.");
    }

    private async Task<ApplicationUser?> PendingUser()
    {
        // A missing challenge must not sign out an unrelated authenticated session.
        if (User.Identity?.IsAuthenticated == true) return null;
        var account = await signIn.GetTwoFactorAuthenticationUserAsync();
        if (account is null) return null;
        if (!account.IsActive || !await users.GetTwoFactorEnabledAsync(account) ||
            await users.IsLockedOutAsync(account))
        {
            await signIn.SignOutAsync();
            return null;
        }
        return account;
    }

    private IActionResult Form(string? returnUrl, bool recovery, string? error = null)
    {
        ViewBag.ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        ViewBag.Recovery = recovery;
        ViewBag.Error = error;
        return View("Index");
    }
}
