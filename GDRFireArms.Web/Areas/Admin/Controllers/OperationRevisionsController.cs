using System.Data;
using System.Data.Common;
using System.Security.Claims;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OperationRevisionsController(ApplicationDbContext db, ILogger<OperationRevisionsController> logger) : Controller
{
    private Task<CustomerOperation?> Find(Guid id, CancellationToken ct) => db.CustomerOperations.AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id && db.Customers.Any(c => c.Id == x.CustomerId), ct);
    private Task<CustomerOperationRevision?> Latest(Guid id, CancellationToken ct) => db.Set<CustomerOperationRevision>()
        .AsNoTracking().Where(x => x.OperationId == id).OrderByDescending(x => x.Version).FirstOrDefaultAsync(ct);

    [HttpGet]
    public async Task<IActionResult> Review(Guid id, string kind, CancellationToken ct)
    {
        if (kind != "Annullamento") return BadRequest();
        var op = await Find(id, ct);
        if (op is null) return NotFound();
        var latest = await Latest(id, ct);
        if (latest?.Action == "Annullamento") return Conflict("Registrazione gia annullata.");
        ViewBag.Reference = op.Reference;
        ViewBag.CustomerId = op.CustomerId;
        return View(new OperationRevisionViewModel { OperationId = id, Action = kind, ExpectedVersion = latest?.Version ?? 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(OperationRevisionViewModel model, CancellationToken ct)
    {
        if (model.Action != "Annullamento") return BadRequest();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Forbid();
        var op = await Find(model.OperationId, ct);
        if (op is null) return NotFound();
        ViewBag.Reference = op.Reference;
        ViewBag.CustomerId = op.CustomerId;
        if (string.IsNullOrWhiteSpace(model.Reason)) ModelState.AddModelError(nameof(model.Reason), "Indicare il motivo.");
        if (model.Action == "Rettifica" && string.IsNullOrWhiteSpace(model.Correction))
            ModelState.AddModelError(nameof(model.Correction), "Indicare la rettifica amministrativa.");
        if (!ModelState.IsValid) return View(model);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (await Find(model.OperationId, ct) is null) return NotFound();
            var latest = await Latest(model.OperationId, ct);
            if (latest?.Action == "Annullamento" || (latest?.Version ?? 0) != model.ExpectedVersion)
                return Conflict("Registrazione cambiata: riaprire il dettaglio prima di procedere.");
            db.Set<CustomerOperationRevision>().Add(new CustomerOperationRevision
            {
                OperationId = model.OperationId, Version = checked(model.ExpectedVersion + 1),
                Action = model.Action, Reason = model.Reason.Trim(),
                Correction = model.Action == "Rettifica" ? model.Correction!.Trim() : null, ActorId = actor
            });
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException)
        {
            logger.LogWarning("Rettifica archivio non confermata: {OperationId}", model.OperationId);
            return Conflict("Salvataggio non confermato. Controllare lo storico prima di riprovare.");
        }
        TempData["Success"] = model.Action == "Annullamento" ? "Registrazione annullata; originale conservato." : "Rettifica aggiunta allo storico.";
        return RedirectToAction("Details", "CustomerArchive", new { id = model.OperationId });
    }
}
