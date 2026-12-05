namespace GDRFireArms.Application.DTOs;

public record CompanyInformationDto(
    string Name,
    string City,
    string? Address,
    string? PhoneNumber,
    string? Email,
    string? VatNumber);
