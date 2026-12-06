using System.Security.Cryptography;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Persistence;
using GDRFireArms.Infrastructure.Security;
using GDRFireArms.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GDRFireArms.Web.Maintenance;
internal static class GdrVaultMaintenance
{
    public static async Task<int> RunAsync(IServiceProvider services, string mode)
    {
        try
        {
            GdrVault.SelfTest();
            Console.WriteLine("Test AES-GCM: roundtrip, nonce, manomissione, contesto e formato: OK.");
            if (mode == "selftest") return 0;
            if (mode is not ("preview" or "apply" or "verify")) return 2;
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var root = Path.GetFullPath(scope.ServiceProvider.GetRequiredService<IOptions<StorageOptions>>().Value.RootPath);
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Storage non trovato.");
            if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0) throw new IOException("Storage reparse point: verifica manuale necessaria.");
            var files = Directory.EnumerateFiles(root).ToArray();
            if (Directory.EnumerateDirectories(root).Any()) throw new IOException("Sottocartelle inattese nello storage: verifica manuale.");
            var ids = await db.Set<CustomerArchiveBatch>().IgnoreQueryFilters().AsNoTracking().Select(x => x.Id).ToListAsync();
            int legacy = 0, sealedCount = 0;
            void Validate(byte[] plain, string extension)
            {
                bool valid = extension switch
                {
                    ".pdf" => plain.AsSpan().StartsWith("%PDF-"u8),
                    ".png" => plain.AsSpan().StartsWith(new byte[]{137,80,78,71,13,10,26,10}),
                    ".jpg" or ".jpeg" => plain.AsSpan().StartsWith(new byte[]{255,216,255}),
                    _ => false
                };
                if (!valid) throw new InvalidDataException("Formato originale non riconosciuto: nessuna conversione automatica del valore.");
            }
            byte[] ConvertValue(byte[] bytes, string purpose, string extension, bool apply, bool count)
            {
                if (GdrVault.IsSealed(bytes))
                {
                    var plain = GdrVault.Open(bytes, purpose);
                    try { Validate(plain, extension); } finally { CryptographicOperations.ZeroMemory(plain); }
                    if (count) sealedCount++;
                    return bytes;
                }
                Validate(bytes, extension);
                if (count) legacy++;
                if (!apply) return bytes;
                var cipher = GdrVault.Seal(bytes, purpose);
                var check = GdrVault.Open(cipher, purpose);
                try { if (!check.AsSpan().SequenceEqual(bytes)) throw new CryptographicException("Verifica fallita."); }
                finally { CryptographicOperations.ZeroMemory(check); }
                return cipher;
            }
            async Task Process(bool apply, bool count)
            {
                foreach (var file in files)
                {
                    string name = Path.GetFileName(file), extension = Path.GetExtension(name);
                    if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _) || extension is not (".pdf" or ".png" or ".jpg" or ".jpeg") || (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("File inatteso nello storage: esame manuale necessario.");
                    if (new FileInfo(file).Length > 11L * 1024 * 1024) throw new IOException("File oltre il limite previsto.");
                    var raw = await File.ReadAllBytesAsync(file);
                    var result = ConvertValue(raw, "file:" + name, extension, apply, count);
                    if (apply && !ReferenceEquals(raw, result))
                    {
                        var temp = file + ".vaulttmp-" + Guid.NewGuid().ToString("N");
                        try
                        {
                            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                            { await stream.WriteAsync(result); stream.Flush(flushToDisk: true); }
                            File.Move(temp, file, overwrite: true);
                        }
                        finally { if (File.Exists(temp)) File.Delete(temp); }
                    }
                }
                foreach (var id in ids)
                {
                    db.ChangeTracker.Clear();
                    var batch = await db.Set<CustomerArchiveBatch>().IgnoreQueryFilters().SingleAsync(b => b.Id == id);
                    var purpose = "archive:" + id.ToString("N");
                    var original = ConvertValue(batch.PdfContent, purpose, ".pdf", apply, count);
                    var layout = batch.LayoutPdfContent is null ? null : ConvertValue(batch.LayoutPdfContent, purpose, ".pdf", apply, count);
                    if (apply && (!ReferenceEquals(original, batch.PdfContent) || !ReferenceEquals(layout, batch.LayoutPdfContent)))
                    {
                        batch.PdfContent = original; batch.LayoutPdfContent = layout;
                        db.AuditActorName = "Sistema - cifratura archivio";
                        await db.SaveChangesAsync();
                    }
                }
                db.ChangeTracker.Clear();
            }
            // No writes until every recognized file and archived PDF passes preflight.
            await Process(false, true);
            Console.WriteLine($"File nello storage: {files.Length}; registrazioni PDF: {ids.Count}; valori in chiaro: {legacy}; cifrati verificati: {sealedCount}.");
            if (mode == "preview") return 0;
            if (mode == "verify") return legacy == 0 ? 0 : 3;
            if (legacy == 0) { Console.WriteLine("Tutti i valori risultano gia cifrati."); return 0; }
            if (Console.IsInputRedirected) return 2;
            Console.WriteLine("Fermare il gestionale e tutti gli altri processi che scrivono. Backup cifrato e ripristino verificato obbligatori. Conservare la chiave separatamente.");
            Console.Write("Per confermare digita CIFRA: ");
            if (Console.ReadLine() != "CIFRA") return 2;
            await Process(true, false);
            legacy = sealedCount = 0;
            await Process(false, true);
            Console.WriteLine($"Verifica finale: chiaro={legacy}, cifrati={sealedCount}.");
            return legacy == 0 ? 0 : 3;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Vault: {ex.GetType().Name}. Verificare chiave, storage e database. In caso di conversione parziale non cambiare chiave; ripetere preview/apply a gestionale fermo.");
            return 1;
        }
    }
}