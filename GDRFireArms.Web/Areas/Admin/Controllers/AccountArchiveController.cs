using GDRFireArms.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountArchiveController(UserManager<ApplicationUser> users) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Archive(Guid id) => Change(id, true);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Restore(Guid id) => Change(id, false);

    private async Task<IActionResult> Change(Guid id, bool archive)
    {
        var account = await users.FindByIdAsync(id.ToString());
        if (account is null) return NotFound();
        if (users.GetUserId(User) == account.Id.ToString() || await users.IsInRoleAsync(account, "Admin"))
            return Forbid();
        if (account.IsArchived == archive)
            return RedirectToAction("Index", "Users", new { archived = !archive });

        // Restoring an account never enables it automatically.
        account.IsArchived = archive;
        account.IsActive = false;
        account.LockoutEnabled = true;
        account.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
        account.SecurityStamp = Guid.NewGuid().ToString("N");
        var result = await users.UpdateAsync(account);
        if (!result.Succeeded)
            TempData["Error"] = "Salvataggio non riuscito. Ricaricare la pagina e riprovare.";
        else
            TempData["Success"] = archive ? "Utente archiviato. Accesso disabilitato." : "Utente recuperato, ancora disattivato.";
        return RedirectToAction("Index", "Users", new { archived = !archive });
    }
}
