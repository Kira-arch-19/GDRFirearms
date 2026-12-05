using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Employee")]
[ResponseCache(NoStore = true,
    Location = ResponseCacheLocation.None)]
public class CustomerProfileController : Controller
{
    private readonly ApplicationDbContext _db;

    public CustomerProfileController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (customer is null)
            return NotFound();

        var activities = await _db.CustomerActivities
            .AsNoTracking()
            .Where(x => x.CustomerId == id)
            .OrderByDescending(x => x.OccurredAt)
            .Take(100)
            .ToListAsync();

        var model = new CustomerDetailsViewModel(
            customer,
            activities);

        if (User.IsInRole("Admin"))
        {
            var operations = await _db.CustomerOperations
                .AsNoTracking()
                .Where(x => x.CustomerId == id)
                .OrderByDescending(x => x.OperationDate)
                .ThenByDescending(x => x.CreatedAt)
                .Take(100)
                .ToListAsync();

            model = model with
            {
                Operations = operations
            };
        }

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id)
    {
        var customer = await _db.Customers
            .FirstOrDefaultAsync(x => x.Id == id);

        if (customer is null)
            return NotFound();

        customer.SetActive(!customer.IsActive);

        await _db.SaveChangesAsync();

        TempData["Success"] = "Stato cliente aggiornato.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var customer = await _db.Customers
            .FirstOrDefaultAsync(x => x.Id == id);

        if (customer is null)
            return NotFound();

        customer.SoftDelete();

        await _db.SaveChangesAsync();

        TempData["Success"] = "Cliente archiviato.";

        return RedirectToAction("Index", "Customer",
            new { area = "Admin" });
    }
}

