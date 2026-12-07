using GDRFireArms.Domain.Entities;
using Xunit;

namespace GDRFireArms.Tests;

public sealed class PrivacyRequestTests
{
    [Theory]
    [InlineData(2026, 1, 31, 2026, 2, 28)]
    [InlineData(2026, 12, 6, 2027, 1, 6)]
    [InlineData(2028, 1, 31, 2028, 2, 29)]
    public void OrdinaryDeadlineUsesCalendarMonth(int y, int m, int d, int ey, int em, int ed)
    {
        var row = new PrivacyRequest { ReceivedOn = new DateOnly(y, m, d) };
        Assert.Equal(new DateOnly(ey, em, ed), row.Deadline);
    }

    [Fact]
    public void ExtensionUsesThreeMonthsFromReceipt()
    {
        var row = new PrivacyRequest { ReceivedOn = new DateOnly(2026, 1, 31), ExtensionNotifiedOn = new DateOnly(2026, 2, 15) };
        Assert.Equal(new DateOnly(2026, 4, 30), row.Deadline);
    }
}
