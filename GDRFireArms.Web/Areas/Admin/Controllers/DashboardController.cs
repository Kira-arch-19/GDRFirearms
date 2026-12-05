using GDRFireArms.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = ApplicationRoles.Staff)]
public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
