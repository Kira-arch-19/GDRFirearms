using GDRFireArms.Domain.Common;
using GDRFireArms.Domain.Exceptions;

namespace GDRFireArms.Domain.Entities;

public class CompanyAttachment : BaseEntity
{
    public string OriginalFileName { get; private set; } = string.Empty;

    public string StoredFileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long Size { get; private set; }

    public string? Description { get; private set; }

    private CompanyAttachment()
    {
    }

    public CompanyAttachment(
        string originalFileName,
        string storedFileName,
        string contentType,
        long size,
        string? description)
    {
        if (string.IsNullOrWhiteSpace(originalFileName))
            throw new DomainException("Nome file obbligatorio.");

        if (string.IsNullOrWhiteSpace(storedFileName))
            throw new DomainException("Nome interno obbligatorio.");

        if (size <= 0)
            throw new DomainException("Dimensione file non valida.");

        OriginalFileName = originalFileName;
        StoredFileName = storedFileName;
        ContentType = contentType;
        Size = size;
        Description = description?.Trim();
    }
}
