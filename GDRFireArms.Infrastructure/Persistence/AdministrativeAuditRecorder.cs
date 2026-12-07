using System.Text.Json;
using GDRFireArms.Domain.Entities;
using GDRFireArms.Domain.Enums;
using GDRFireArms.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace GDRFireArms.Infrastructure.Persistence;

public sealed record CustomerAuditState(string FirstName, string LastName, string? PhoneNumber,
    string? BirthPlace, DateOnly? BirthDate, string? ResidenceCity, string? Address, bool IsActive, bool IsDeleted)
{
    public static CustomerAuditState Read(PropertyValues v) => new(
        v.GetValue<string>(nameof(Customer.FirstName)), v.GetValue<string>(nameof(Customer.LastName)),
        v.GetValue<string?>(nameof(Customer.PhoneNumber)), v.GetValue<string?>(nameof(Customer.BirthPlace)),
        v.GetValue<DateOnly?>(nameof(Customer.BirthDate)), v.GetValue<string?>(nameof(Customer.ResidenceCity)),
        v.GetValue<string?>(nameof(Customer.Address)), v.GetValue<bool>(nameof(Customer.IsActive)),
        v.GetValue<bool>(nameof(Customer.IsDeleted)));
}

public sealed record DocumentAuditState(Guid CustomerId, DocumentType Type, string DocumentNumber,
    string IssuedBy, DateOnly IssueDate, DateOnly? ExpirationDate)
{
    public static DocumentAuditState Read(PropertyValues v) => new(
        v.GetValue<Guid>(nameof(CustomerDocument.CustomerId)), v.GetValue<DocumentType>(nameof(CustomerDocument.Type)),
        v.GetValue<string>(nameof(CustomerDocument.DocumentNumber)), v.GetValue<string>(nameof(CustomerDocument.IssuedBy)),
        v.GetValue<DateOnly>(nameof(CustomerDocument.IssueDate)), v.GetValue<DateOnly?>(nameof(CustomerDocument.ExpirationDate)));
    public static bool IsOrdinary(DocumentType type) => type is DocumentType.IdentityCard or DocumentType.Passport or DocumentType.DrivingLicense;
}

public sealed record UserNameAuditState(string FirstName, string LastName)
{
    public static UserNameAuditState Read(PropertyValues v) => new(
        v.GetValue<string>(nameof(ApplicationUser.FirstName)), v.GetValue<string>(nameof(ApplicationUser.LastName)));
}

public static class AdministrativeAuditRecorder
{
    public const string ProtectionPurpose = "GDRFireArms.AdministrativeAudit.v1";
    public static string CategoryFor(string entity) => entity switch
    {
        "Customer" => "Anagrafiche",
        "PrivacyRequest" => "Privacy e GDPR",
        "CustomerDocument" or "AdministrativeDocument" => "Documenti",
        "CustomerDocumentAttachment" or "CompanyAttachment" => "Allegati",
        "ApplicationUser" or "ApplicationRole" or "IdentityRole`1" or "IdentityUserRole`1" or "IdentityUserClaim`1" or "IdentityUserLogin`1" or "IdentityUserToken`1" or "IdentityRoleClaim`1" => "Utenti e sicurezza",
        _ when entity.StartsWith("CustomerOperation", StringComparison.Ordinal) || entity.StartsWith("CustomerArchive", StringComparison.Ordinal) || entity.StartsWith("ArchiveDocument", StringComparison.Ordinal) => "Archivio storico",
        _ => "Sistema"
    };

