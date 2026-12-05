using GDRFireArms.Application.Interfaces;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true,
    Location = ResponseCacheLocation.None)]
public class CompanyAttachmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _storage;

    public CompanyAttachmentsController(
        ApplicationDbContext db,
        IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var attachments = await _db.CompanyAttachments
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(attachments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(55L * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        List<IFormFile> files,
        string? description,
        CancellationToken ct)
    {
        if (files.Count == 0 || files.Count > 5)
        {
            TempData["Error"] =
                "Seleziona da 1 a 5 file.";

            return RedirectToAction(nameof(Index));
        }

        if (description?.Length > 500)
        {
            TempData["Error"] =
                "Descrizione troppo lunga.";

            return RedirectToAction(nameof(Index));
        }

        int uploaded = 0;
        int rejected = 0;

        foreach (var file in files)
        {
            try
            {
                using var stream = file.OpenReadStream();

                var stored = await _storage.SaveAsync(
                    stream, file.FileName, ct);

                var attachment = new CompanyAttachment(
                    stored.OriginalFileName,
                    stored.StoredFileName,
                    stored.ContentType,
                    stored.Size,
                    description);

                _db.CompanyAttachments.Add(attachment);

                try
                {
                    await _db.SaveChangesAsync(ct);
                    uploaded++;
                }
                catch
                {
                    _db.Entry(attachment).State =
                        EntityState.Detached;

                    // Preserve the file for reconciliation
                    // if database commit status is uncertain.
                    throw;
                }
            }
            catch (InvalidDataException)
            {
                rejected++;
            }
        }

        TempData["Success"] =
            $"File caricati: {uploaded}. Rifiutati: {rejected}.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Download(Guid id)
    {
        var attachment = await _db.CompanyAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (attachment is null)
            return NotFound();

        if (!_storage.Exists(attachment.StoredFileName))
            return NotFound();

        Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        return File(
            _storage.OpenRead(attachment.StoredFileName),
            "application/octet-stream",
            attachment.OriginalFileName);
    }

    [HttpGet]
    public async Task<IActionResult> Preview(Guid id)
    {
        var attachment = await _db.CompanyAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (attachment is null)
            return NotFound();

        if (attachment.ContentType is not
            ("image/jpeg" or "image/png"))
            return RedirectToAction(nameof(Download),
                new { id });

        if (!_storage.Exists(attachment.StoredFileName))
            return NotFound();

        Response.Headers["X-Content-Type-Options"] =
            "nosniff";

        Response.Headers["Content-Security-Policy"] =
            "default-src 'none'; sandbox";

        return File(
            _storage.OpenRead(attachment.StoredFileName),
            attachment.ContentType);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var attachment = await _db.CompanyAttachments
            .FirstOrDefaultAsync(x => x.Id == id);

        if (attachment is null)
            return NotFound();

        var storedFileName = attachment.StoredFileName;

        _db.CompanyAttachments.Remove(attachment);
        await _db.SaveChangesAsync();

        _storage.Delete(storedFileName);

        TempData["Success"] = "Allegato eliminato.";

        return RedirectToAction(nameof(Index));
    }
}
