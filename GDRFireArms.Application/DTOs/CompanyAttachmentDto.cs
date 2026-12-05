namespace GDRFireArms.Application.DTOs;

public record CompanyAttachmentDto(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    long Size,
    string? Description,
    DateTime CreatedAt);
