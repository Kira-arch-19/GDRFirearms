namespace GDRFireArms.Domain.Entities;
public sealed class CustomerOperationDetail
{
    public Guid CustomerOperationId { get; set; }
    public Guid BatchId { get; set; }
    public int Position { get; set; }
    public string Product { get; set; } = "";
    public string ProductType { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public string Caliber { get; set; } = "";
    public string SerialNumber { get; set; } = "";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "";
    public int? RoundCount { get; set; }
    public string DocumentsJson { get; set; } = "[]";
}
public sealed record ArchiveDocumentSnapshot(Guid Id, string Type, string Number, string IssuedBy, DateOnly IssueDate, DateOnly? ExpirationDate);
