using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class CustomerDocumentConfiguration
    : IEntityTypeConfiguration<CustomerDocument>
{
    public void Configure(
        EntityTypeBuilder<CustomerDocument> builder)
    {
        builder.ToTable("CustomerDocuments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type)
            .IsRequired();

        builder.Property(x => x.DocumentNumber)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.IssuedBy)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.IssueDate)
            .HasColumnType("date");

        builder.Property(x => x.ExpirationDate)
            .HasColumnType("date");

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CustomerId);
    }
}
