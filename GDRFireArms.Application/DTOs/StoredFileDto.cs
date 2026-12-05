namespace GDRFireArms.Application.DTOs;

public record StoredFileDto(
    Guid Id,
    string OriginalFileName,
    string StoredFileName,
    string ContentType,
    long Size,
    DateTime UploadedAt);
