using GDRFireArms.Application.DTOs;
using GDRFireArms.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace GDRFireArms.Infrastructure.Storage;

public sealed class FileStorageService : IFileStorageService
{
    private readonly string _rootPath;
    private readonly FileValidationService _validator;
    private readonly IAntivirusService _antivirus;

    public FileStorageService(
        IOptions<StorageOptions> options,
        FileValidationService validator,
        IAntivirusService antivirus)
    {
        _rootPath = Path.GetFullPath(options.Value.RootPath);
        _validator = validator;
        _antivirus = antivirus;

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<StoredFileDto> SaveAsync(
        Stream stream,
        string originalFileName,
        CancellationToken ct = default)
    {
        if (!stream.CanSeek || !stream.CanRead)
            throw new InvalidDataException("Stream non valido.");

        originalFileName = Path.GetFileName(
            originalFileName.Replace('\\', '/'));

        if (originalFileName.Length > 255)
            throw new InvalidDataException("Nome file troppo lungo.");

        if (!_validator.IsValid(
            originalFileName, stream.Length))
            throw new InvalidDataException("File non consentito.");

        using var buffer = new MemoryStream();

        stream.Position = 0;
        var chunk = new byte[8192];
        int read;

        while ((read = await stream.ReadAsync(
            chunk.AsMemory(), ct)) > 0)
        {
            if (buffer.Length + read > 10 * 1024 * 1024)
                throw new InvalidDataException("File troppo grande.");

            await buffer.WriteAsync(
                chunk.AsMemory(0, read), ct);
        }

        buffer.Position = 0;

        if (!await _validator.ValidateContentAsync(
            buffer, originalFileName, ct))
            throw new InvalidDataException(
                "Contenuto del file non valido.");

        if (!await _antivirus.IsCleanAsync(buffer, ct))
            throw new InvalidDataException(
                "Scansione antivirus non superata o non disponibile.");

        var id = Guid.NewGuid();

        var extension = Path.GetExtension(
            originalFileName).ToLowerInvariant();

        var storedFileName = $"{id:N}{extension}";

        var contentType = extension switch
        {
            ".pdf" => "application/pdf",
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => throw new InvalidDataException(
                "Formato non supportato.")
        };

        var path = GetSafePath(storedFileName);

        try
        {
            buffer.Position = 0;

            await using var destination = new FileStream(
                path,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            await destination.WriteAsync(GDRFireArms.Infrastructure.Security.GdrVault.Seal(buffer.ToArray(), "file:" + storedFileName), ct);

            await destination.FlushAsync(ct);
        }
        catch
        {
            if (File.Exists(path))
                File.Delete(path);

            throw;
        }

        return new StoredFileDto(
            id,
            originalFileName,
            storedFileName,
            contentType,
            buffer.Length,
            DateTime.UtcNow);
    }

    public Stream OpenRead(string storedFileName)
    {
        return new MemoryStream(GDRFireArms.Infrastructure.Security.GdrVault.Open(File.ReadAllBytes(GetSafePath(storedFileName)), "file:" + storedFileName), writable: false);
    }

    public bool Exists(string storedFileName)
    {
        return File.Exists(GetSafePath(storedFileName));
    }

    public void Delete(string storedFileName)
    {
        File.Delete(GetSafePath(storedFileName));
    }

    private string GetSafePath(string storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName))
            throw new ArgumentException("Nome file non valido.");

        if (storedFileName.Contains('/') ||
            storedFileName.Contains('\\'))
            throw new ArgumentException("Percorso non consentito.");

        var name = Path.GetFileNameWithoutExtension(storedFileName);
        var extension = Path.GetExtension(storedFileName);

        if (!Guid.TryParseExact(name, "N", out _) ||
            extension is not (".pdf" or ".jpg" or ".jpeg" or ".png"))
            throw new ArgumentException("Nome interno non valido.");

        return Path.Combine(_rootPath, storedFileName);
    }
}
