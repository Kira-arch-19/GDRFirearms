using GDRFireArms.Application.DTOs;

namespace GDRFireArms.Application.Interfaces;

public interface IFileStorageService
{
    Task<StoredFileDto> SaveAsync(
        Stream stream,
        string originalFileName,
        CancellationToken ct = default);

    Stream OpenRead(string storedFileName);

    bool Exists(string storedFileName);

    void Delete(string storedFileName);
}
