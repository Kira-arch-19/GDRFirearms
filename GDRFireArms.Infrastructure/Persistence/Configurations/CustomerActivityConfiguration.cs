using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class CustomerActivityConfiguration
    : IEntityTypeConfiguration<CustomerActivity>
{
    public void Configure(
        EntityTypeBuilder<CustomerActivity> builder)
    {
        builder.ToTable("CustomerActivities");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Action)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => new
        {
            x.CustomerId,
            x.OccurredAt
        });

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
