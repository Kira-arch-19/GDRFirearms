using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Exceptions;
using Xunit;

namespace GDRFireArms.Tests.Domain;

public class CustomerPersonalDetailsTests
{
    [Fact]
    public void UpdatePersonalDetails_ShouldSaveDetails()
    {
        var customer = new Customer("Mario", "Rossi", null);

        customer.UpdatePersonalDetails(
            "Varese",
            new DateOnly(1990, 5, 15),
            "Luino",
            "Via Roma 10");

        Assert.Equal("Varese", customer.BirthPlace);
        Assert.Equal(new DateOnly(1990, 5, 15), customer.BirthDate);
        Assert.Equal("Luino", customer.ResidenceCity);
        Assert.Equal("Via Roma 10", customer.Address);
        Assert.NotNull(customer.UpdatedAt);
    }

    [Fact]
    public void UpdatePersonalDetails_ShouldRejectFutureBirthDate()
    {
        var customer = new Customer("Mario", "Rossi", null);

        Assert.Throws<DomainException>(() =>
            customer.UpdatePersonalDetails(
                "Varese",
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                "Luino",
                "Via Roma 10"));
    }

    [Fact]
    public void UpdatePersonalDetails_ShouldTrimValues()
    {
        var customer = new Customer("Mario", "Rossi", null);

        customer.UpdatePersonalDetails(
            " Varese ",
            null,
            " Luino ",
            " Via Roma 10 ");

        Assert.Equal("Varese", customer.BirthPlace);
        Assert.Equal("Luino", customer.ResidenceCity);
        Assert.Equal("Via Roma 10", customer.Address);
    }
}
