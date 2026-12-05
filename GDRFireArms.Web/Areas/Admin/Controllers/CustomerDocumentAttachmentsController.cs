using GDRFireArms.Application.Interfaces;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Enums;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true,
    Location = ResponseCacheLocation.None)]
public class CustomerDocumentAttachmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<CustomerDocumentAttachmentsController> _logger;

    public CustomerDocumentAttachmentsController(
        ApplicationDbContext db,
        IFileStorageService storage,
        ILogger<CustomerDocumentAttachmentsController> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    private IQueryable<CustomerDocument> Documents()
    {
        return _db.CustomerDocuments.Where(x =>
            x.Type == DocumentType.IdentityCard ||
            x.Type == DocumentType.Passport ||
            x.Type == DocumentType.DrivingLicense);
    }

    private IQueryable<CustomerDocumentAttachment> Attachments(
        Guid documentId)
    {
        return _db.CustomerDocumentAttachments.Where(x =>
            x.CustomerDocumentId == documentId &&
            Documents().Any(d => d.Id == x.CustomerDocumentId));
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid documentId)
    {
        var document = await Documents()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == documentId);

        if (document is null)
            return NotFound();

        ViewBag.DocumentId = document.Id;
        ViewBag.CustomerId = document.CustomerId;

        var attachments = await Attachments(documentId)
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(attachments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(55L * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        Guid documentId,
        List<IFormFile>? files,
        CancellationToken ct)
    {
        if (!await Documents().AnyAsync(
            x => x.Id == documentId, ct))
            return NotFound();

        if (files is null ||
            files.Count == 0 ||
            files.Count > 5)
        {
            TempData["Error"] = "Seleziona da 1 a 5 file.";

            return RedirectToAction(nameof(Index),
                new { documentId });
        }

        int uploaded = 0;
        int rejected = 0;

        foreach (var file in files)
        {
            GDRFireArms.Application.DTOs.StoredFileDto stored;

            try
            {
                using var stream = file.OpenReadStream();

                stored = await _storage.SaveAsync(
                    stream, file.FileName, ct);
            }
            catch (InvalidDataException)
            {
                rejected++;
                continue;
            }

            var attachment = new CustomerDocumentAttachment
            {
                CustomerDocumentId = documentId,
                OriginalFileName = stored.OriginalFileName,
                StoredFileName = stored.StoredFileName,
                ContentType = stored.ContentType,
                Size = stored.Size
            };

            _db.CustomerDocumentAttachments.Add(attachment);

            try
            {
                await _db.SaveChangesAsync(ct);
                uploaded++;
            }
            catch (DbUpdateException)
            {
                _db.Entry(attachment).State =
                    EntityState.Detached;

                _logger.LogError(
                    "Errore persistenza allegato {AttachmentId}",
                    attachment.Id);

                TempData["Error"] =
                    "Errore di salvataggio. Caricamento interrotto.";

                break;
            }
        }

        TempData["Success"] =
            $"File caricati: {uploaded}. Rifiutati: {rejected}.";

        return RedirectToAction(nameof(Index),
            new { documentId });
    }

    [HttpGet]
    public async Task<IActionResult> Preview(
        Guid documentId, Guid id)
    {
        var attachment = await Attachments(documentId)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (attachment is null)
            return NotFound();

        if (attachment.ContentType is not
            ("image/jpeg" or "image/png" or "application/pdf"))
            return BadRequest();

        Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        Response.Headers["Content-Security-Policy"] =
            "default-src 'none'; sandbox; frame-ancestors 'none'";

        Response.Headers["Content-Disposition"] = "inline";

        try
        {
            return File(
                _storage.OpenRead(attachment.StoredFileName),
                attachment.ContentType);
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
        catch (DirectoryNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Download(
        Guid documentId, Guid id)
    {
        var attachment = await Attachments(documentId)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (attachment is null)
            return NotFound();

        Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        try
        {
            return File(
                _storage.OpenRead(attachment.StoredFileName),
                "application/octet-stream",
                attachment.OriginalFileName);
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
        catch (DirectoryNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        Guid documentId, Guid id)
    {
        var attachment = await Attachments(documentId)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (attachment is null)
            return NotFound();

        var storedFileName = attachment.StoredFileName;

        _db.CustomerDocumentAttachments.Remove(attachment);

        await _db.SaveChangesAsync();

        try
        {
            _storage.Delete(storedFileName);

            TempData["Success"] = "Allegato eliminato.";
        }
        catch (IOException)
        {
            _logger.LogError(
                "File residuo dopo eliminazione: {AttachmentId}",
                id);

            TempData["Error"] =
                "Record eliminato. Pulizia storage necessaria.";
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogError(
                "Accesso storage negato: {AttachmentId}", id);

            TempData["Error"] =
                "Record eliminato. Pulizia storage necessaria.";
        }

        return RedirectToAction(nameof(Index),
            new { documentId });
    }
}
