using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GDRFireArms.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    private readonly UserManager<ApplicationUser> _userManager;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(
                "Index", "Dashboard",
                new { area = "Admin" });
        }

        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("gdr-auth")]
    public async Task<IActionResult> Login(
        LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager
            .FindByEmailAsync(model.Email);

        if (user is not null && user.IsActive)
        {
            var result = await _signInManager
                .PasswordSignInAsync(
                    user,
                    model.Password,
                    isPersistent: false,
                    lockoutOnFailure: true);

            if (result.RequiresTwoFactor)
                return RedirectToAction("Index", "TwoFactor", new { area = "", returnUrl = model.ReturnUrl });

            if (result.Succeeded)
            {
                if (Url.IsLocalUrl(model.ReturnUrl))
                    return LocalRedirect(model.ReturnUrl!);

                return RedirectToAction(
                    "Index",
                    "Dashboard",
                    new { area = "Admin" });
            }
        }

        ModelState.AddModelError(
            string.Empty,
            "Accesso non riuscito. Verifica le credenziali.");

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return RedirectToAction(
            "Login", "Account",
            new { area = "" });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}