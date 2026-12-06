using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace GDRFireArms.Infrastructure.Persistence.Configurations;
public sealed class CustomerArchiveBatchConfiguration : IEntityTypeConfiguration<CustomerArchiveBatch>
{
    public void Configure(EntityTypeBuilder<CustomerArchiveBatch> b)
    {
        b.ToTable("CustomerArchiveBatches");
        b.HasKey(x => x.Id);
        b.Property(x => x.OperationDate).HasColumnType("date");
        b.Property(x => x.PdfContent).IsRequired();
        b.HasIndex(x => new { x.CustomerId, x.OperationDate });
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}
public sealed class CustomerOperationDetailConfiguration : IEntityTypeConfiguration<CustomerOperationDetail>
{
    public void Configure(EntityTypeBuilder<CustomerOperationDetail> b)
    {
        b.ToTable("CustomerOperationDetails");
        b.HasKey(x => x.CustomerOperationId);
        b.Property(x => x.CustomerOperationId).ValueGeneratedNever();
        b.HasOne<CustomerOperation>().WithOne().HasForeignKey<CustomerOperationDetail>(x => x.CustomerOperationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CustomerArchiveBatch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.BatchId, x.Position }).IsUnique();
        b.Property(x => x.Product).HasMaxLength(100);
        b.Property(x => x.ProductType).HasMaxLength(100);
        b.Property(x => x.Brand).HasMaxLength(100);
        b.Property(x => x.Model).HasMaxLength(100);
        b.Property(x => x.Caliber).HasMaxLength(100);
        b.Property(x => x.SerialNumber).HasMaxLength(100);
        b.Property(x => x.Quantity).HasPrecision(18,3);
        b.Property(x => x.Unit).HasMaxLength(5);
        b.Property(x => x.DocumentsJson).HasColumnType("jsonb");
    }
}
