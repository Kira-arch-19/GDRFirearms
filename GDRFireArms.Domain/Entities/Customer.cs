using GDRFireArms.Domain.Common;
using GDRFireArms.Domain.Exceptions;

namespace GDRFireArms.Domain.Entities;

public class Customer : BaseEntity
{
    public string FirstName { get; private set; }

    public string LastName { get; private set; }

    public string? PhoneNumber { get; private set; }

    public string FullName => $"{FirstName} {LastName}";

    private Customer()
    {
        FirstName = string.Empty;
        LastName = string.Empty;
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