using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class DocumentConfiguration
    : IEntityTypeConfiguration<AdministrativeDocument>
{
    public void Configure(
        EntityTypeBuilder<AdministrativeDocument> builder)
    {
        builder.ToTable("Documents");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.IssuePlace)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.IssuedAt)
            .IsRequired();

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.IssuedAt);
    }
}