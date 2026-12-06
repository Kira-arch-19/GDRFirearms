using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Enums;
using GDRFireArms.Infrastructure.Pdf;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GDRFireArms.Web.Areas.Admin.Controllers;
[Area("Admin"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CustomerArchiveController(ApplicationDbContext db, ILogger<CustomerArchiveController> logger) : Controller
{
    private static readonly string[] Categories = ["Deposito Pulizia/Riparazione", "Ritiro", "Vendita armi", "Vendita munizioni", "Vendita polvere", "Vendita artifici", "Vendita caricatori", "Vendita libera"];
    private static readonly string[] Products = ["Arma Lunga", "Arma Corta", "Munizioni", "Polvere da lancio", "Caricatore maggiorato", "Artifici", "Punta e Taglio"];
    private static readonly string[] Types = ["Comune", "Sportiva", "Caccia", "Libera vendita <7.5 J"];
    private static DateOnly Today() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome")));
    private async Task<List<CustomerDocument>> Prepare(Customer customer, CancellationToken ct)
    {
        ViewBag.CustomerName = customer.FullName;
        ViewBag.Categories = Categories; ViewBag.Products = Products; ViewBag.Types = Types;
        var docs = await db.CustomerDocuments.AsNoTracking().Where(d=>d.CustomerId==customer.Id).OrderBy(d=>d.Type).ThenByDescending(d=>d.IssueDate).ToListAsync(ct);
        ViewBag.Documents = docs;
        return docs;
    }
    [HttpGet]
    public async Task<IActionResult> Create(Guid customerId, CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==customerId,ct);
        if(customer is null) return NotFound();
        await Prepare(customer,ct);
        return View(new CustomerArchiveForm { CustomerId=customerId, OperationDate=Today() });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerArchiveForm model, CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==model.CustomerId,ct);
        if(customer is null) return NotFound();
        var docs = (await Prepare(customer,ct)).ToDictionary(x=>x.Id);
        if(!model.OperationDate.HasValue || model.OperationDate.Value == default || model.OperationDate.Value>Today()) ModelState.AddModelError("", "Inserisci una data di operazione non futura.");
        if(model.Rows.Count is <1 or >20) { ModelState.AddModelError("", "Inserisci da 1 a 20 righe."); if(model.Rows.Count==0) model.Rows.Add(new()); return View(model); }
        var quantities = new List<decimal>();
        for(int i=0;i<model.Rows.Count;i++)
        {
            var r=model.Rows[i]; var prefix=$"Riga {i+1}: ";
            if(!Categories.Contains(r.Category) || !Products.Contains(r.Product)) ModelState.AddModelError("",prefix+"categoria o prodotto non valido.");
            // Fields hidden in the browser must not be accepted as unrelated data.
            var suppliedFields = new (string Name, bool Present)[]
            {
                (nameof(r.ProductType), !string.IsNullOrWhiteSpace(r.ProductType)),
                (nameof(r.Brand), !string.IsNullOrWhiteSpace(r.Brand)),
                (nameof(r.Model), !string.IsNullOrWhiteSpace(r.Model)),
                (nameof(r.Caliber), !string.IsNullOrWhiteSpace(r.Caliber)),
                (nameof(r.SerialNumber), !string.IsNullOrWhiteSpace(r.SerialNumber)),
                (nameof(r.RoundCount), r.RoundCount.HasValue)
            };
            if(suppliedFields.Any(f => f.Present && !ArchiveProductFields.Allows(r.Product, f.Name)))
                ModelState.AddModelError("", prefix + "Sono presenti campi non pertinenti al prodotto. Controlla la riga e riprova.");
            if(!string.IsNullOrEmpty(r.ProductType) && !Types.Contains(r.ProductType)) ModelState.AddModelError("",prefix+"tipologia non valida.");
            if(!decimal.TryParse((r.Quantity??"").Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var quantity) || quantity<=0 || quantity>999999999 || decimal.Round(quantity,3)!=quantity)
                ModelState.AddModelError("",prefix+"quantità positiva, massimo tre decimali.");
            if(ArchiveProductFields.Unit(r.Product)=="pz" && decimal.Truncate(quantity)!=quantity) ModelState.AddModelError("",prefix+"per i pezzi inserire un numero intero.");
            if(r.DocumentIds.Count>20 || r.DocumentIds.Any(id=>!docs.ContainsKey(id))) ModelState.AddModelError("",prefix+"documenti non appartenenti al cliente o troppi documenti.");
            quantities.Add(quantity);
        }
        if(!ModelState.IsValid) return View(model);
        if(!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var userId)) return Forbid();
        var batch=new CustomerArchiveBatch{CustomerId=customer.Id,RecordedByUserId=userId,OperationDate=model.OperationDate!.Value};
        var records=new List<(CustomerOperation Operation,CustomerOperationDetail Detail)>();
        for(int i=0;i<model.Rows.Count;i++)
        {
            var r=model.Rows[i];
            var op=new CustomerOperation{CustomerId=customer.Id,Category=r.Category,OperationDate=batch.OperationDate,RecordedByUserId=userId};
            op.Reference=$"OP-{op.Id:N}";
            var snapshots=r.DocumentIds.Distinct().Select(id=>docs[id]).Select(d=>new ArchiveDocumentSnapshot(d.Id,DocumentTypeCatalog.GetName(d.Type),d.DocumentNumber,d.IssuedBy,d.IssueDate,d.ExpirationDate)).ToList();
            var detail=new CustomerOperationDetail{CustomerOperationId=op.Id,BatchId=batch.Id,Position=i+1,Product=r.Product,ProductType=Clean(r.ProductType),Brand=Clean(r.Brand),Model=Clean(r.Model),Caliber=Clean(r.Caliber),SerialNumber=Clean(r.SerialNumber),Quantity=quantities[i],Unit=ArchiveProductFields.Unit(r.Product),RoundCount=r.RoundCount,DocumentsJson=JsonSerializer.Serialize(snapshots)};
            records.Add((op,detail));
        }
        try
        {
            batch.PdfContent=GDRFireArms.Infrastructure.Security.GdrVault.Seal(CustomerArchiveReport.Generate(customer,batch,records), "archive:" + batch.Id.ToString("N"));
            db.Set<CustomerArchiveBatch>().Add(batch);
            db.CustomerOperations.AddRange(records.Select(x=>x.Operation));
            db.Set<CustomerOperationDetail>().AddRange(records.Select(x=>x.Detail));
            await db.SaveChangesAsync(ct);
        }
        catch(Exception ex) when(ex is not OperationCanceledException)
        {
            logger.LogError("Archivio non confermato {BatchId}: {ErrorType}",batch.Id,ex.GetType().Name);
            db.ChangeTracker.Clear(); ModelState.AddModelError("", "Registrazione non confermata: controlla lo storico prima di riprovare."); return View(model);
        }
        TempData["Success"]="Registrazione archiviata e PDF conservato.";
        return RedirectToAction(nameof(Details),new {id=records[0].Operation.Id});
    }
    [HttpGet]
    public async Task<IActionResult> Details(Guid id,CancellationToken ct)
    {
        var op=await db.CustomerOperations.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id,ct);
        if(op is null) return NotFound();
        var customer=await db.Customers.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==op.CustomerId,ct);
        if(customer is null) return NotFound();
        var detail=await db.Set<CustomerOperationDetail>().AsNoTracking().FirstOrDefaultAsync(x=>x.CustomerOperationId==id,ct);
        var documents=detail is null?new List<ArchiveDocumentSnapshot>():JsonSerializer.Deserialize<List<ArchiveDocumentSnapshot>>(detail.DocumentsJson)??[];
        ViewBag.OperationRevisions = await db.Set<CustomerOperationRevision>().AsNoTracking()
            .Where(x => x.OperationId == id).OrderByDescending(x => x.Version).ToListAsync(ct);
        return View(new CustomerArchiveDetails(customer,op,detail,documents));
    }
    [HttpGet]
    public async Task<IActionResult> Print(Guid id,CancellationToken ct, bool original = false)
    {
        var pdf=await db.Set<CustomerArchiveBatch>().AsNoTracking().Where(b=>b.Id==id&&db.Customers.Any(c=>c.Id==b.CustomerId)).Select(b=>original ? b.PdfContent : (b.LayoutPdfContent ?? b.PdfContent)).FirstOrDefaultAsync(ct);
        if(pdf is null || pdf.Length==0)return NotFound();
        Response.Headers["X-Content-Type-Options"]="nosniff";
        Response.Headers["Content-Disposition"]=$"inline; filename=archivio-{id:N}.pdf";
        return File(GDRFireArms.Infrastructure.Security.GdrVault.Open(pdf, "archive:" + id.ToString("N")), "application/pdf");
    }
    private static string Clean(string? value)=>value?.Trim()??"";
}
