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
}



