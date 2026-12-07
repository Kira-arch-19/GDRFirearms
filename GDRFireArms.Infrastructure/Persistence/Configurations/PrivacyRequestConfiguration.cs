using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public sealed class PrivacyRequestConfiguration : IEntityTypeConfiguration<PrivacyRequest>
{
    public void Configure(EntityTypeBuilder<PrivacyRequest> b)
    {
        b.ToTable("PrivacyRequests");
        b.HasKey(x => x.Id);
        b.Property(x => x.Type).IsRequired().HasMaxLength(40);
        b.Property(x => x.Reference).IsRequired().HasMaxLength(80);
        b.Property(x => x.Status).IsRequired().HasMaxLength(30);
        b.Property(x => x.ExtensionReason).HasMaxLength(300);
        b.Property(x => x.Outcome).HasMaxLength(500);
        b.Property(x => x.Version).IsConcurrencyToken();
        b.Ignore(x => x.Deadline);
        b.HasIndex(x => new { x.Status, x.ReceivedOn });
    }
}
