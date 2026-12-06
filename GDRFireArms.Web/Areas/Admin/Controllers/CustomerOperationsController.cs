using System.Security.Claims;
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
[ResponseCache(NoStore = true,
    Location = ResponseCacheLocation.None)]
public class CustomerOperationsController : Controller
{
    private readonly ApplicationDbContext _db;

    public CustomerOperationsController(ApplicationDbContext db)
    {
        _db = db;
    }

    private static readonly string[] Categories =
    [
        "Deposito / Pulizia / Riparazione",
        "Ritiro",
        "Vendita armi",
        "Vendita munizioni",
        "Vendita polvere",
        "Vendita artifici",
        "Vendita caricatori",
        "Vendita libera"
    ];

    private static DateOnly Today()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Rome");

        return DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, zone));
    }

    private Task<List<CustomerDocument>> GetDocuments(
        Guid customerId)
    {
        return _db.CustomerDocuments
            .AsNoTracking()
            .Where(x => x.CustomerId == customerId &&
                (x.Type == DocumentType.IdentityCard ||
                 x.Type == DocumentType.Passport ||
                 x.Type == DocumentType.DrivingLicense))
            .OrderBy(x => x.Type)
            .ToListAsync();
    }

    private void PrepareView(
        Customer customer,
        List<CustomerDocument> documents)
    {
        ViewBag.CustomerName =
            $"{customer.FirstName} {customer.LastName}";

        ViewBag.Documents = documents;
        ViewBag.Categories = Categories;
    }

    [HttpGet]
    public async Task<IActionResult> Register(Guid customerId)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == customerId);

        if (customer is null)
            return NotFound();

        PrepareView(customer, await GetDocuments(customerId));

        return View(new RegisterActivitiesViewModel
        {
            CustomerId = customerId,
            OperationDate = Today()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegisterActivitiesViewModel model,
        CancellationToken ct)
    {
        var customer = await _db.Customers
            .FirstOrDefaultAsync(
                x => x.Id == model.CustomerId, ct);

        if (customer is null)
            return NotFound();

        var documents = await GetDocuments(customer.Id);

        PrepareView(customer, documents);

        if (!model.OperationDate.HasValue ||
            model.OperationDate.Value > Today())
        {
            ModelState.AddModelError(
                nameof(model.OperationDate),
                "Data non valida.");
        }

        if (model.Rows.Count is < 1 or > 20)
        {
            ModelState.AddModelError(
                "",
                "Inserire da 1 a 20 attività.");

            if (model.Rows.Count == 0)
                model.Rows.Add(new ActivityRowViewModel());

            return View(model);
        }

        var allowedIds = documents
            .Select(x => x.Id)
            .ToHashSet();

        foreach (var row in model.Rows)
        {
            if (!Categories.Contains(row.Category))
                ModelState.AddModelError(
                    "", "Categoria non valida.");



            if (row.DocumentIds.Count is < 1 or > 20)
                ModelState.AddModelError(
                    "", "Selezionare da 1 a 20 documenti.");

            if (row.DocumentIds.Any(
                id => !allowedIds.Contains(id)))
                ModelState.AddModelError(
                    "", "Documento non appartenente al cliente.");
        }

        if (!ModelState.IsValid)
            return View(model);

        if (!Guid.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId))
            return Forbid();

        foreach (var row in model.Rows)
        {
            var operation = new CustomerOperation
            {
                CustomerId = customer.Id,
                Category = row.Category,
                OperationDate = model.OperationDate!.Value,
                RecordedByUserId = userId
            };

            operation.Reference = $"OP-{operation.Id:N}";

            _db.CustomerOperations.Add(operation);

            foreach (var documentId in row.DocumentIds.Distinct())
            {
                _db.CustomerOperationDocuments.Add(
                    new CustomerOperationDocument
                    {
                        CustomerOperationId = operation.Id,
                        CustomerDocumentId = documentId
                    });
            }
        }

        await _db.SaveChangesAsync(ct);

        TempData["Success"] =
            $"{model.Rows.Count} attività archiviate.";

        return RedirectToAction(
            "Details",
            "CustomerProfile",
            new { id = customer.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddIdentificationDocument(
        Guid customerId,
        DocumentType? type,
        string? documentNumber,
        string? issuedBy,
        DateOnly? issueDate,
        DateOnly? expirationDate,
        CancellationToken ct)
    {
        if (!await _db.Customers.AnyAsync(
            x => x.Id == customerId, ct))
            return NotFound();

        if (!ModelState.IsValid ||
            !type.HasValue ||
            type.Value is not (
                DocumentType.IdentityCard or
                DocumentType.Passport or
                DocumentType.DrivingLicense))
        {
            return BadRequest(new
            {
                message = "Tipologia documento non valida."
            });
        }

        documentNumber = documentNumber?.Trim();
        issuedBy = issuedBy?.Trim();

        if (string.IsNullOrWhiteSpace(documentNumber) ||
            documentNumber.Length > 100 ||
            string.IsNullOrWhiteSpace(issuedBy) ||
            issuedBy.Length > 200 ||
            !issueDate.HasValue ||
            issueDate.Value > Today() ||
            (expirationDate.HasValue &&
             expirationDate.Value < issueDate.Value))
        {
            return BadRequest(new
            {
                message = "Controllare i dati del documento."
            });
        }

        var document = await _db.CustomerDocuments
            .FirstOrDefaultAsync(x =>
                x.CustomerId == customerId &&
                x.Type == type.Value &&
                x.DocumentNumber == documentNumber, ct);

        if (document is null)
        {
            document = new CustomerDocument
            {
                CustomerId = customerId,
                Type = type.Value,
                DocumentNumber = documentNumber,
                IssuedBy = issuedBy,
                IssueDate = issueDate.Value,
                ExpirationDate = expirationDate
            };

            _db.CustomerDocuments.Add(document);

            await _db.SaveChangesAsync(ct);
        }

        var name = document.Type switch
        {
            DocumentType.IdentityCard => "Carta di identità",
            DocumentType.Passport => "Passaporto",
            DocumentType.DrivingLicense => "Patente",
            _ => "Documento"
        };

        return Json(new
        {
            id = document.Id,
            label = $"{name} - {document.DocumentNumber}"
        });
    }
}
