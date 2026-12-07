using GDRFireArms.Application.Interfaces;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Enums;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GDRFireArms.Web.Areas.Admin.Controllers;
[Area("Admin"), Authorize(Roles="Admin")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class CustomerDocumentsController(ApplicationDbContext db,IFileStorageService storage,ILogger<CustomerDocumentsController> logger):Controller
{
    private IQueryable<CustomerDocument> Documents()=>db.CustomerDocuments.Where(x=>db.Customers.Any(c=>c.Id==x.CustomerId));
    [HttpGet]
    public async Task<IActionResult> Index(Guid customerId,CancellationToken ct)
    {
        var customer=await db.Customers.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==customerId,ct);
        if(customer is null)return NotFound();
        ViewBag.CustomerId=customer.Id; ViewBag.CustomerName=customer.FullName;
        return View(await Documents().AsNoTracking().Where(x=>x.CustomerId==customerId).OrderByDescending(x=>x.IssueDate).ToListAsync(ct));
    }
    [HttpGet]
    public async Task<IActionResult> Create(Guid customerId,CancellationToken ct)
    {
        if(!await db.Customers.AnyAsync(x=>x.Id==customerId,ct))return NotFound();
        return View(new CustomerDocumentViewModel{CustomerId=customerId,Type=DocumentType.IdentityCard});
    }
    [HttpPost,ValidateAntiForgeryToken]
    [RequestSizeLimit(55L*1024*1024)]
    [RequestFormLimits(MultipartBodyLengthLimit=55L*1024*1024)]
    public async Task<IActionResult> Create(CustomerDocumentViewModel model,List<IFormFile>? files,bool returnJson,CancellationToken ct)
    {
        if(!await db.Customers.AnyAsync(x=>x.Id==model.CustomerId,ct))return NotFound();
        if(!DocumentTypeCatalog.IsRegistrable(model.Type))ModelState.AddModelError(nameof(model.Type),"Tipologia non registrabile.");
        ValidateDates(model);
        files??=[];
        if(files.Count>5||files.Any(f=>f.Length<=0||f.Length>10L*1024*1024))ModelState.AddModelError("", "Massimo cinque allegati da 10 MB ciascuno.");
        if(ModelState.IsValid&&!string.IsNullOrWhiteSpace(model.DocumentNumber)&&await Documents().AnyAsync(x=>x.CustomerId==model.CustomerId&&x.Type==model.Type&&x.DocumentNumber.ToUpper()==(model.DocumentNumber ?? "").Trim().ToUpper(),ct))ModelState.AddModelError("", "Documento già presente.");
        if(!ModelState.IsValid)return Failed(model,returnJson);
        var doc=new CustomerDocument{CustomerId=model.CustomerId,Type=model.Type,DocumentNumber=(model.DocumentNumber ?? "").Trim(),IssuedBy=model.IssuedBy.Trim(),IssueDate=model.IssueDate,ExpirationDate=model.ExpirationDate};
        var attachments=new List<CustomerDocumentAttachment>(); var staged=new List<string>();
        try{
            foreach(var file in files){using var stream=file.OpenReadStream();var s=await storage.SaveAsync(stream,file.FileName,ct);staged.Add(s.StoredFileName);attachments.Add(new CustomerDocumentAttachment{CustomerDocumentId=doc.Id,OriginalFileName=s.OriginalFileName,StoredFileName=s.StoredFileName,ContentType=s.ContentType,Size=s.Size});}
        }catch(OperationCanceledException){Cleanup(staged);throw;}catch(Exception ex){Cleanup(staged);logger.LogWarning("Caricamento non riuscito: {ErrorType}",ex.GetType().Name);ModelState.AddModelError("", "Allegati non accettati. Controlla formato, dimensione e ClamAV.");return Failed(model,returnJson);}
        db.CustomerDocuments.Add(doc);db.CustomerDocumentAttachments.AddRange(attachments);
        try{await db.SaveChangesAsync(ct);}catch(Exception ex){logger.LogError("Esito database non verificato per documento {DocumentId}: {ErrorType}",doc.Id,ex.GetType().Name);db.ChangeTracker.Clear();ModelState.AddModelError("", "Salvataggio non confermato. Controlla l'archivio prima di riprovare.");return Failed(model,returnJson);}
        if(returnJson)return Json(new{id=doc.Id,label=DocumentTypeCatalog.GetName(doc.Type)+" — "+doc.DocumentNumber});
        TempData["Success"]="Documento e allegati salvati.";
        return RedirectToAction("Details","CustomerProfile",new{id=doc.CustomerId});
    }
    [HttpGet]
    public async Task<IActionResult> Edit(Guid id,CancellationToken ct)
    {
        var doc=await Documents().AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id,ct);if(doc is null)return NotFound();
        return View(new CustomerDocumentViewModel{Id=doc.Id,CustomerId=doc.CustomerId,Type=doc.Type,DocumentNumber=doc.DocumentNumber,IssuedBy=doc.IssuedBy,IssueDate=doc.IssueDate,ExpirationDate=doc.ExpirationDate});
    }
    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CustomerDocumentViewModel model,CancellationToken ct)
    {
        var doc=await Documents().FirstOrDefaultAsync(x=>x.Id==model.Id,ct);if(doc is null)return NotFound();if(doc.CustomerId!=model.CustomerId)return BadRequest();
        if(!DocumentTypeCatalog.IsRegistrable(model.Type)&&model.Type!=doc.Type)ModelState.AddModelError(nameof(model.Type),"Tipologia non valida.");
        ValidateDates(model);if(!ModelState.IsValid)return View(model);
        doc.Type=model.Type;doc.DocumentNumber=(model.DocumentNumber ?? "").Trim();doc.IssuedBy=model.IssuedBy.Trim();doc.IssueDate=model.IssueDate;doc.ExpirationDate=model.ExpirationDate;
        await db.SaveChangesAsync(ct);TempData["Success"]="Documento aggiornato.";
        return RedirectToAction("Details","CustomerProfile",new{id=doc.CustomerId});
    }
    private void ValidateDates(CustomerDocumentViewModel model)
    {

        // GDR: declaration form validation
        model.DocumentNumber = (model.DocumentNumber ?? "").Trim();
        if (model.Type == DocumentType.Declaration)
        {
            model.ExpirationDate = null;
            ModelState.Remove(nameof(model.ExpirationDate));
        }
        else if (string.IsNullOrWhiteSpace(model.DocumentNumber))
            ModelState.AddModelError(nameof(model.DocumentNumber), "Numero documento obbligatorio.");

        var today=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome")));
        if(model.IssueDate==default||model.IssueDate>today)ModelState.AddModelError(nameof(model.IssueDate),"Data di rilascio non valida.");
        if(model.ExpirationDate.HasValue&&model.ExpirationDate.Value<model.IssueDate)ModelState.AddModelError(nameof(model.ExpirationDate),"Scadenza precedente al rilascio.");
    }
    private IActionResult Failed(CustomerDocumentViewModel model,bool json)
    {
        if(json)return BadRequest(new{message="Dati o allegati non validi.",errors=ModelState.Values.SelectMany(x=>x.Errors).Select(x=>string.IsNullOrEmpty(x.ErrorMessage)?"Campo non valido.":x.ErrorMessage).ToArray()});
        ModelState.AddModelError("", "Seleziona nuovamente gli eventuali allegati.");return View("Create",model);
    }
    private void Cleanup(IEnumerable<string> names){foreach(var n in names){try{storage.Delete(n);}catch(Exception ex){logger.LogError("Pulizia file non riuscita {FileId}: {ErrorType}",n,ex.GetType().Name);}}}
}
