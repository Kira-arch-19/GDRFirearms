using System.ComponentModel.DataAnnotations;
using GDRFireArms.Domain.Entities;

namespace GDRFireArms.Web.Models;

public sealed record PrivacySection(int Number, string Title, string Text);
public sealed record PrivacyIndexModel(IReadOnlyList<PrivacySection> Sections, PrivacySection Selected, bool HasApprovedNotice);
public sealed record PrivacyRequestsModel(IReadOnlyList<PrivacyRequest> Rows, DateOnly Today, int Page, bool HasNext, string Filter);
public sealed class PrivacyRequestForm
{
    public Guid? Id { get; set; }
    public Guid Version { get; set; }
    [Required, StringLength(40)] public string Type { get; set; } = "";
    [Required, DataType(DataType.Date)] public DateOnly? ReceivedOn { get; set; }
    [Required, StringLength(80)] public string Reference { get; set; } = "";
    [Required, StringLength(30)] public string Status { get; set; } = "Ricevuta";
    [DataType(DataType.Date)] public DateOnly? ExtensionNotifiedOn { get; set; }
    [StringLength(300)] public string? ExtensionReason { get; set; }
    [DataType(DataType.Date)] public DateOnly? CompletedOn { get; set; }
    [StringLength(500)] public string? Outcome { get; set; }
}
public static class PrivacyOptions
{
    public static readonly string[] Types = ["Accesso", "Rettifica", "Cancellazione", "Limitazione", "Portabilità", "Opposizione", "Revoca del consenso", "Altro"];
    public static readonly string[] Statuses = ["Ricevuta", "In verifica", "In lavorazione", "Chiusa"];
    public static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Rome")));
}
