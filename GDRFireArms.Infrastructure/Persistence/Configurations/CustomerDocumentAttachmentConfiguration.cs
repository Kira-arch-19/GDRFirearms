using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class CustomerDocumentAttachmentConfiguration
    : IEntityTypeConfiguration<CustomerDocumentAttachment>
{
    public void Configure(
        EntityTypeBuilder<CustomerDocumentAttachment> builder)
    {
        builder.ToTable("CustomerDocumentAttachments");
        builder.HasQueryFilter(x => !x.IsDeleted);
        builder.Property(x => x.IsDeleted).HasDefaultValue(false);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OriginalFileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.StoredFileName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ContentType)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasOne(x => x.Document)
            .WithMany()
            .HasForeignKey(x => x.CustomerDocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CustomerDocumentId);

        builder.HasIndex(x => x.StoredFileName)
            .IsUnique();
    }
}
