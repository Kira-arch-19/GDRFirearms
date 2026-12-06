using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using GDRFireArms.Application.Interfaces;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuditLogsController(ApplicationDbContext db, IDataProtectionProvider protection,
    IFileStorageService storage, UserManager<ApplicationUser> users, ILogger<AuditLogsController> logger) : Controller
{
    // All columns use explicit, compatible PostgreSQL types in this read-only union.
    private const string RegisterSql = """
        SELECT e."Id", e."CreatedAt", e."ActorName"::text AS "ActorName",
               e."Category"::text AS "Category", e."EntityName"::text AS "EntityName",
               e."TargetId", e."Action"::text AS "Action", 'Salvataggio DB'::text AS "Source",
               NULL::integer AS "StatusCode",
               (e."UndoKind" IS NOT NULL AND e."TargetId" IS NOT NULL AND NOT EXISTS
                   (SELECT 1 FROM "AdministrativeAuditEvents" n WHERE n."EntityName" = e."EntityName"
                     AND n."TargetId" = e."TargetId" AND (n."CreatedAt", n."Id") > (e."CreatedAt", e."Id"))
                   AND NOT EXISTS (SELECT 1 FROM "AdministrativeAuditEvents" n WHERE n."RevertsId" = e."Id")) AS "CanUndo",
               EXISTS (SELECT 1 FROM "AdministrativeAuditEvents" n WHERE n."RevertsId" = e."Id") AS "WasUndone"
        FROM "AdministrativeAuditEvents" e
        UNION ALL
        SELECT a."Id", a."CreatedAt", a."UserName"::text AS "ActorName",
               CASE WHEN a."Controller" IN ('Customer','CustomerProfile','CustomerEnrollment') THEN 'Anagrafiche'
                    WHEN a."Controller" = 'CustomerDocuments' THEN 'Documenti'
                    WHEN a."Controller" IN ('CustomerDocumentAttachments','CompanyAttachments') THEN 'Allegati'
                    WHEN a."Controller" IN ('Users','Session','AuditLogs') THEN 'Utenti e sicurezza'
                    WHEN a."Controller" IN ('CustomerArchive','CustomerOperations','Reports') THEN 'Archivio storico'
                    ELSE 'Sistema' END::text AS "Category",
               a."Controller"::text AS "EntityName", NULL::uuid AS "TargetId", a."Action"::text AS "Action",
               'Richiesta HTTP'::text AS "Source", a."StatusCode", FALSE AS "CanUndo", FALSE AS "WasUndone"
        FROM "AuditLogs" a
        UNION ALL
        SELECT h."Id", h."OccurredAt" AS "CreatedAt", 'Non registrato'::text AS "ActorName",
               'Anagrafiche'::text AS "Category", 'Customer'::text AS "EntityName", h."CustomerId" AS "TargetId",
               h."Action"::text AS "Action", 'Audit precedente'::text AS "Source",
               NULL::integer AS "StatusCode", FALSE AS "CanUndo", FALSE AS "WasUndone"
        FROM "CustomerActivities" h
        """;

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? category, string? operation,
        string? source, DateOnly? from, DateOnly? to, Guid? target, int page = 1, int pageSize = 25,
        CancellationToken ct = default)
    {
        search = (search ?? "").Trim(); if (search.Length > 120) search = search[..120];
        category = (category ?? "").Trim(); operation = (operation ?? "").Trim(); source = (source ?? "").Trim();
        if (pageSize is not (10 or 25 or 50 or 100)) pageSize = 25;
        var all = db.Database.SqlQueryRaw<AuditListRow>(RegisterSql);
        var categories = await all.Select(x => x.Category).Distinct().OrderBy(x => x).ToListAsync(ct);
        var actions = await all.Select(x => x.Action).Distinct().OrderBy(x => x).ToListAsync(ct);
        var q = all;
        if (search.Length > 0)
        {
            var term = search.ToLowerInvariant();
            if (Guid.TryParse(search, out var guid)) q = q.Where(x => x.TargetId == guid || x.Id == guid);
            else q = q.Where(x => x.ActorName.ToLower().Contains(term) || x.Category.ToLower().Contains(term)
                || x.Action.ToLower().Contains(term) || x.EntityName.ToLower().Contains(term));
        }
        if (category.Length > 0) q = q.Where(x => x.Category == category);
        if (operation.Length > 0) q = q.Where(x => x.Action == operation);
        if (source.Length > 0) q = q.Where(x => x.Source == source);
        if (target.HasValue) q = q.Where(x => x.TargetId == target);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome");
        if (from.HasValue && to.HasValue && from > to) ModelState.AddModelError("", "Intervallo date non valido.");
        if (from.HasValue && from.Value.Year > 1)
        {
            var start = TimeZoneInfo.ConvertTimeToUtc(from.Value.ToDateTime(TimeOnly.MinValue), zone);
            q = q.Where(x => x.CreatedAt >= start);
        }
        if (to.HasValue && to.Value < DateOnly.MaxValue && to.Value.Year > 1)
        {
            var end = TimeZoneInfo.ConvertTimeToUtc(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), zone);
            q = q.Where(x => x.CreatedAt < end);
        }
        var total = await q.CountAsync(ct);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
        var rows = await q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return View(new AdministrativeAuditListViewModel { Rows = rows, Categories = categories, Actions = actions,
            Search = search, Category = category, Action = operation, Source = source, From = from, To = to,
            Target = target, Page = page, PageSize = pageSize, Total = total });
    }

    private async Task<AdministrativeAuditEvent?> FindUndo(Guid id, CancellationToken ct)
    {
        var e = await db.AdministrativeAuditEvents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e?.UndoKind is null || !e.TargetId.HasValue) return null;
        if (await db.AdministrativeAuditEvents.AnyAsync(x => x.RevertsId == e.Id, ct)) return null;
        var latest = await db.AdministrativeAuditEvents.AsNoTracking().Where(x => x.EntityName == e.EntityName && x.TargetId == e.TargetId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Select(x => x.Id).FirstOrDefaultAsync(ct);
        return latest == e.Id ? e : null;
    }

    private T Unprotect<T>(string? value) where T : class
    {
        if (value is null) throw new InvalidOperationException("Versione non disponibile.");
        var protector = protection.CreateProtector(AdministrativeAuditRecorder.ProtectionPurpose);
        return JsonSerializer.Deserialize<T>(protector.Unprotect(value)) ?? throw new InvalidOperationException("Versione non valida.");
    }
    private static string Show(object? value) => value switch { null => "—", DateOnly d => d.ToString("dd/MM/yyyy"),
        bool b => b ? "Sì" : "No", _ => value.ToString() ?? "—" };
    private static void AddDiff(List<AuditUndoField> fields, string label, object? before, object? after)
    {
        if (!Equals(before, after)) fields.Add(new AuditUndoField(label, Show(before), Show(after)));
    }

    [HttpGet]
    public async Task<IActionResult> ReviewUndo(Guid id, CancellationToken ct)
    {
        var e = await FindUndo(id, ct);
        if (e is null) { TempData["Error"] = "Ripristino non disponibile o già superato da una modifica successiva."; return RedirectToAction(nameof(Index)); }
        var fields = new List<AuditUndoField>();
        try
        {
            if (e.UndoKind == "Customer")
            {
                var b = Unprotect<CustomerAuditState>(e.BeforeProtected); var a = Unprotect<CustomerAuditState>(e.AfterProtected);
                AddDiff(fields, "Nome", b.FirstName, a.FirstName); AddDiff(fields, "Cognome", b.LastName, a.LastName);
                AddDiff(fields, "Telefono", b.PhoneNumber, a.PhoneNumber); AddDiff(fields, "Luogo di nascita", b.BirthPlace, a.BirthPlace);
                AddDiff(fields, "Data di nascita", b.BirthDate, a.BirthDate); AddDiff(fields, "Residenza", b.ResidenceCity, a.ResidenceCity);
                AddDiff(fields, "Indirizzo", b.Address, a.Address); AddDiff(fields, "Attivo", b.IsActive, a.IsActive);
                AddDiff(fields, "Archiviato", b.IsDeleted, a.IsDeleted);
            }
            else if (e.UndoKind == "Document")
            {
                var b = Unprotect<DocumentAuditState>(e.BeforeProtected); var a = Unprotect<DocumentAuditState>(e.AfterProtected);
                AddDiff(fields, "Tipologia", b.Type, a.Type); AddDiff(fields, "Numero", b.DocumentNumber, a.DocumentNumber);
                AddDiff(fields, "Ente di rilascio", b.IssuedBy, a.IssuedBy); AddDiff(fields, "Rilascio", b.IssueDate, a.IssueDate);
                AddDiff(fields, "Scadenza", b.ExpirationDate, a.ExpirationDate);
            }
            else if (e.UndoKind == "UserName")
            {
                var account = await users.FindByIdAsync(e.TargetId!.Value.ToString());
                if (account is null || (await users.IsInRoleAsync(account, "Admin") && users.GetUserId(User) != account.Id.ToString())) return Forbid();
                var b = Unprotect<UserNameAuditState>(e.BeforeProtected); var a = Unprotect<UserNameAuditState>(e.AfterProtected);
                AddDiff(fields, "Nome", b.FirstName, a.FirstName); AddDiff(fields, "Cognome", b.LastName, a.LastName);
            }
            else if (e.UndoKind == "Attachment") AddDiff(fields, "Allegato archiviato", false, true);
            else return BadRequest();
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or InvalidOperationException)
        { TempData["Error"] = "Versione precedente non leggibile. Verificare le chiavi di protezione dei dati."; return RedirectToAction(nameof(Index)); }
        return View(new AuditUndoViewModel(e.Id, e.TargetId!.Value, e.Category, e.Action, e.ActorName, e.CreatedAt, fields));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Undo(Guid id, CancellationToken ct)
    {
        try
        {
            // Atomic restore + new audit event. A unique RevertsId blocks double undo.
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var e = await FindUndo(id, ct);
            if (e is null) { TempData["Error"] = "Ripristino non disponibile."; return RedirectToAction(nameof(Index)); }
            var target = e.TargetId!.Value;
            db.AuditRevertsId = e.Id; db.AuditRevertsTargetId = target; db.AuditRevertsEntity = e.EntityName;
            if (e.UndoKind == "Customer")
            {
                var before = Unprotect<CustomerAuditState>(e.BeforeProtected);
                var after = Unprotect<CustomerAuditState>(e.AfterProtected);
                var customer = await db.Customers.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == target, ct);
                if (customer is null || before.IsDeleted || CustomerAuditState.Read(db.Entry(customer).CurrentValues) != after)
                    throw new InvalidOperationException("Anagrafica cambiata.");
                customer.Update(before.FirstName, before.LastName, before.PhoneNumber);
                customer.UpdatePersonalDetails(before.BirthPlace, before.BirthDate, before.ResidenceCity, before.Address);
                customer.RestoreAdministrativeState(before.IsActive);
            }
            else if (e.UndoKind == "Document")
            {
                var before = Unprotect<DocumentAuditState>(e.BeforeProtected); var after = Unprotect<DocumentAuditState>(e.AfterProtected);
                var doc = await db.CustomerDocuments.FirstOrDefaultAsync(x => x.Id == target, ct);
                if (doc is null || before.CustomerId != after.CustomerId || !DocumentAuditState.IsOrdinary(before.Type) || !DocumentAuditState.IsOrdinary(after.Type)
                    || DocumentAuditState.Read(db.Entry(doc).CurrentValues) != after || !await db.Customers.AnyAsync(x => x.Id == doc.CustomerId, ct))
                    throw new InvalidOperationException("Documento cambiato o cliente non disponibile.");
                if (await db.CustomerDocuments.AnyAsync(x => x.Id != target && x.CustomerId == doc.CustomerId && x.Type == before.Type && x.DocumentNumber.ToUpper() == before.DocumentNumber.ToUpper(), ct))
                    throw new InvalidOperationException("Documento duplicato.");
                doc.Type = before.Type; doc.DocumentNumber = before.DocumentNumber; doc.IssuedBy = before.IssuedBy;
                doc.IssueDate = before.IssueDate; doc.ExpirationDate = before.ExpirationDate;
            }
            else if (e.UndoKind == "UserName")
            {
                var account = await users.FindByIdAsync(target.ToString());
                if (account is null || (await users.IsInRoleAsync(account, "Admin") && users.GetUserId(User) != account.Id.ToString())) return Forbid();
                var before = Unprotect<UserNameAuditState>(e.BeforeProtected); var after = Unprotect<UserNameAuditState>(e.AfterProtected);
                if (UserNameAuditState.Read(db.Entry(account).CurrentValues) != after) throw new InvalidOperationException("Account cambiato.");
                account.FirstName = before.FirstName; account.LastName = before.LastName;
                if (!(await users.UpdateAsync(account)).Succeeded) throw new InvalidOperationException("Ripristino account non riuscito.");
            }
            else if (e.UndoKind == "Attachment")
            {
                var attachment = await db.CustomerDocumentAttachments.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == target, ct);
                if (attachment is null || !attachment.IsDeleted || !storage.Exists(attachment.StoredFileName)
                    || !await db.CustomerDocuments.AnyAsync(d => d.Id == attachment.CustomerDocumentId && db.Customers.Any(c => c.Id == d.CustomerId), ct))
                    throw new InvalidOperationException("Allegato o cliente non disponibile.");
                attachment.SetDeleted(false);
            }
            else return BadRequest();
            await db.SaveChangesAsync(ct);
            if (!await db.AdministrativeAuditEvents.AnyAsync(x => x.RevertsId == e.Id, ct))
                throw new InvalidOperationException("Evento di ripristino non registrato.");
            await tx.CommitAsync(ct);
            TempData["Success"] = "Operazione annullata. Il ripristino è stato registrato senza cancellare lo storico.";
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            logger.LogWarning("Ripristino non confermato per audit {AuditId}: {ErrorType}", id, ex.GetType().Name);
            TempData["Error"] = "Ripristino non confermato: dati cambiati, allegato o chiavi mancanti, oppure conflitto. Ricaricare il registro prima di riprovare.";
        }
        return RedirectToAction(nameof(Index));
    }
}
