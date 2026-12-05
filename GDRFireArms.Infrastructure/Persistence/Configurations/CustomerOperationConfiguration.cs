using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class CustomerOperationConfiguration
    : IEntityTypeConfiguration<CustomerOperation>
{
    public void Configure(
        EntityTypeBuilder<CustomerOperation> builder)
    {
        builder.ToTable("CustomerOperations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Category)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Reference)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.OperationDate)
            .HasColumnType("date");

        builder.HasIndex(x => new
        {
            x.CustomerId,
            x.OperationDate
        });

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
