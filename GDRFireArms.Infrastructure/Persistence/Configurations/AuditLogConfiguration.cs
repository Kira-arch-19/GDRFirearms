using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration
    : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.UserName)
            .HasMaxLength(256);

        builder.Property(x => x.Action)
            .HasMaxLength(150);

        builder.Property(x => x.Controller)
            .HasMaxLength(150);

        builder.Property(x => x.HttpMethod)
            .HasMaxLength(10);

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => x.UserId);
    }
}
