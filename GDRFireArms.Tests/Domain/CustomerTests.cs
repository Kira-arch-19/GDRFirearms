using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Exceptions;
using Xunit;

namespace GDRFireArms.Tests.Domain;

public class CustomerTests
{
    [Fact]
    public void Constructor_ShouldCreateCustomer()
    {
        var customer = new Customer(
            "Mario",
            "Rossi",
            "3331234567");

        Assert.NotEqual(Guid.Empty, customer.Id);
        Assert.Equal("Mario", customer.FirstName);
        Assert.Equal("Rossi", customer.LastName);
        Assert.Equal("Mario Rossi", customer.FullName);
        Assert.Null(customer.UpdatedAt);
    }

    [Fact]
    public void Constructor_ShouldRejectEmptyFirstName()
    {
        Assert.Throws<DomainException>(() =>
            new Customer("", "Rossi", null));
    }

    [Fact]
    public void Constructor_ShouldRejectEmptyLastName()
    {
        Assert.Throws<DomainException>(() =>
            new Customer("Mario", "", null));
    }

    [Fact]
    public void Update_ShouldUpdateCustomer()
    {
        var customer = new Customer(
            "Mario", "Rossi", null);

        customer.Update(
            "Marco", "Verdi", "3331234567");

        Assert.Equal("Marco", customer.FirstName);
        Assert.Equal("Verdi", customer.LastName);
        Assert.NotNull(customer.UpdatedAt);
    }
}