using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GDRFireArms.Web.Areas.Admin.Controllers;
[Area("Admin"), Authorize(Roles = "Admin,Employee")]
[ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
public class CustomerProfileController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Details(Guid id,CancellationToken ct)
    {
        var customer=await db.Customers.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id,ct);
        if(customer is null)return NotFound();
        var activities = Array.Empty<GDRFireArms.Domain.Entities.CustomerActivity>();
        var model=new CustomerDetailsViewModel(customer,activities);
        if(User.IsInRole("Admin"))
        {
            var operations=await db.CustomerOperations.AsNoTracking().Where(x=>x.CustomerId==id).OrderByDescending(x=>x.OperationDate).ThenByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Take(100).ToListAsync(ct);
            var opIds=operations.Select(x=>x.Id).ToList();
            var batches=await db.Set<CustomerOperationDetail>().AsNoTracking().Where(x=>opIds.Contains(x.CustomerOperationId)).ToDictionaryAsync(x=>x.CustomerOperationId,x=>x.BatchId,ct);
            var docs=await db.CustomerDocuments.AsNoTracking().Where(x=>x.CustomerId==id).OrderBy(x=>x.Type).ThenByDescending(x=>x.IssueDate).Select(x=>new CustomerDocumentOverview(x,db.CustomerDocumentAttachments.Count(a=>a.CustomerDocumentId==x.Id))).ToListAsync(ct);
            model=model with{Operations=operations,Documents=docs,ArchiveBatches=batches};
        }
        if (User.IsInRole("Admin"))
        {
            var ids = model.Operations.Select(x => x.Id).ToList();
            var revisions = await db.Set<CustomerOperationRevision>().AsNoTracking()
                .Where(x => ids.Contains(x.OperationId)).Select(x => new { x.OperationId, x.Version, x.Action }).ToListAsync(ct);
            ViewBag.OperationStatuses = revisions.GroupBy(x => x.OperationId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Version).First().Action);
        }
        return View(model);
    }
    [HttpPost, Authorize(Roles="Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id,CancellationToken ct)
    {
        var customer=await db.Customers.FirstOrDefaultAsync(x=>x.Id==id,ct); if(customer is null)return NotFound();
        customer.SetActive(!customer.IsActive); await db.SaveChangesAsync(ct); TempData["Success"]="Stato cliente aggiornato.";
        return RedirectToAction(nameof(Details),new{id});
    }
    [HttpPost, Authorize(Roles="Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id,CancellationToken ct)
    {
        var customer=await db.Customers.FirstOrDefaultAsync(x=>x.Id==id,ct); if(customer is null)return NotFound();
        customer.SoftDelete(); await db.SaveChangesAsync(ct); TempData["Success"]="Cliente archiviato.";
        return RedirectToAction("Index","Customer",new{area="Admin"});
    }
}
