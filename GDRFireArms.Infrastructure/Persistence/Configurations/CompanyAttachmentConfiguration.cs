using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class CompanyAttachmentConfiguration
    : IEntityTypeConfiguration<CompanyAttachment>
{
    public void Configure(
        EntityTypeBuilder<CompanyAttachment> builder)
    {
        builder.ToTable("CompanyAttachments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OriginalFileName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.StoredFileName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.HasIndex(x => x.StoredFileName)
            .IsUnique();

        builder.HasIndex(x => x.CreatedAt);
    }
}
