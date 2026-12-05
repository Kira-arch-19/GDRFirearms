namespace GDRFireArms.Application.DTOs;

public record CustomerDto(
    Guid Id,
    string FirstName,
    string LastName,
    string? PhoneNumber);