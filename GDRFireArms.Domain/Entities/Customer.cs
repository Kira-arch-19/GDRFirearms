using GDRFireArms.Domain.Common;
using GDRFireArms.Domain.Exceptions;

namespace GDRFireArms.Domain.Entities;

public class Customer : BaseEntity
{

    public bool IsActive { get; private set; } = true;

    public bool IsDeleted { get; private set; }

    public void SetActive(bool active)
    {
        if (IsDeleted)
            throw new InvalidOperationException(
                "Cliente eliminato.");

        IsActive = active;
        MarkAsUpdated();
    }

    public void SoftDelete()
    {
        IsDeleted = true;
        IsActive = false;
        MarkAsUpdated();
    }
    public void RestoreAdministrativeState(bool active)
    {
        IsDeleted = false;
        IsActive = active;
        MarkAsUpdated();
    }

    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string? BirthPlace { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public string? ResidenceCity { get; private set; }
    public string? Address { get; private set; }
    public string? PhoneNumber { get; private set; }

    public string FullName => $"{FirstName} {LastName}";

    private Customer()
    {
    }

    public Customer(
        string firstName,
        string lastName,
        string? phoneNumber)
    {
        ValidateName(firstName, lastName);

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        PhoneNumber = phoneNumber?.Trim();
    }

    public void Update(
        string firstName,
        string lastName,
        string? phoneNumber)
    {
        ValidateName(firstName, lastName);

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        PhoneNumber = phoneNumber?.Trim();

        MarkAsUpdated();
    }

    public void UpdatePersonalDetails(
        string? birthPlace,
        DateOnly? birthDate,
        string? residenceCity,
        string? address)
    {
        if (birthDate.HasValue &&
            birthDate.Value > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new DomainException("Data di nascita non valida.");
        }

        BirthPlace = birthPlace?.Trim();
        BirthDate = birthDate;
        ResidenceCity = residenceCity?.Trim();
        Address = address?.Trim();

        MarkAsUpdated();
    }

    private static void ValidateName(
        string firstName,
        string lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new DomainException("Il nome è obbligatorio.");

        if (string.IsNullOrWhiteSpace(lastName))
            throw new DomainException("Il cognome è obbligatorio.");
    }
}
