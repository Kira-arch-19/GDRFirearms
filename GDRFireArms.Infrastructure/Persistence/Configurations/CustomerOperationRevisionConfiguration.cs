using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public sealed class CustomerOperationRevisionConfiguration : IEntityTypeConfiguration<CustomerOperationRevision>
{
    public void Configure(EntityTypeBuilder<CustomerOperationRevision> b)
    {
        b.ToTable("CustomerOperationRevisions");
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.OperationId, x.Version }).IsUnique();
        b.Property(x => x.Action).HasMaxLength(30).IsRequired();
        b.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        b.Property(x => x.Correction).HasMaxLength(2000);
        b.HasOne<CustomerOperation>().WithMany().HasForeignKey(x => x.OperationId).OnDelete(DeleteBehavior.Restrict);
    }
}
