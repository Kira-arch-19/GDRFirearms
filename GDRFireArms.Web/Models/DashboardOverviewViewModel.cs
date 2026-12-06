namespace GDRFireArms.Web.Models;

public sealed class DashboardOverviewViewModel
{
    public int Customers { get; init; }
    public int Operations { get; init; }
    public int Documents { get; init; }
    public bool CanViewArchive { get; init; }
    public IReadOnlyList<DashboardRecentRow> Recent { get; init; } = [];
}

public sealed class DashboardRecentRow
{
    public Guid Id { get; init; }
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = "";
    public bool CustomerDeleted { get; init; }
    public string Category { get; init; } = "";
    public DateOnly OperationDate { get; init; }
    public DateTime CreatedAt { get; init; }
    public string Status { get; init; } = "";
}