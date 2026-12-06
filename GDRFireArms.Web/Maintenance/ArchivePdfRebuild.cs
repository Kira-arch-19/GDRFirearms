using System.Data;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Pdf;
using GDRFireArms.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GDRFireArms.Web.Maintenance;

public static class ArchivePdfRebuild
{
    public static async Task<int> RunAsync(IServiceProvider services, bool apply)
    {
        List<Guid> ids;
        await using (var scope = services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            ids = await db.Set<CustomerArchiveBatch>().AsNoTracking()
                // GDR: refresh existing layout copies
                .OrderBy(x => x.CreatedAt).Select(x => x.Id).ToListAsync();
        }
        var rebuilt = 0;
        var skipped = 0;
        var failed = 0;
        Console.WriteLine($"Modalita: {(apply ? "APPLICA" : "ANTEPRIMA")} - registrazioni da esaminare: {ids.Count}");
        foreach (var id in ids)
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AuditActorName = "Sistema - rigenerazione PDF";
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var batch = await db.Set<CustomerArchiveBatch>().SingleOrDefaultAsync(x => x.Id == id);
                if (batch is null || batch.PdfContent.Length == 0)
                {
                    skipped++; Console.WriteLine($"{id:N}: originale assente."); continue;
                }
                var customer = await db.Customers.IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(c => c.Id == batch.CustomerId);
                // The old schema stores document snapshots but not customer snapshots.
                // Do not re-create historical personal data from a changed profile.
                if (customer is null || customer.IsDeleted || customer.CreatedAt > batch.CreatedAt ||
                    (customer.UpdatedAt.HasValue && customer.UpdatedAt.Value > batch.CreatedAt))
                {
                    skipped++; Console.WriteLine($"{id:N}: anagrafica modificata o non disponibile; originale conservato."); continue;
                }
                var details = await db.Set<CustomerOperationDetail>().AsNoTracking()
                    .Where(x => x.BatchId == id).OrderBy(x => x.Position).ToListAsync();
                if (details.Count == 0)
                {
                    skipped++; Console.WriteLine($"{id:N}: dettagli storici assenti; originale conservato."); continue;
                }
                var opIds = details.Select(x => x.CustomerOperationId).ToArray();
                var operations = await db.CustomerOperations.AsNoTracking().Where(x => opIds.Contains(x.Id)).ToListAsync();
                if (operations.Count != details.Count || operations.Any(x => x.CustomerId != batch.CustomerId ||
                    (x.UpdatedAt.HasValue && x.UpdatedAt.Value > x.CreatedAt)))
                {
                    skipped++; Console.WriteLine($"{id:N}: dati storici non coerenti; originale conservato."); continue;
                }
                if (await db.Set<CustomerOperationRevision>().AsNoTracking().AnyAsync(x => opIds.Contains(x.OperationId)))
                {
                    skipped++; Console.WriteLine($"{id:N}: registrazione rettificata o annullata; originale conservato."); continue;
                }
                var byId = operations.ToDictionary(x => x.Id);
                var rows = details.Select(d => (Operation: byId[d.CustomerOperationId], Detail: d)).ToArray();
                // Existing generator reads stored document snapshots and original registration timestamp.
                var pdf = CustomerArchiveReport.Generate(customer, batch, rows);
                if (pdf.Length < 5 || System.Text.Encoding.ASCII.GetString(pdf, 0, 5) != "%PDF-")
                    throw new InvalidDataException("Output PDF non valido.");
                if (apply)
                {
                    batch.LayoutPdfContent = GDRFireArms.Infrastructure.Security.GdrVault.Seal(pdf, "archive:" + batch.Id.ToString("N"));
                    batch.LayoutPdfGeneratedAt = DateTime.UtcNow;
                    await db.SaveChangesAsync(); // Existing EF audit, same transaction.
                    await tx.CommitAsync();
                }
                rebuilt++;
                Console.WriteLine($"{id:N}: {(apply ? "rigenerato" : "rigenerabile")}.");
            }
            catch (Exception ex)
            {
                failed++;
                Console.Error.WriteLine($"{id:N}: errore {ex.GetType().Name}; verificare prima di riprovare.");
            }
        }
        Console.WriteLine($"{(apply ? "Rigenerati" : "Rigenerabili")}: {rebuilt} | Saltati: {skipped} | Errori: {failed}");
        return failed == 0 ? 0 : 1;
    }
}