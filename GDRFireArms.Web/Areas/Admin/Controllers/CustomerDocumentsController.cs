using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Enums;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CustomerDocumentsController : Controller
{
    private readonly ApplicationDbContext _db;

    public CustomerDocumentsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid customerId)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == customerId);

        if (customer is null)
            return NotFound();

        ViewBag.CustomerId = customer.Id;
        ViewBag.CustomerName =
            $"{customer.FirstName} {customer.LastName}";

        var documents = await _db.CustomerDocuments
            .AsNoTracking()
            .Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.IssueDate)
            .ToListAsync();

        return View(documents);
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid customerId)
    {
        if (!await _db.Customers.AnyAsync(x => x.Id == customerId))
            return NotFound();

        return View(new CustomerDocumentViewModel
        {
            CustomerId = customerId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CustomerDocumentViewModel model)
    {
        if (!await _db.Customers.AnyAsync(
            x => x.Id == model.CustomerId))
            return NotFound();

        if (!Enum.IsDefined(model.Type))
            ModelState.AddModelError(
                nameof(model.Type),
                "Tipo documento non valido.");

        if (model.IssueDate == default ||
            model.IssueDate > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(
                nameof(model.IssueDate),
                "Data di rilascio non valida.");

        if (model.ExpirationDate.HasValue &&
            model.ExpirationDate.Value < model.IssueDate)
            ModelState.AddModelError(
                nameof(model.ExpirationDate),
                "La scadenza precede il rilascio.");

        if (!ModelState.IsValid)
            return View(model);

        var document = new CustomerDocument
        {
            CustomerId = model.CustomerId,
            Type = model.Type,
            DocumentNumber = model.DocumentNumber.Trim(),
            IssuedBy = model.IssuedBy.Trim(),
            IssueDate = model.IssueDate,
            ExpirationDate = model.ExpirationDate
        };

        _db.CustomerDocuments.Add(document);

        await _db.SaveChangesAsync();

        TempData["Success"] = "Documento salvato.";

        return RedirectToAction(nameof(Index),
            new { customerId = model.CustomerId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var document = await _db.CustomerDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (document is null)
            return NotFound();

        return View(new CustomerDocumentViewModel
        {
            Id = document.Id,
            CustomerId = document.CustomerId,
            Type = document.Type,
            DocumentNumber = document.DocumentNumber,
            IssuedBy = document.IssuedBy,
            IssueDate = document.IssueDate,
            ExpirationDate = document.ExpirationDate
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        CustomerDocumentViewModel model)
    {
        var document = await _db.CustomerDocuments
            .FirstOrDefaultAsync(x => x.Id == model.Id);

        if (document is null)
            return NotFound();

        if (document.CustomerId != model.CustomerId)
            return BadRequest();

        if (!Enum.IsDefined(model.Type))
            ModelState.AddModelError(
                nameof(model.Type),
                "Tipo documento non valido.");

        if (model.IssueDate == default ||
            model.IssueDate > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(
                nameof(model.IssueDate),
                "Data di rilascio non valida.");

        if (model.ExpirationDate.HasValue &&
            model.ExpirationDate.Value < model.IssueDate)
            ModelState.AddModelError(
                nameof(model.ExpirationDate),
                "Data di scadenza non valida.");

        if (!ModelState.IsValid)
            return View(model);

        document.Type = model.Type;
        document.DocumentNumber = model.DocumentNumber.Trim();
        document.IssuedBy = model.IssuedBy.Trim();
        document.IssueDate = model.IssueDate;
        document.ExpirationDate = model.ExpirationDate;

        await _db.SaveChangesAsync();

        TempData["Success"] = "Documento aggiornato.";

        return RedirectToAction(nameof(Index),
            new { customerId = document.CustomerId });
    }
}

