using GDRFireArms.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public class SessionController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    public SessionController(
        SignInManager<ApplicationUser> signInManager)
    {
        _signInManager = signInManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return LocalRedirect("/");
    }
}
