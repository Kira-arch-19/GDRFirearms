using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Employee")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;

    public DashboardController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Admin"))
        {
            ViewBag.TotalUsers = await _db.Users.CountAsync();

            ViewBag.ActiveUsers = await _db.Users
                .CountAsync(x => x.IsActive);

            ViewBag.InactiveUsers = await _db.Users
                .CountAsync(x => !x.IsActive);

            ViewBag.TotalActivities = await _db.AuditLogs
                .CountAsync();
        }

        return View();
    }
}