    public static List<AdministrativeAuditEvent> Stage(ApplicationDbContext db)
    {
        db.ChangeTracker.DetectChanges();
        var entries = db.ChangeTracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        var result = new List<AdministrativeAuditEvent>();
        foreach (var e in entries)
        {
            if (e.Entity is AdministrativeAuditEvent or AuditLog or CustomerActivity) continue;
            var name = e.Metadata.ClrType.Name;
            var idProperty = e.Properties.FirstOrDefault(p => p.Metadata.Name == "Id");
            Guid? target = idProperty?.CurrentValue is Guid id ? id : null;
            var row = new AdministrativeAuditEvent
            {
                ActorId = db.AuditActorId, ActorName = db.AuditActorName,
                Category = CategoryFor(name), EntityName = name, TargetId = target,
                Action = e.State switch { EntityState.Added => "Crea", EntityState.Deleted => "Elimina", _ => "Modifica" }
            };
            if (e.State == EntityState.Added && e.Entity is CustomerOperationRevision revision)
            {
                row.TargetId = revision.OperationId;
                row.Action = revision.Action;
            }
            else if (e.State == EntityState.Modified && e.Entity is ApplicationUser &&
                e.OriginalValues.GetValue<bool>(nameof(ApplicationUser.IsArchived)) != e.CurrentValues.GetValue<bool>(nameof(ApplicationUser.IsArchived)))
            {
                row.Action = e.CurrentValues.GetValue<bool>(nameof(ApplicationUser.IsArchived)) ? "Elimina" : "Ripristina";
            }
            else if (e.State == EntityState.Modified && e.Entity is Customer)
            {
                var before = CustomerAuditState.Read(e.OriginalValues);
                var after = CustomerAuditState.Read(e.CurrentValues);
                if (before == after) continue;
                row.Action = !before.IsDeleted && after.IsDeleted ? "Elimina" :
                    before.IsDeleted && !after.IsDeleted ? "Ripristina" :
                    before.IsActive != after.IsActive ? (after.IsActive ? "Riattiva" : "Disattiva") : "Modifica";
                if (!before.IsDeleted && db.AuditProtector is not null)
                {
                    row.UndoKind = "Customer";
                    row.BeforeProtected = db.AuditProtector.Protect(JsonSerializer.Serialize(before));
                    row.AfterProtected = db.AuditProtector.Protect(JsonSerializer.Serialize(after));
                }
            }
            else if (e.State == EntityState.Modified && e.Entity is CustomerDocument)
            {
                var before = DocumentAuditState.Read(e.OriginalValues);
                var after = DocumentAuditState.Read(e.CurrentValues);
                if (before == after) continue;
                if (before.CustomerId == after.CustomerId && DocumentAuditState.IsOrdinary(before.Type) && DocumentAuditState.IsOrdinary(after.Type) && db.AuditProtector is not null)
                {
                    row.UndoKind = "Document";
                    row.BeforeProtected = db.AuditProtector.Protect(JsonSerializer.Serialize(before));
                    row.AfterProtected = db.AuditProtector.Protect(JsonSerializer.Serialize(after));
                }
            }
            else if (e.State == EntityState.Modified && e.Entity is CustomerDocumentAttachment)
            {
                var oldDeleted = e.OriginalValues.GetValue<bool>(nameof(CustomerDocumentAttachment.IsDeleted));
                var newDeleted = e.CurrentValues.GetValue<bool>(nameof(CustomerDocumentAttachment.IsDeleted));
                if (oldDeleted != newDeleted)
                {
                    row.Action = newDeleted ? "Elimina" : "Ripristina";
                    if (newDeleted) row.UndoKind = "Attachment";
                }
            }
            else if (e.State == EntityState.Modified && e.Entity is ApplicationUser)
            {
                var before = UserNameAuditState.Read(e.OriginalValues);
                var after = UserNameAuditState.Read(e.CurrentValues);
                // Only names may be reverted; exclude changes to account/security fields.
                var otherChanges = e.Properties.Any(p => p.Metadata.Name is not
                    (nameof(ApplicationUser.FirstName) or nameof(ApplicationUser.LastName) or nameof(ApplicationUser.ConcurrencyStamp))
                    && !Equals(p.OriginalValue, p.CurrentValue));
                if (before != after && !otherChanges && db.AuditProtector is not null)
                {
                    row.UndoKind = "UserName";
                    row.BeforeProtected = db.AuditProtector.Protect(JsonSerializer.Serialize(before));
                    row.AfterProtected = db.AuditProtector.Protect(JsonSerializer.Serialize(after));
                }
            }
            // Never capture passwords, security tokens or commercial record property values.
            if (db.AuditRevertsId.HasValue && target == db.AuditRevertsTargetId && name == db.AuditRevertsEntity)
            {
                row.Action = "Ripristina";
                row.RevertsId = db.AuditRevertsId;
                row.UndoKind = null;
                row.BeforeProtected = null;
                row.AfterProtected = null;
            }
            result.Add(row);
        }
        db.Set<AdministrativeAuditEvent>().AddRange(result);
        return result;
    }
}
