using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(
        UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(bool archived = false)
    {
        ViewBag.Archived = archived;
        var users = await _userManager.Users
            .Where(x => x.IsArchived == archived)
            .OrderBy(x => x.LastName)
            .ToListAsync();

        return View(users);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CreateUserViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateUserViewModel model)
    {
        if (model.Role != "Admin" &&
            model.Role != "Employee")
        {
            ModelState.AddModelError(
                nameof(model.Role), "Ruolo non valido.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = model.Email.Trim(),
            UserName = model.Email.Trim(),
            IsActive = true,
            LockoutEnabled = true
        };

        var result = await _userManager.CreateAsync(
            user, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user, model.Role);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            foreach (var error in roleResult.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        TempData["Success"] = "Utente creato correttamente.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id)
    {
        var user = await _userManager.FindByIdAsync(
            id.ToString());

        if (user is null || user.IsArchived)
            return NotFound();

        if (_userManager.GetUserId(User) == user.Id.ToString())
            return BadRequest("Non puoi disattivare il tuo account.");

        if (await _userManager.IsInRoleAsync(user, "Admin"))
            return BadRequest("Account amministratore protetto.");

        user.IsActive = !user.IsActive;
        user.LockoutEnabled = true;

        user.LockoutEnd = user.IsActive
            ? null
            : DateTimeOffset.UtcNow.AddYears(100);

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
            return BadRequest("Aggiornamento non riuscito.");

        await _userManager.UpdateSecurityStampAsync(user);

        TempData["Success"] = "Stato utente aggiornato.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null || user.IsArchived)
            return NotFound();

        if (await _userManager.IsInRoleAsync(user, "Admin") &&
            _userManager.GetUserId(User) != user.Id.ToString())
            return Forbid();

        return View(new EditUserViewModel
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByIdAsync(
            model.Id.ToString());

        if (user is null || user.IsArchived)
            return NotFound();

        if (await _userManager.IsInRoleAsync(user, "Admin") &&
            _userManager.GetUserId(User) != user.Id.ToString())
            return Forbid();

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        TempData["Success"] = "Utente aggiornato.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null || user.IsArchived)
            return NotFound();

        if (await _userManager.IsInRoleAsync(user, "Admin") &&
            _userManager.GetUserId(User) != user.Id.ToString())
            return Forbid();

        return View(new ResetPasswordViewModel
        {
            Id = user.Id
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByIdAsync(
            model.Id.ToString());

        if (user is null || user.IsArchived)
            return NotFound();

        if (await _userManager.IsInRoleAsync(user, "Admin") &&
            _userManager.GetUserId(User) != user.Id.ToString())
            return Forbid();

        var token = await _userManager
            .GeneratePasswordResetTokenAsync(user);

        var result = await _userManager.ResetPasswordAsync(
            user, token, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        TempData["Success"] = "Password aggiornata.";

        return RedirectToAction(nameof(Index));
    }
}
