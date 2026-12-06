using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GeneralHistoryController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct, string? search = null,
        string? category = null, string? status = null, DateOnly? from = null,
        DateOnly? to = null, int page = 1, int pageSize = 25)
    {
        search = (search ?? "").Trim();
        if (search.Length > 120) search = search[..120];
        category = (category ?? "").Trim();
        status = status is "Archiviata" or "Rettificata" or "Annullata" ? status : "";
        if (pageSize is not (10 or 25 or 50 or 100)) pageSize = 25;
        if (from.HasValue && to.HasValue && from.Value > to.Value)
            ModelState.AddModelError("", "La data iniziale supera quella finale.");

        // The global archive includes logically deleted customers, but does not
        // bypass the authorization or deletion checks of existing detail endpoints.
        var all = db.CustomerOperations.AsNoTracking();
        var customers = db.Customers.IgnoreQueryFilters().AsNoTracking();
        var revisions = db.Set<CustomerOperationRevision>().AsNoTracking();
        var details = db.Set<CustomerOperationDetail>().AsNoTracking();
        var categories = await all.Select(x => x.Category).Distinct().OrderBy(x => x).ToListAsync(ct);
        var query = from op in all
                    join customer in customers on op.CustomerId equals customer.Id
                    select new GeneralHistoryRow
                    {
                        Id = op.Id,
                        CustomerId = op.CustomerId,
                        CustomerName = customer.FirstName + " " + customer.LastName,
                        PhoneNumber = customer.PhoneNumber,
                        CustomerDeleted = customer.IsDeleted,
                        OperationDate = op.OperationDate,
                        CreatedAt = op.CreatedAt,
                        Category = op.Category,
                        Reference = op.Reference,
                        Status = revisions.Where(r => r.OperationId == op.Id)
                            .OrderByDescending(r => r.Version)
                            .Select(r => r.Action == "Annullamento" ? "Annullata" : "Rettificata")
                            .FirstOrDefault() ?? "Archiviata",
                        BatchId = details.Where(d => d.CustomerOperationId == op.Id)
                            .Select(d => (Guid?)d.BatchId).FirstOrDefault()
                    };
        foreach (var term in search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var value = term.ToLowerInvariant();
            query = query.Where(x => x.CustomerName.ToLower().Contains(value)
                || (x.PhoneNumber ?? "").ToLower().Contains(value)
                || x.Reference.ToLower().Contains(value)
                || x.Category.ToLower().Contains(value));
        }
        if (category.Length > 0) query = query.Where(x => x.Category == category);
        if (status.Length > 0) query = query.Where(x => x.Status == status);
        if (from.HasValue) query = query.Where(x => x.OperationDate >= from.Value);
        if (to.HasValue) query = query.Where(x => x.OperationDate <= to.Value);
        var total = await query.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pages);
        var rows = await query.OrderByDescending(x => x.OperationDate)
            .ThenByDescending(x => x.CreatedAt).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return View(new GeneralHistoryViewModel
        {
            Rows = rows, Categories = categories, Search = search, Category = category,
            Status = status, From = from, To = to, Page = page,
            PageSize = pageSize, TotalResults = total
        });
    }
}
