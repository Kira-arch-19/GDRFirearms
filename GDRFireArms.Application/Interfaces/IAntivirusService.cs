namespace GDRFireArms.Application.Interfaces;

public interface IAntivirusService
{
    Task<bool> IsCleanAsync(
        Stream stream,
        CancellationToken ct = default);
}
