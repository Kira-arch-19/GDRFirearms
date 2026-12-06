namespace GDRFireArms.Web.Models;

public sealed class AuditListRow
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string ActorName { get; set; } = "";
    public string Category { get; set; } = "";
    public string EntityName { get; set; } = "";
    public Guid? TargetId { get; set; }
    public string Action { get; set; } = "";
    public string Source { get; set; } = "";
    public int? StatusCode { get; set; }
    public bool CanUndo { get; set; }
    public bool WasUndone { get; set; }
}

public sealed class AdministrativeAuditListViewModel
{
    public IReadOnlyList<AuditListRow> Rows { get; set; } = [];
    public IReadOnlyList<string> Categories { get; set; } = [];
    public IReadOnlyList<string> Actions { get; set; } = [];
    public string Search { get; set; } = "";
    public string Category { get; set; } = "";
    public string Action { get; set; } = "";
    public string Source { get; set; } = "";
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public Guid? Target { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public int Total { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
}

public sealed record AuditUndoField(string Label, string Before, string After);
public sealed record AuditUndoViewModel(Guid Id, Guid TargetId, string Category, string Action,
    string ActorName, DateTime CreatedAt, IReadOnlyList<AuditUndoField> Fields);
