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
        // One block per distinct historical document, with all associated row numbers.
        var documents = ordered.SelectMany(r =>
                (JsonSerializer.Deserialize<List<ArchiveDocumentSnapshot>>(r.Detail.DocumentsJson) ?? [])
                    .Select(d => (Snapshot: d, Position: r.Detail.Position)))
            .GroupBy(d => d.Snapshot)
            .Select(g => (Snapshot: g.Key, Positions: g.Select(x => x.Position)
                .Distinct().OrderBy(x => x).ToArray()))
            .ToArray();

        byte[] GenerateLayout(bool keepDocumentsTogether) => Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.DefaultTextStyle(s => s.FontSize(10));
            page.Header().Column(c =>
            {
                c.Item().Element(GdrLetterhead.Compose);
                c.Item().PaddingVertical(8).LineHorizontal(1);
                c.Item().Text("Riepilogo").Bold().FontSize(16);
            });
            page.Content().PaddingVertical(10).Column(c =>
            {
                c.Spacing(5);
                // Registration timestamp is printed once, not repeated in the footer.
                c.Item().Text($"Luogo: Brissago Valtravaglia | Data: {at:dd/MM/yyyy} | Ora: {at:HH:mm:ss}").FontSize(9);
                if (batch.OperationDate != DateOnly.FromDateTime(at))
                    c.Item().Text($"Data delle operazioni archiviate: {batch.OperationDate:dd/MM/yyyy}").FontSize(9);
                c.Item().Background(Colors.Grey.Lighten3).Padding(6).Text("DATI CLIENTE").Bold();
                c.Item().Text($"Nome e cognome: {customer.FirstName} {customer.LastName}");
                c.Item().Text($"Nato a: {customer.BirthPlace ?? "-"} | Data di nascita: {customer.BirthDate?.ToString("dd/MM/yyyy") ?? "-"}");
                c.Item().Text($"Residenza: {customer.ResidenceCity ?? "-"} | Indirizzo: {customer.Address ?? "-"}");
                c.Item().Text($"Telefono: {customer.PhoneNumber ?? "-"}");

                for (int i = 0; i < ordered.Length; i++)
                {
                    // GDR: automatic pagination
                    var (operation, detail) = ordered[i];
                    c.Item().ShowEntire().Column(block =>
                    {
                        block.Spacing(3);
                        block.Item().PaddingTop(5).Background(Colors.Grey.Lighten3)
                            .Padding(6).Text($"{detail.Position}. {operation.Category}").Bold();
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
                        block.Item().Text($"Quantità: {detail.Quantity.ToString("0.###", culture)} {detail.Unit}");
                    });
                }

                // GDR: strict document grouping
                // If the full section exceeds an entire page, start on a fresh page
                // and allow page breaks only between complete document blocks.
                if (!keepDocumentsTogether)
                    c.Item().PageBreak();
                var documentGroup = c.Item();
                (keepDocumentsTogether ? documentGroup.ShowEntire() : documentGroup)
                    .PaddingTop(10).Column(group =>
                {
                    group.Spacing(5);
                    group.Item().ShowEntire().Column(section =>
                    {
                        section.Spacing(4);
                        section.Item().Background(Colors.Grey.Lighten3).Padding(6)
                            .Text("DOCUMENTI ASSOCIATI").Bold();
                        if (documents.Length == 0)
                            section.Item().Text("Nessun documento associato.");
                        else
                            RenderDocument(section, documents[0].Snapshot, documents[0].Positions);
                    });
                    foreach (var doc in documents.Skip(1))
                        group.Item().ShowEntire().Column(section => RenderDocument(section, doc.Snapshot, doc.Positions));
                });

                c.Item().PaddingTop(8).ShowEntire().Element(GdrLetterhead.Signatures);
            });
            page.Footer().AlignCenter().Text(t =>
            {
                t.Span("Pagina "); t.CurrentPageNumber();
                t.Span(" di "); t.TotalPages();
            });
        })).GeneratePdf();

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
        column.Item().PaddingTop(4).Text($"{doc.Type} — N. {doc.Number}").Bold();
        column.Item().Text($"Rilasciato da: {doc.IssuedBy} | Data: {doc.IssueDate:dd/MM/yyyy} | Scadenza: {doc.ExpirationDate?.ToString("dd/MM/yyyy") ?? "-"}");
        column.Item().Text($"Operazioni associate: {string.Join(", ", positions)}").FontSize(9);
    }
}