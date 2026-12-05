using GDRFireArms.Infrastructure.Services;
using Xunit;

namespace GDRFireArms.Tests.Application;

public class DateTimeServiceTests
{
    private readonly DateTimeService _service = new();

    [Fact]
    public void ToItalianTime_ShouldHandleWinterTime()
    {
        var utc = new DateTime(
            2026, 1, 15, 12, 0, 0,
            DateTimeKind.Utc);

        var result = _service.ToItalianTime(utc);

        Assert.Equal(13, result.Hour);
    }

    [Fact]
    public void ToItalianTime_ShouldHandleSummerTime()
    {
        var utc = new DateTime(
            2026, 7, 15, 12, 0, 0,
            DateTimeKind.Utc);

        var result = _service.ToItalianTime(utc);

        Assert.Equal(14, result.Hour);
    }

    [Fact]
    public void UtcNow_ShouldReturnUtc()
    {
        Assert.Equal(
            DateTimeKind.Utc,
            _service.UtcNow.Kind);
    }
}
