using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Exceptions;
using Xunit;

namespace GDRFireArms.Tests.Domain;

public class DocumentTests
{
    [Fact]
    public void Constructor_ShouldCreateDocument()
    {
        var customerId = Guid.NewGuid();

        var document = new AdministrativeDocument(
            customerId,
            "Documento amministrativo");

        Assert.NotEqual(Guid.Empty, document.Id);

        Assert.Equal(customerId, document.CustomerId);

        Assert.Equal(
            "Documento amministrativo",
            document.Title);
    }

    [Fact]
    public void Constructor_ShouldSetIssuePlace()
    {
        var document = new AdministrativeDocument(
            Guid.NewGuid(),
            "Documento amministrativo");

        Assert.Equal(
            "Brissago Valtravaglia",
            document.IssuePlace);
    }

    [Fact]
    public void Constructor_ShouldSetUtcDate()
    {
        var before = DateTime.UtcNow;

        var document = new AdministrativeDocument(
            Guid.NewGuid(),
            "Documento amministrativo");

        var after = DateTime.UtcNow;

        Assert.InRange(
            document.IssuedAt, before, after);

        Assert.Equal(
            DateTimeKind.Utc,
            document.IssuedAt.Kind);
    }

    [Fact]
    public void Constructor_ShouldRejectEmptyCustomerId()
    {
        Assert.Throws<DomainException>(() =>
            new AdministrativeDocument(
                Guid.Empty,
                "Documento amministrativo"));
    }

    [Fact]
    public void Constructor_ShouldRejectEmptyTitle()
    {
        Assert.Throws<DomainException>(() =>
            new AdministrativeDocument(
                Guid.NewGuid(),
                ""));
    }
}