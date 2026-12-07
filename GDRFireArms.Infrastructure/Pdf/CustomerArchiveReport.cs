using System.Globalization;
using System.Text.Json;
using GDRFireArms.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GDRFireArms.Infrastructure.Pdf;

public static class CustomerArchiveReport
{
    public static byte[] Generate(Customer customer, CustomerArchiveBatch batch,
        IReadOnlyList<(CustomerOperation Operation, CustomerOperationDetail Detail)> rows)
    {
        var culture = CultureInfo.GetCultureInfo("it-IT");
        var at = TimeZoneInfo.ConvertTimeFromUtc(batch.CreatedAt,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome"));
        var ordered = rows.OrderBy(r => r.Detail.Position).ToArray();
        // GDR: declaration wording by category v2
        // GDR: annotated layout v3
        // GDR: dynamic declaration grammar
        static string DeclarationStatement(string category, CustomerOperationDetail detail)
        {
            bool single = detail.Quantity == 1m;
            string article = detail.Product switch
            {
                "Arma Lunga" or "Arma Corta" => single ? "la seguente" : "le seguenti",
                "Munizioni" => single ? "la seguente" : "le seguenti",
                "Polvere da lancio" => "la seguente",
                "Caricatore maggiorato" or "Artifici" => single ? "il seguente" : "i seguenti",
                "Punta e Taglio" => single ? "il seguente" : "i seguenti",
                _ => single ? "il seguente" : "i seguenti"
            };
            string noun = detail.Product switch
            {
                "Arma Lunga" => single ? "arma" : "armi",
                "Arma Corta" => single ? "arma" : "armi",
                "Munizioni" => single ? "munizione" : "munizioni",
                "Polvere da lancio" => "polvere da lancio",
                "Caricatore maggiorato" => single ? "caricatore maggiorato" : "caricatori maggiorati",
                "Artifici" => single ? "artificio" : "artifici",
                "Punta e Taglio" => single ? "articolo da punta e taglio" : "articoli da punta e taglio",
                _ => single ? "prodotto" : "prodotti"
            };
            // GDR: simplified weapon wording
            var subject = article + " " + noun;
            return category switch
            {
                "Deposito Pulizia/Riparazione" => $"Di aver ricevuto in deposito {subject} per pulizia e/o riparazione",
                "Ritiro" => $"Di aver ritirato {subject}",
                "Vendita armi" or "Vendita munizioni" or "Vendita polvere" or "Vendita artifici" or "Vendita caricatori" or "Vendita libera" => $"Di aver venduto {subject}",
                _ => "Di aver registrato la seguente operazione"
            };
        }
        // One block per distinct historical document, with all associated row numbers.
        var documents = ordered.SelectMany(r =>
                (JsonSerializer.Deserialize<List<ArchiveDocumentSnapshot>>(r.Detail.DocumentsJson) ?? [])
                    .Select(d => (Snapshot: d, Position: r.Detail.Position)))
            .GroupBy(d => d.Snapshot)
            .Select(g => (Snapshot: g.Key, Positions: g.Select(x => x.Position)
                .Distinct().OrderBy(x => x).ToArray()))
            .ToArray();

        byte[] GenerateLayout(bool keepDocumentsTogether) => Document.Create(container =>
        {
            container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.DefaultTextStyle(s => s.FontSize(10));
            page.Header().Column(c =>
            {
                c.Item().Element(GdrLetterhead.Compose);
                c.Item().PaddingVertical(8).LineHorizontal(1);
            });
            page.Content().PaddingVertical(10).Column(c =>
            {
                c.Spacing(5);
                c.Item().PaddingVertical(4).ShowEntire().Text("Con la presente, GdR FIREARMS di Spalenza Cristiano DICHIARA").Bold().FontSize(12);

                for (int i = 0; i < ordered.Length; i++)
                {
                    // GDR: automatic pagination
                    var (operation, detail) = ordered[i];
                    c.Item().ShowEntire().Column(block =>
                    {
                        block.Spacing(3);
                        block.Item().PaddingTop(5).Background(Colors.Grey.Lighten3)
                            .Padding(6).Text($"{detail.Position}. {DeclarationStatement(operation.Category, detail)}").Bold();
                        block.Item().Text($"Prodotto: {detail.Product}");
                        var fields = new (string Name, string Label, string Value)[]
                        {
                            ("ProductType", "Tipologia", detail.ProductType),
                            ("Brand", "Marca", detail.Brand),
                            ("Model", ArchiveProductFields.ModelLabel(detail.Product), detail.Model),
                            ("Caliber", "Calibro", detail.Caliber),
                            ("SerialNumber", "Matricola", detail.SerialNumber)
                        };
                        foreach (var field in fields)
                            if (ArchiveProductFields.Allows(detail.Product, field.Name) && !string.IsNullOrWhiteSpace(field.Value))
                                block.Item().Text($"{field.Label}: {field.Value}");
                        block.Item().Text($"Quantit\u00E0: {detail.Quantity.ToString("0.###", culture)} {detail.Unit}");
                    });
                }

                // GDR: unified customer closing block
                if (!keepDocumentsTogether)
                    c.Item().PageBreak();
                var closingBlock = c.Item();
                (keepDocumentsTogether ? closingBlock.ShowEntire() : closingBlock).Column(closing =>
                {
                    closing.Spacing(5);
                    closing.Item().Background(Colors.Grey.Lighten3).Padding(6).Text("Al Cliente").Bold();
                    closing.Item().Text($"Nome e cognome: {customer.FirstName} {customer.LastName}");
                    closing.Item().Text($"Nato a: {customer.BirthPlace ?? "-"} | Data di nascita: {customer.BirthDate?.ToString("dd/MM/yyyy") ?? "-"}");
                    closing.Item().Text($"Residenza: {customer.ResidenceCity ?? "-"} | Indirizzo: {customer.Address ?? "-"}");
                    closing.Item().Text($"Telefono: {customer.PhoneNumber ?? "-"}");
    
                    // GDR: strict document grouping
                    // If the full section exceeds an entire page, start on a fresh page
                    // and allow page breaks only between complete document blocks.
                    var documentGroup = closing.Item();
                    documentGroup
                        .PaddingTop(10).Column(group =>
                    {
                        group.Spacing(5);
                        group.Item().ShowEntire().Column(section =>
                        {
                            section.Spacing(4);
                            section.Item().Background(Colors.Grey.Lighten3).Padding(6)
                                .Text("Documenti").Bold();
                            if (documents.Length == 0)
                                section.Item().Text("Nessun documento associato.");
                            else
                                RenderDocument(section, documents[0].Snapshot, documents[0].Positions);
                        });
                        foreach (var doc in documents.Skip(1))
                            group.Item().ShowEntire().Column(section => RenderDocument(section, doc.Snapshot, doc.Positions));
                    });
    
                    // GDR: declaration timestamp before signatures
                    closing.Item().PaddingTop(8).ShowEntire().Element(x => GdrLetterhead.Signatures(x,
                        $"Luogo: Brissago Valtravaglia | Data: {at:dd/MM/yyyy} | Ora: {at:HH:mm:ss}"));
                });
            });
            page.Footer().AlignCenter().Text(t =>
            {
                t.Span("Pagina "); t.CurrentPageNumber();
                t.Span(" di "); t.TotalPages();
            });
        });
            // GDR: appended privacy page
            container.Page(privacy =>
            {
                privacy.Size(PageSizes.A4);
                privacy.Margin(0);
                privacy.Content().Image(GdrPrivacyAppendix.Image).FitArea();
            });
        }).GeneratePdf();

        try
        {
            return GenerateLayout(true);
        }
        catch (QuestPDF.Drawing.Exceptions.DocumentLayoutException)
        {
            // A section longer than a full page cannot be kept on one page.
            // Retry on a fresh page, preserving each individual document block.
            return GenerateLayout(false);
        }
    }

    private static void RenderDocument(ColumnDescriptor column, ArchiveDocumentSnapshot doc, int[] positions)
    {
        var isDeclaration = string.Equals(doc.Type?.Trim(), "Denuncia", StringComparison.OrdinalIgnoreCase);
        var title = isDeclaration
            ? (string.IsNullOrWhiteSpace(doc.Number) ? "Denuncia" : $"Denuncia \u2014 N. protocollo {doc.Number}")
            : $"{doc.Type} \u2014 N. {doc.Number}";
        column.Item().PaddingTop(4).Text(title).Bold();
        if (isDeclaration)
        {
            column.Item().Text($"Denuncia presso : {doc.IssuedBy}");
            column.Item().Text($"In data: {doc.IssueDate:dd/MM/yyyy}");
            if (doc.ExpirationDate.HasValue)
                column.Item().Text($"Scadenza: {doc.ExpirationDate.Value:dd/MM/yyyy}");
        }
        else
        {
            column.Item().Text($"Rilasciato da: {doc.IssuedBy} | Data: {doc.IssueDate:dd/MM/yyyy} | Scadenza: {doc.ExpirationDate?.ToString("dd/MM/yyyy") ?? "-"}");
        }
    }
}
