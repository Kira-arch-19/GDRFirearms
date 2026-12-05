namespace GDRFireArms.Infrastructure.Storage;

public class FileValidationService
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly Dictionary<string, byte[]> Signatures =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = [0x25, 0x50, 0x44, 0x46, 0x2D],
            [".jpg"] = [0xFF, 0xD8, 0xFF],
            [".jpeg"] = [0xFF, 0xD8, 0xFF],
            [".png"] = [0x89, 0x50, 0x4E, 0x47,
                        0x0D, 0x0A, 0x1A, 0x0A]
        };

    public bool IsValid(string fileName, long size)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        if (size <= 0 || size > MaxFileSize)
            return false;

        return Signatures.ContainsKey(
            Path.GetExtension(fileName));
    }

    public async Task<bool> ValidateContentAsync(
        Stream stream,
        string fileName,
        CancellationToken ct = default)
    {
        var extension = Path.GetExtension(fileName);

        if (!Signatures.TryGetValue(extension, out var signature))
            return false;

        if (!stream.CanRead || !stream.CanSeek)
            return false;

        var originalPosition = stream.Position;

        try
        {
            if (!IsValid(fileName, stream.Length))
                return false;

            stream.Position = 0;

            var buffer = new byte[signature.Length];

            var bytesRead = await stream.ReadAtLeastAsync(
                buffer,
                buffer.Length,
                throwIfEndOfStream: false,
                cancellationToken: ct);

            return bytesRead == signature.Length &&
                   buffer.SequenceEqual(signature);
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }
}
