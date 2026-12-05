using GDRFireArms.Application.DTOs;

namespace GDRFireArms.Application.Interfaces;

public interface IPdfService
{
    byte[] GenerateCompanyReport(CompanyReportDto report);
}
