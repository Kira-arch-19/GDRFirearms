using GDRFireArms.Application.DTOs;
using GDRFireArms.Application.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GDRFireArms.Infrastructure.Pdf;

public class PdfService : IPdfService
{
    private readonly IDateTimeService _dateTimeService;

    public PdfService(IDateTimeService dateTimeService)
    {
        _dateTimeService = dateTimeService;
    }

    public byte[] GenerateCompanyReport(CompanyReportDto report)
    {
        var date = _dateTimeService.ToItalianTime(
            report.CreatedAt);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Column(column =>
                {
                    column.Item()
                        .Text("GDR FIRE ARMS")
                        .FontSize(24)
                        .Bold();

                    column.Item()
                        .Text("Brissago Valtravaglia")
                        .FontSize(10);

                    column.Item()
                        .PaddingVertical(10)
                        .LineHorizontal(1);
                });

                page.Content().PaddingVertical(20).Column(column =>
                {
                    column.Spacing(15);

                    column.Item()
                        .Text(report.Title)
                        .FontSize(18)
                        .Bold();

                    column.Item()
                        .Text(report.Description);

                    column.Item()
                        .PaddingTop(30)
                        .Text($"Luogo: Brissago Valtravaglia");

                    column.Item()
                        .Text($"Data: {date:dd/MM/yyyy}");

                    column.Item()
                        .Text($"Ora: {date:HH:mm:ss}");
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Pagina ");
                    text.CurrentPageNumber();
                    text.Span(" di ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }
}
