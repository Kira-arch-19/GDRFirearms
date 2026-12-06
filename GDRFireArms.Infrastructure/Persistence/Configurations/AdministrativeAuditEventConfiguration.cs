using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public sealed class AdministrativeAuditEventConfiguration : IEntityTypeConfiguration<AdministrativeAuditEvent>
{
    public void Configure(EntityTypeBuilder<AdministrativeAuditEvent> b)
    {
        b.ToTable("AdministrativeAuditEvents");
        b.HasKey(x => x.Id);
        b.Property(x => x.ActorName).HasMaxLength(256).IsRequired();
        b.Property(x => x.Category).HasMaxLength(100).IsRequired();
        b.Property(x => x.EntityName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Action).HasMaxLength(100).IsRequired();
        b.Property(x => x.UndoKind).HasMaxLength(40);
        b.HasIndex(x => x.CreatedAt);
        b.HasIndex(x => new { x.EntityName, x.TargetId, x.CreatedAt });
        b.HasIndex(x => x.RevertsId).IsUnique();
        b.HasOne<AdministrativeAuditEvent>().WithMany().HasForeignKey(x => x.RevertsId).OnDelete(DeleteBehavior.Restrict);
    }
}
