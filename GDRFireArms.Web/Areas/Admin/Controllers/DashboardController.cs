using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin,Employee")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DashboardController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var customers = await db.Customers.AsNoTracking().CountAsync(ct);
        if (!User.IsInRole("Admin"))
            return View(new DashboardOverviewViewModel { Customers = customers });

        var operations = db.CustomerOperations.AsNoTracking();
        var revisions = db.Set<CustomerOperationRevision>().AsNoTracking();
        var recent = await (from op in operations
                            join customer in db.Customers.IgnoreQueryFilters().AsNoTracking()
                                on op.CustomerId equals customer.Id
                            orderby op.CreatedAt descending, op.Id descending
                            select new DashboardRecentRow
                            {
                                Id = op.Id, CustomerId = customer.Id,
                                CustomerName = customer.FirstName + " " + customer.LastName,
                                CustomerDeleted = customer.IsDeleted,
                                Category = op.Category, OperationDate = op.OperationDate,
                                CreatedAt = op.CreatedAt,
                                Status = revisions.Where(r => r.OperationId == op.Id)
                                    .OrderByDescending(r => r.Version)
                                    .Select(r => r.Action == "Annullamento" ? "Annullata" : "Rettificata")
                                    .FirstOrDefault() ?? "Archiviata"
                            }).Take(10).ToListAsync(ct);
        var documents = await db.CustomerDocuments.AsNoTracking()
            .Where(d => db.Customers.Any(c => c.Id == d.CustomerId)).CountAsync(ct);
        return View(new DashboardOverviewViewModel
        {
            Customers = customers,
            Operations = await operations.CountAsync(ct),
            Documents = documents,
            CanViewArchive = true, Recent = recent
        });
    }
}