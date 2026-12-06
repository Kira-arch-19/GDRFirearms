using System.Security.Cryptography;
using System.Text.Json;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Controllers;

[Authorize(Roles = "Admin,Employee"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MfaDeviceController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, IUserStore<ApplicationUser> store,
    ApplicationDbContext db, IDataProtectionProvider protection,
    ILogger<MfaDeviceController> logger) : Controller
{
    private ITimeLimitedDataProtector Protector => protection.CreateProtector("GDRFirearms.MfaDevice.v1").ToTimeLimitedDataProtector();
    private sealed record Replacement(Guid AccountId, string SecurityStamp, string Key);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var account = await Current();
        if (account is null) return Forbid();
        return Form();
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("gdr-auth")]
    public async Task<IActionResult> Start(string? password, string? proof, bool useRecovery = false)
    {
        var account = await Current();
        if (account is null) return Forbid();
        if (!await CheckPassword(account, password)) return await Failure(account);

        // The freshly redeemed recovery code at login is sufficient for ten minutes.
        if (!RecentRecovery())
        {
            var value = (proof ?? "").Trim().Replace(" ", "");
            if (string.IsNullOrEmpty(value) || value.Length > 64) return await Failure(account);
            if (useRecovery)
            {
                var redeemed = await users.RedeemTwoFactorRecoveryCodeAsync(account, value);
                if (!redeemed.Succeeded) return await Failure(account);
            }
            else
            {
                value = value.Replace("-", "");
                if (!ValidCode(value) || !await users.VerifyTwoFactorTokenAsync(account,
                    users.Options.Tokens.AuthenticatorTokenProvider, value)) return await Failure(account);
            }
        }

        var key = users.GenerateNewAuthenticatorKey();
        var stamp = await users.GetSecurityStampAsync(account);
        var ticket = Protector.Protect(JsonSerializer.Serialize(new Replacement(account.Id, stamp, key)), TimeSpan.FromMinutes(10));
        // No change to the existing authenticator until the new code is confirmed.
        return Setup(account, key, ticket);
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("gdr-auth")]
    public async Task<IActionResult> Complete(string? password, string? code, string? ticket, CancellationToken ct)
    {
        var account = await Current();
        if (account is null) return Forbid();
        if (!await CheckPassword(account, password)) return await Failure(account);
        Replacement? pending;
        try
        {
            if (string.IsNullOrEmpty(ticket) || ticket.Length > 8192) return Form("Configurazione non valida. Riprova.");
            pending = JsonSerializer.Deserialize<Replacement>(Protector.Unprotect(ticket));
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or FormatException)
        {
            return Form("Configurazione scaduta o non valida. Riprova.");
        }
        if (pending is null || pending.AccountId != account.Id || pending.SecurityStamp != await users.GetSecurityStampAsync(account))
            return Form("Configurazione non piu valida. Riprova.");
        if (store is not IUserAuthenticatorKeyStore<ApplicationUser> keyStore)
            return Form("Archivio autenticazione non supportato.");
        var normalized = (code ?? "").Trim().Replace(" ", "").Replace("-", "");
        if (!ValidCode(normalized)) return await Failure(account, pending.Key, ticket);

        var accountId = account.Id;
        string[]? newCodes = null;
        var invalidCode = false;
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // This changes the tracked key, and the UserManager saves it in this transaction.
            // A failed code rolls back the key, stamp and all related writes.
            await keyStore.SetAuthenticatorKeyAsync(account, pending.Key, ct);
            if (!(await users.UpdateSecurityStampAsync(account)).Succeeded)
                throw new InvalidOperationException("MFA security stamp update failed.");
            if (!await users.VerifyTwoFactorTokenAsync(account, users.Options.Tokens.AuthenticatorTokenProvider, normalized))
            {
                invalidCode = true;
                await tx.RollbackAsync(ct);
            }
            else
            {
                newCodes = (await users.GenerateNewTwoFactorRecoveryCodesAsync(account, 10))?.ToArray();
                if (newCodes is null || newCodes.Length != 10 || !(await users.ResetAccessFailedCountAsync(account)).Succeeded)
                    throw new InvalidOperationException("MFA recovery code rotation failed.");
                // The original audit is never changed. No secrets or tokens are captured here.
                db.Set<AdministrativeAuditEvent>().Add(new AdministrativeAuditEvent
                {
                    ActorId = account.Id, ActorName = (account.UserName ?? "Utente")[..Math.Min((account.UserName ?? "Utente").Length, 256)],
                    Category = "Utenti e sicurezza", EntityName = "ApplicationUser", TargetId = account.Id,
                    Action = "Cambio dispositivo 2FA"
                });
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException or Npgsql.PostgresException)
        {
            db.ChangeTracker.Clear();
            logger.LogWarning("Cambio dispositivo MFA non completato per {AccountId}; tipo={ErrorType}", accountId, ex.GetType().Name);
            await signIn.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }
        if (invalidCode)
        {
            db.ChangeTracker.Clear();
            var restored = await users.FindByIdAsync(accountId.ToString());
            if (restored is null || !restored.IsActive || await users.IsLockedOutAsync(restored) ||
                pending.SecurityStamp != await users.GetSecurityStampAsync(restored))
            {
                await signIn.SignOutAsync();
                return RedirectToAction("Login", "Account");
            }
            return await Failure(restored, pending.Key, ticket);
        }
        logger.LogInformation("Cambio dispositivo MFA completato per {AccountId}", accountId);
        await signIn.ForgetTwoFactorClientAsync();
        await signIn.SignOutAsync();
        return View("RecoveryCodes", newCodes!);
    }

    private async Task<ApplicationUser?> Current()
    {
        if (!User.HasClaim("amr", "mfa")) return null;
        var account = await users.GetUserAsync(User);
        return account is not null && account.IsActive && !await users.IsLockedOutAsync(account) &&
            await users.GetTwoFactorEnabledAsync(account) ? account : null;
    }
    private bool RecentRecovery()
    {
        if (!User.HasClaim("amr", "mfa") || !long.TryParse(User.FindFirst("gdr:mfa-recovery-at")?.Value, out var time)) return false;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return time <= now && time >= now - 600;
    }
    private static bool ValidCode(string value) => value.Length == 6 && value.All(char.IsAsciiDigit);
    private async Task<bool> CheckPassword(ApplicationUser account, string? password) =>
        !string.IsNullOrEmpty(password) && password.Length <= 1024 && await users.CheckPasswordAsync(account, password);
    private async Task<IActionResult> Failure(ApplicationUser account, string? key = null, string? ticket = null)
    {
        var failed = await users.AccessFailedAsync(account);
        if (!failed.Succeeded || await users.IsLockedOutAsync(account))
        {
            await signIn.SignOutAsync();
            return RedirectToAction("Login", "Account");
        }
        return key is not null && ticket is not null ? Setup(account, key, ticket, "Verifica non riuscita. Riprova.") : Form("Verifica non riuscita. Riprova.");
    }
    private IActionResult Form(string? error = null)
    {
        ViewBag.RecentRecovery = RecentRecovery();
        ViewBag.Error = error;
        return View("Index");
    }
    private IActionResult Setup(ApplicationUser account, string key, string ticket, string? error = null)
    {
        ViewBag.Email = account.Email ?? account.UserName;
        ViewBag.Key = key;
        ViewBag.Ticket = ticket;
        ViewBag.Error = error;
        return View("Setup");
    }
}
