using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Controllers;

[Authorize(Roles = "Admin,Employee"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountSecurityController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, ApplicationDbContext db,
    ILogger<AccountSecurityController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var account = await Current();
        if (account is null) return Forbid();
        return await Status(account);
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("gdr-auth")]
    public async Task<IActionResult> Start(string? password)
    {
        var account = await Current();
        if (account is null) return Forbid();
        if (await users.GetTwoFactorEnabledAsync(account)) return RedirectToAction(nameof(Index));
        if (!await VerifyPassword(account, password)) return await Status(account, "Verifica non riuscita.");
        // Rotate only before activation, and only after password reauthentication.
        var reset = await users.ResetAuthenticatorKeyAsync(account);
        if (!reset.Succeeded) return await Status(account, "Preparazione non riuscita. Riprova.");
        var key = await users.GetAuthenticatorKeyAsync(account);
        if (string.IsNullOrWhiteSpace(key)) return await Status(account, "Chiave non disponibile.");
        // ResetAuthenticatorKey changes the security stamp; refresh the current login.
        await signIn.RefreshSignInAsync(account);
        return Setup(account, key);
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("gdr-auth")]
    public async Task<IActionResult> Enable(string? password, string? code)
    {
        var account = await Current();
        if (account is null) return Forbid();
        if (await users.GetTwoFactorEnabledAsync(account)) return RedirectToAction(nameof(Index));
        if (!await VerifyPassword(account, password)) return await Status(account, "Verifica non riuscita.");
        var key = await users.GetAuthenticatorKeyAsync(account);
        if (string.IsNullOrWhiteSpace(key)) return await Status(account, "Avvia prima la configurazione.");
        var normalized = (code ?? "").Trim().Replace(" ", "").Replace("-", "");
        if (normalized.Length != 6 || !normalized.All(char.IsAsciiDigit) ||
            !await users.VerifyTwoFactorTokenAsync(account, users.Options.Tokens.AuthenticatorTokenProvider, normalized))
        {
            var failed = await users.AccessFailedAsync(account);
            if (!failed.Succeeded || await users.IsLockedOutAsync(account))
            {
                await signIn.SignOutAsync();
                return RedirectToAction("Login", "Account");
            }
            return Setup(account, key, "Codice non valido. Verifica l'orario del telefono e riprova.");
        }

        // The user store and audit recorder share this scoped EF context.
        await using var tx = await db.Database.BeginTransactionAsync();
        var recoveryCodes = (await users.GenerateNewTwoFactorRecoveryCodesAsync(account, 10))?.ToArray();
        if (recoveryCodes is null || recoveryCodes.Length != 10)
        {
            await tx.RollbackAsync();
            return Setup(account, key, "Generazione codici non riuscita. Riprova.");
        }
        var enabled = await users.SetTwoFactorEnabledAsync(account, true);
        if (!enabled.Succeeded || !(await users.ResetAccessFailedCountAsync(account)).Succeeded)
        {
            await tx.RollbackAsync();
            return Setup(account, key, "Attivazione non riuscita. Riprova.");
        }
        await tx.CommitAsync();
        logger.LogInformation("MFA attivata per account {AccountId}", account.Id);
        await signIn.ForgetTwoFactorClientAsync();
        await signIn.SignOutAsync();
        return View("RecoveryCodes", recoveryCodes);
    }

    private async Task<ApplicationUser?> Current()
    {
        var account = await users.GetUserAsync(User);
        return account is not null && account.IsActive && !await users.IsLockedOutAsync(account) ? account : null;
    }

    private async Task<bool> VerifyPassword(ApplicationUser account, string? password)
    {
        if (!string.IsNullOrEmpty(password) && password.Length <= 1024 && await users.CheckPasswordAsync(account, password))
            return true;
        var failed = await users.AccessFailedAsync(account);
        if (!failed.Succeeded || await users.IsLockedOutAsync(account)) await signIn.SignOutAsync();
        return false;
    }

    private async Task<IActionResult> Status(ApplicationUser account, string? error = null)
    {
        var enabled = await users.GetTwoFactorEnabledAsync(account);
        ViewBag.Enabled = enabled;
        ViewBag.CodesLeft = enabled ? await users.CountRecoveryCodesAsync(account) : 0;
        ViewBag.Error = error;
        return View("Index");
    }

    private IActionResult Setup(ApplicationUser account, string key, string? error = null)
    {
        ViewBag.Email = account.Email ?? account.UserName;
        ViewBag.Key = key;
        ViewBag.Error = error;
        return View("Setup");
    }
}