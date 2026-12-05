using GDRFireArms.Application.DTOs;
using GDRFireArms.Application.Interfaces;
using GDRFireArms.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = ApplicationRoles.Staff)]
public class ReportsController : Controller
{
    private readonly IPdfService _pdfService;

    public ReportsController(IPdfService pdfService)
    {
        _pdfService = pdfService;
    }

    [HttpGet]
    public IActionResult Preview()
    {
        var report = new CompanyReportDto(
            "Report aziendale",
            "Documento di prova per la verifica del servizio PDF.",
            DateTime.UtcNow);

        var pdf = _pdfService.GenerateCompanyReport(report);

        Response.Headers["Cache-Control"] = "no-store";

        return File(pdf, "application/pdf");
    }

    [HttpGet]
    public IActionResult Download()
    {
        var report = new CompanyReportDto(
            "Report aziendale",
            "Documento di prova per la verifica del servizio PDF.",
            DateTime.UtcNow);

        var pdf = _pdfService.GenerateCompanyReport(report);

        return File(
            pdf,
            "application/pdf",
            "Report-Aziendale.pdf");
    }
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

}

