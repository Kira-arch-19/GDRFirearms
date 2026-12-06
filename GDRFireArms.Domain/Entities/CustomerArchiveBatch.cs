using GDRFireArms.Domain.Common;
namespace GDRFireArms.Domain.Entities;
public sealed class CustomerArchiveBatch : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Guid RecordedByUserId { get; set; }
    public DateOnly OperationDate { get; set; }
    public byte[] PdfContent { get; set; } = [];
    public byte[]? LayoutPdfContent { get; set; }
    public DateTime? LayoutPdfGeneratedAt { get; set; }
}
