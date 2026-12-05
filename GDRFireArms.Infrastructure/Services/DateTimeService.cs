using GDRFireArms.Application.Interfaces;

namespace GDRFireArms.Infrastructure.Services;

public class DateTimeService : IDateTimeService
{
    private static readonly TimeZoneInfo ItalianTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome");

    public DateTime UtcNow => DateTime.UtcNow;

    public DateTime LocalNow => ToItalianTime(UtcNow);

    public DateTime ToItalianTime(DateTime utcDateTime)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(
            utcDateTime,
            ItalianTimeZone);
    }
}
