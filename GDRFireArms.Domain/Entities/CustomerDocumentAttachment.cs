using GDRFireArms.Domain.Common;

namespace GDRFireArms.Domain.Entities;

public class CustomerDocumentAttachment : BaseEntity
{
    public Guid CustomerDocumentId { get; set; }

    public string OriginalFileName { get; set; } = "";

    public string StoredFileName { get; set; } = "";

    public string ContentType { get; set; } = "";

    public long Size { get; set; }

    public CustomerDocument Document { get; set; } = null!;
}
