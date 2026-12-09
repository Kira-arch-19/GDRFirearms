using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Enums;
using GDRFireArms.Infrastructure.Pdf;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GDRFireArms.Web.Maintenance;

// Synthetic historical-archive fixture, never a real declaration or transaction.
internal static class GdrDemoSeed
{
    private const string Prefix = "DEMO-GDR-";
    private const string FirstName = "Mario";
    private const string LastName = "COLLAUDO - FACSIMILE NON VALIDO";

    public static async Task<int> RunAsync(IServiceProvider services, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment() || GDRFireArms.Web.Security.GdrProduction.IsContainer)
        {
            Console.Error.WriteLine("Seed consentito esclusivamente in Development locale.");
            return 2;
        }
        try
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var cs = new NpgsqlConnectionStringBuilder(db.Database.GetDbConnection().ConnectionString);
            if (!(cs.Host is "localhost" or "127.0.0.1" or "::1") ||
                cs.Port != 5434 || cs.Database != "gdrfirearms" || cs.Username != "gdradmin")
            {
                Console.Error.WriteLine("Seed bloccato: richiesto il database locale di sviluppo gdrfirearms (porta 5434, utente gdradmin).");
                return 2;
            }
            if ((await db.Database.GetPendingMigrationsAsync()).Any())
            {
                Console.Error.WriteLine("Migrazioni pendenti. Nessuna scrittura eseguita.");
                return 2;
            }
            GdrVault.SelfTest();
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // Include soft-deleted customers: do not create a replacement fixture after deletion.
            if (await db.Customers.IgnoreQueryFilters().AnyAsync(c => c.FirstName == FirstName && c.LastName == LastName) ||
                await db.CustomerOperations.AnyAsync(o => o.Reference.StartsWith(Prefix)))
            {
                Console.WriteLine("Collaudo gia presente. Nessun duplicato creato.");
                return 0;
            }

            db.AuditActorName = "Sistema - collaudo sintetico";
            db.AuditActorId = null;
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,
                TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome")));
            var customer = new Customer(FirstName, LastName, "0000000000");
            customer.UpdatePersonalDetails("Comune di prova", new DateOnly(1980, 1, 1), "Comune di prova", "Via Collaudo 1 - FACSIMILE");
            var docs = DocumentTypeCatalog.RegistrationTypes.Select((type, i) => new CustomerDocument
            {
                CustomerId = customer.Id,
                Type = type,
                DocumentNumber = $"TEST-{i + 1:000}-NON-VALIDO",
                IssuedBy = "Ente fittizio di collaudo - NON VALIDO",
                IssueDate = today.AddDays(-30),
                ExpirationDate = type == DocumentType.Declaration ? null : today.AddYears(1)
            }).ToArray();
            // Every document type is present in the snapshots; repetition exercises PDF deduplication.
            // Associations are arbitrary test fixtures, not a determination of required documents.
            var snapshots = docs.Select(d => new ArchiveDocumentSnapshot(d.Id,
                DocumentTypeCatalog.GetName(d.Type), d.DocumentNumber, d.IssuedBy, d.IssueDate, d.ExpirationDate)).ToArray();
            var allDocuments = JsonSerializer.Serialize(snapshots);
            var batch = new CustomerArchiveBatch { CustomerId = customer.Id, RecordedByUserId = Guid.Empty, OperationDate = today };
            var cases = new (string Category, string Product, string Type, decimal Quantity)[]
            {
                ("Vendita armi", "Arma Lunga", "Comune", 1m),
                ("Vendita armi", "Arma Corta", "Sportiva", 2m),
                ("Vendita armi", "Arma Lunga", "Caccia", 1m),
                ("Vendita munizioni", "Munizioni", "", 1m),
                ("Vendita munizioni", "Munizioni", "", 2m),
                ("Vendita polvere", "Polvere da lancio", "", 0.123m),
                ("Vendita artifici", "Artifici", "", 1m),
                ("Vendita artifici", "Artifici", "", 2m),
                ("Vendita caricatori", "Caricatore maggiorato", "", 1m),
                ("Vendita caricatori", "Caricatore maggiorato", "", 2m),
                ("Vendita libera", "Arma Lunga", "Libera vendita <7.5 J", 1m),
                ("Vendita libera", "Punta e Taglio", "", 1m),
                ("Vendita libera", "Punta e Taglio", "", 2m),
                ("Deposito Pulizia/Riparazione", "Arma Corta", "Comune", 1m),
                ("Ritiro", "Arma Lunga", "Caccia", 2m)
            };
            var rows = new List<(CustomerOperation Operation, CustomerOperationDetail Detail)>();
            for (var i = 0; i < cases.Length; i++)
            {
                var item = cases[i];
                var op = new CustomerOperation
                {
                    CustomerId = customer.Id, Category = item.Category,
                    Reference = Prefix + batch.Id.ToString("N") + "-" + (i + 1).ToString("00"),
                    OperationDate = today, RecordedByUserId = null
                };
                string Field(string name, string value) => ArchiveProductFields.Allows(item.Product, name) ? value : "";
                var detail = new CustomerOperationDetail
                {
                    CustomerOperationId = op.Id, BatchId = batch.Id, Position = i + 1,
                    Product = item.Product, ProductType = Field("ProductType", item.Type),
                    Brand = Field("Brand", "MARCA FITTIZIA - TEST"),
                    Model = Field("Model", "MODELLO FITTIZIO - TEST"),
                    Caliber = Field("Caliber", "DATO FITTIZIO"),
                    SerialNumber = Field("SerialNumber", $"FACSIMILE-{i + 1:000}"),
                    Quantity = item.Quantity, Unit = ArchiveProductFields.Unit(item.Product),
                    DocumentsJson = allDocuments
                };
                rows.Add((op, detail));
            }
            // Generate using the current layout, then seal with the same purpose as the Print action.
            var pdf = CustomerArchiveReport.Generate(customer, batch, rows);
            var purpose = "archive:" + batch.Id.ToString("N");
            try
            {
                if (!pdf.AsSpan().StartsWith("%PDF-"u8)) throw new InvalidDataException("PDF di prova non valido.");
                batch.PdfContent = GdrVault.Seal(pdf, purpose);
                var decoded = GdrVault.Open(batch.PdfContent, purpose);
                try
                {
                    if (!decoded.AsSpan().SequenceEqual(pdf)) throw new CryptographicException("Verifica PDF cifrato fallita.");
                }
                finally { CryptographicOperations.ZeroMemory(decoded); }
            }
            finally { CryptographicOperations.ZeroMemory(pdf); }

            db.Customers.Add(customer);
            db.CustomerDocuments.AddRange(docs);
            db.Set<CustomerArchiveBatch>().Add(batch);
            db.CustomerOperations.AddRange(rows.Select(r => r.Operation));
            db.Set<CustomerOperationDetail>().AddRange(rows.Select(r => r.Detail));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            Console.WriteLine($"COLLAUDO INSERITO: 1 cliente, {docs.Length} documenti, 1 registrazione, {rows.Count} righe, 1 PDF cifrato.");
            Console.WriteLine($"Cliente: /Admin/CustomerProfile/Details/{customer.Id}");
            Console.WriteLine($"Operazione: /Admin/CustomerArchive/Details/{rows[0].Operation.Id}");
            Console.WriteLine($"PDF: /Admin/CustomerArchive/Print/{batch.Id}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Seed non confermato: {ex.GetType().Name}. Verificare lo storico prima di riprovare.");
            return 1;
        }
    }
}