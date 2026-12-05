namespace GDRFireArms.Application.Interfaces;

public interface IDateTimeService
{
    DateTime UtcNow { get; }

    DateTime LocalNow { get; }

    DateTime ToItalianTime(DateTime utcDateTime);
}
