using GDRFireArms.Domain.Entities;
using GDRFireArms.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Infrastructure.Persistence;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<AdministrativeDocument> Documents
        => Set<AdministrativeDocument>();

    public DbSet<CompanyAttachment> CompanyAttachments => Set<CompanyAttachment>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<CustomerDocument> CustomerDocuments => Set<CustomerDocument>();

    public DbSet<CustomerDocumentAttachment> CustomerDocumentAttachments => Set<CustomerDocumentAttachment>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }

    public DbSet<CustomerActivity> CustomerActivities
        => Set<CustomerActivity>();

    private void TrackCustomerActivities()
    {
        var entries = ChangeTracker
            .Entries<Customer>()
            .Where(x => x.State == EntityState.Added ||
                        x.State == EntityState.Modified)
            .ToList();

        foreach (var entry in entries)
        {
            string? action = null;

            if (entry.State == EntityState.Added)
            {
                action = "Cliente inserito";
            }
            else if (entry.Property(x => x.IsDeleted).IsModified
                     && entry.Entity.IsDeleted)
            {
                action = "Cliente eliminato";
            }
            else if (entry.Property(x => x.IsActive).IsModified)
            {
                action = entry.Entity.IsActive
                    ? "Cliente riattivato"
                    : "Cliente disattivato";
            }
            else if (entry.Properties.Any(p =>
                p.IsModified &&
                p.Metadata.Name != nameof(Customer.UpdatedAt)))
            {
                action = "Anagrafica modificata";
            }

            if (action is null)
                continue;

            var pending = ChangeTracker
                .Entries<CustomerActivity>()
                .Any(x => x.State == EntityState.Added &&
                          x.Entity.CustomerId == entry.Entity.Id &&
                          x.Entity.Action == action);

            if (pending)
                continue;

            CustomerActivities.Add(new CustomerActivity
            {
                CustomerId = entry.Entity.Id,
                Action = action,
                OccurredAt = DateTime.UtcNow
            });
        }
    }

    public DbSet<AdministrativeAuditEvent> AdministrativeAuditEvents => Set<AdministrativeAuditEvent>();
    public Guid? AuditActorId { get; set; }
    public string AuditActorName { get; set; } = "Sistema";
    public Microsoft.AspNetCore.DataProtection.IDataProtector? AuditProtector { get; set; }
    public Guid? AuditRevertsId { get; set; }
    public Guid? AuditRevertsTargetId { get; set; }
    public string? AuditRevertsEntity { get; set; }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var staged = AdministrativeAuditRecorder.Stage(this);
        try { return base.SaveChanges(acceptAllChangesOnSuccess); }
        catch { foreach (var row in staged) Entry(row).State = EntityState.Detached; throw; }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var staged = AdministrativeAuditRecorder.Stage(this);
        try { return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken); }
        catch { foreach (var row in staged) Entry(row).State = EntityState.Detached; throw; }
    }

    public DbSet<CustomerOperation> CustomerOperations
        => Set<CustomerOperation>();

    public DbSet<CustomerOperationDocument> CustomerOperationDocuments
        => Set<CustomerOperationDocument>();
}
