using GDRFireArms.Application.Interfaces;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Enums;
using GDRFireArms.Domain.Exceptions;
using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = ApplicationRoles.Staff)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CustomerEnrollmentController(ApplicationDbContext db,
    IFileStorageService storage, ILogger<CustomerEnrollmentController> logger) : Controller
{
    [HttpGet]
    public IActionResult Create() => View(new CustomerEnrollmentViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(55L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 55L * 1024 * 1024)]
    public async Task<IActionResult> Create(CustomerEnrollmentViewModel model, CancellationToken ct)
    {
        if (model.Documents.Count > 10)
            ModelState.AddModelError("", "Massimo 10 documenti per registrazione.");
        if (model.Documents.Count > 0 && !User.IsInRole("Admin"))
            return Forbid();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome")));
        if (model.BirthDate > today)
            ModelState.AddModelError(nameof(model.BirthDate), "Data di nascita futura.");
        long totalSize = 0;
        int totalFiles = 0;
        var unique = new HashSet<(DocumentType, string)>();
        for (var i = 0; i < model.Documents.Count; i++)
        {
            var row = model.Documents[i];
            // GDR: declaration form validation
            row.DocumentNumber = (row.DocumentNumber ?? "").Trim();
            if (row.Type == DocumentType.Declaration)
            {
                row.ExpirationDate = null;
                ModelState.Remove($"Documents[{i}].ExpirationDate");
            }
            else if (string.IsNullOrWhiteSpace(row.DocumentNumber))
                ModelState.AddModelError($"Documents[{i}].DocumentNumber", "Numero documento obbligatorio.");
            var prefix = $"Documento {i + 1}: ";
            if (!row.Type.HasValue || !DocumentTypeCatalog.IsRegistrable(row.Type.Value))
                ModelState.AddModelError("", prefix + "tipologia non valida.");
            else if (!string.IsNullOrWhiteSpace(row.DocumentNumber) && !unique.Add((row.Type.Value, row.DocumentNumber.Trim().ToUpperInvariant())))
                ModelState.AddModelError("", prefix + "documento duplicato.");
            if (!row.IssueDate.HasValue || row.IssueDate.Value == default || row.IssueDate.Value > today)
                ModelState.AddModelError("", prefix + "data di rilascio non valida.");
            if (row.ExpirationDate.HasValue && row.IssueDate.HasValue && row.ExpirationDate < row.IssueDate)
                ModelState.AddModelError("", prefix + "scadenza precedente al rilascio.");
            if (row.Files.Count > 5)
                ModelState.AddModelError("", prefix + "massimo 5 allegati.");
            foreach (var file in row.Files)
            {
                totalFiles++;
                totalSize += file.Length;
                if (file.Length <= 0 || file.Length > 10L * 1024 * 1024)
                    ModelState.AddModelError("", prefix + "file vuoto o superiore a 10 MB.");
            }
        }
        if (totalSize > 50L * 1024 * 1024 || totalFiles > 25)
            ModelState.AddModelError("", "Massimo 25 allegati e 50 MB complessivi.");
        if (!ModelState.IsValid) return FailedView(model);

        Customer customer;
        try
        {
            customer = new Customer(model.FirstName, model.LastName, model.PhoneNumber);
            customer.UpdatePersonalDetails(model.BirthPlace, model.BirthDate, model.ResidenceCity, model.Address);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return FailedView(model);
        }
        var documents = new List<CustomerDocument>();
        var attachments = new List<CustomerDocumentAttachment>();
        var staged = new List<string>();
        // All file validation and antivirus scans happen before the database commit.
        try
        {
            foreach (var row in model.Documents)
            {
                var doc = new CustomerDocument
                {
                    CustomerId = customer.Id, Type = row.Type!.Value,
                    DocumentNumber = (row.DocumentNumber ?? "").Trim(), IssuedBy = row.IssuedBy.Trim(),
                    IssueDate = row.IssueDate!.Value, ExpirationDate = row.ExpirationDate
                };
                documents.Add(doc);
                foreach (var file in row.Files)
                {
                    using var stream = file.OpenReadStream();
                    var saved = await storage.SaveAsync(stream, file.FileName, ct);
                    staged.Add(saved.StoredFileName);
                    attachments.Add(new CustomerDocumentAttachment
                    {
                        CustomerDocumentId = doc.Id, OriginalFileName = saved.OriginalFileName,
                        StoredFileName = saved.StoredFileName, ContentType = saved.ContentType, Size = saved.Size
                    });
                }
            }
        }
        catch (OperationCanceledException)
        {
            Cleanup(staged); throw;
        }
        catch (Exception ex)
        {
            Cleanup(staged);
            logger.LogWarning("Caricamento cliente interrotto: {ErrorType}", ex.GetType().Name);
            ModelState.AddModelError("", "Allegati non accettati. Controlla formato, dimensione e disponibilità di ClamAV.");
            return FailedView(model);
        }
        db.Customers.Add(customer);
        db.CustomerDocuments.AddRange(documents);
        db.CustomerDocumentAttachments.AddRange(attachments);
        try
        {
            // A single SaveChanges transaction commits customer, documents, files metadata and audit together.
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            // The database outcome may be ambiguous after a connection loss. Do not delete files
            // which could already be referenced by a successfully committed transaction.
            logger.LogError("Esito database non verificato per cliente {CustomerId}. File conservati per riconciliazione. {ErrorType}", customer.Id, ex.GetType().Name);
            db.ChangeTracker.Clear();
            ModelState.AddModelError("", "Salvataggio non confermato. Controlla l'elenco clienti prima di riprovare. I file sono conservati per verifica.");
            return FailedView(model);
        }
        TempData["Success"] = "Cliente e documenti salvati.";
        return RedirectToAction("Index", "Customer", new { area = "Admin" });
    }

    private IActionResult FailedView(CustomerEnrollmentViewModel model)
    {
        ModelState.AddModelError("", "Per sicurezza, seleziona nuovamente gli eventuali allegati prima di salvare.");
        return View("Create", model);
    }
    private void Cleanup(IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            try { storage.Delete(name); }
            catch (Exception ex) { logger.LogError("Pulizia file non riuscita: {FileId}, {ErrorType}", name, ex.GetType().Name); }
        }
    }
}
