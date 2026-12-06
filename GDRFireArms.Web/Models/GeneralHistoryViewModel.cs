namespace GDRFireArms.Web.Models;

public sealed class GeneralHistoryRow
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public bool CustomerDeleted { get; set; }
    public DateOnly OperationDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Category { get; set; } = "";
    public string Reference { get; set; } = "";
    public string Status { get; set; } = "";
    public Guid? BatchId { get; set; }
}

public sealed class GeneralHistoryViewModel
{
    public IReadOnlyList<GeneralHistoryRow> Rows { get; init; } = [];
    public IReadOnlyList<string> Categories { get; init; } = [];
    public string Search { get; init; } = "";
    public string Category { get; init; } = "";
    public string Status { get; init; } = "";
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public int TotalResults { get; init; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalResults / (double)PageSize));
}
