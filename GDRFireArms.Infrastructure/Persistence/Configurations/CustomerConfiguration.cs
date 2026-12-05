using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration
    : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.BirthPlace)
            .HasMaxLength(150);

        builder.Property(x => x.BirthDate)
            .HasColumnType("date");

        builder.Property(x => x.ResidenceCity)
            .HasMaxLength(150);

        builder.Property(x => x.Address)
            .HasMaxLength(250);

        builder.Property(x => x.PhoneNumber)
            .HasMaxLength(30);

        builder.Ignore(x => x.FullName);

        builder.HasIndex(x => new
        {
            x.LastName,
            x.FirstName
        });
    
        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.IsDeleted)
            .HasDefaultValue(false);

        builder.HasQueryFilter(x => !x.IsDeleted);
}
}

