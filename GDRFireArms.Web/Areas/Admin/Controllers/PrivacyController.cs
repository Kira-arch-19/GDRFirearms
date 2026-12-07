using System.Text.RegularExpressions;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PrivacyController(ApplicationDbContext db, IConfiguration config, IWebHostEnvironment env) : Controller
{
    [HttpGet]
    public IActionResult Index(int section = 1)
    {
        using var stream = typeof(PrivacyController).Assembly.GetManifestResourceStream("GDRFirearms.PrivacyHandbook")
            ?? throw new InvalidOperationException("Fascicolo privacy non incluso nella build.");
        using var reader = new StreamReader(stream);
        var text = reader.ReadToEnd();
        var matches = Regex.Matches(text, @"(?m)^## (\d+)\. ([^\r\n]+)");
        var sections = new List<PrivacySection>();
        for (var i = 0; i < matches.Count; i++)
        {
            var m = matches[i];
            var start = m.Index + m.Length;
            var end = i + 1 < matches.Count ? matches[i + 1].Index : text.Length;
            sections.Add(new(int.Parse(m.Groups[1].Value), m.Groups[2].Value.Trim(), text[start..end].Trim()));
        }
        if (sections.Count == 0) throw new InvalidOperationException("Fascicolo privacy non valido.");
        return View(new PrivacyIndexModel(sections, sections.FirstOrDefault(x => x.Number == section) ?? sections[0], NoticePath() is not null));
    }

    private string? NoticePath()
    {
        // Path chosen exclusively by deployment administrator, never by HTTP parameters.
        var value = config["Privacy:ApprovedNoticePath"];
        if (string.IsNullOrWhiteSpace(value) || !Path.IsPathFullyQualified(value)) return null;
        var path = Path.GetFullPath(value);
        var web = Path.GetFullPath(env.WebRootPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (path.StartsWith(web, StringComparison.OrdinalIgnoreCase) || !path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(path)) return null;
        return path;
    }

    [HttpGet]
    public IActionResult Notice()
    {
        var path = NoticePath();
        if (path is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, "application/pdf", "Informativa-privacy.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> Requests(string? filter, int page = 1, CancellationToken ct = default)
    {
        page = Math.Clamp(page, 1, 100000);
        filter = filter is "open" or "closed" ? filter : "all";
        var q = db.Set<PrivacyRequest>().AsNoTracking();
        if (filter == "open") q = q.Where(x => x.Status != "Chiusa");
        if (filter == "closed") q = q.Where(x => x.Status == "Chiusa");
        var rows = await q.OrderByDescending(x => x.ReceivedOn).ThenBy(x => x.Id).Skip((page - 1) * 50).Take(51).ToListAsync(ct);
        return View(new PrivacyRequestsModel(rows.Take(50).ToList(), PrivacyOptions.Today, page, rows.Count > 50, filter));
    }

    [HttpGet]
    public IActionResult Create() => View("Form", new PrivacyRequestForm { ReceivedOn = PrivacyOptions.Today });

    [HttpPost]
    public async Task<IActionResult> Create(PrivacyRequestForm model, CancellationToken ct)
    {
        model.Id = null;
        ValidateRequest(model);
        if (!ModelState.IsValid) return View("Form", model);
        var row = new PrivacyRequest();
        Copy(model, row);
        db.Set<PrivacyRequest>().Add(row);
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "Richiesta privacy registrata.";
        return RedirectToAction(nameof(Requests));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var row = await db.Set<PrivacyRequest>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return NotFound();
        return View("Form", new PrivacyRequestForm { Id = row.Id, Version = row.Version, Type = row.Type, ReceivedOn = row.ReceivedOn, Reference = row.Reference, Status = row.Status, ExtensionNotifiedOn = row.ExtensionNotifiedOn, ExtensionReason = row.ExtensionReason, CompletedOn = row.CompletedOn, Outcome = row.Outcome });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, PrivacyRequestForm model, CancellationToken ct)
    {
        if (model.Id != id || id == Guid.Empty) return BadRequest();
        var row = await db.Set<PrivacyRequest>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return NotFound();
        ValidateRequest(model);
        if (!ModelState.IsValid) return View("Form", model);
        if (row.Version != model.Version) return Conflict("Richiesta modificata da un altro operatore. Riaprire la scheda.");
        Copy(model, row);
        row.Version = Guid.NewGuid();
        row.UpdatedAt = DateTime.UtcNow;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Conflict("Richiesta modificata da un altro operatore. Riaprire la scheda."); }
        TempData["Success"] = "Richiesta privacy aggiornata.";
        return RedirectToAction(nameof(Requests));
    }

    private void ValidateRequest(PrivacyRequestForm m)
    {
        var today = PrivacyOptions.Today;
        if (!PrivacyOptions.Types.Contains(m.Type)) ModelState.AddModelError(nameof(m.Type), "Tipologia non valida.");
        if (!PrivacyOptions.Statuses.Contains(m.Status)) ModelState.AddModelError(nameof(m.Status), "Stato non valido.");
        if (string.IsNullOrWhiteSpace(m.Reference)) ModelState.AddModelError(nameof(m.Reference), "Inserire un riferimento interno non nominativo.");
        if (m.ReceivedOn is not DateOnly received || received < new DateOnly(2018, 5, 25) || received > today)
        {
            ModelState.AddModelError(nameof(m.ReceivedOn), "Data di ricezione non valida.");
            return;
        }
        if (m.ExtensionNotifiedOn.HasValue != !string.IsNullOrWhiteSpace(m.ExtensionReason)) ModelState.AddModelError(nameof(m.ExtensionReason), "Per la proroga indicare data di comunicazione e motivazione.");
        if (m.ExtensionNotifiedOn is DateOnly ext && (ext < received || ext > today || ext > received.AddMonths(1))) ModelState.AddModelError(nameof(m.ExtensionNotifiedOn), "Comunicazione entro il termine ordinario, non nel futuro.");
        if (m.Status == "Chiusa")
        {
            if (m.CompletedOn is not DateOnly done || done < received || done > today || (m.ExtensionNotifiedOn is DateOnly e && done < e)) ModelState.AddModelError(nameof(m.CompletedOn), "Data di chiusura non valida.");
            if (string.IsNullOrWhiteSpace(m.Outcome)) ModelState.AddModelError(nameof(m.Outcome), "Indicare l'esito sintetico.");
        }
        else if (m.CompletedOn.HasValue || !string.IsNullOrWhiteSpace(m.Outcome)) ModelState.AddModelError(nameof(m.Status), "Data di chiusura ed esito si inseriscono solo per richieste chiuse.");
    }

    private static void Copy(PrivacyRequestForm m, PrivacyRequest row)
    {
        row.Type = m.Type; row.Reference = m.Reference.Trim(); row.ReceivedOn = m.ReceivedOn!.Value;
        row.Status = m.Status; row.ExtensionNotifiedOn = m.ExtensionNotifiedOn; row.ExtensionReason = m.ExtensionReason?.Trim();
        row.CompletedOn = m.CompletedOn; row.Outcome = m.Outcome?.Trim();
    }
}
