namespace GDRFireArms.Application.DTOs;

public record CustomerDto(
    Guid Id,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? BirthPlace = null,
    DateOnly? BirthDate = null,
    string? ResidenceCity = null,
    string? Address = null);
