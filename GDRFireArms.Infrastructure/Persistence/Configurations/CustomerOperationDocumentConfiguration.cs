using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GDRFireArms.Infrastructure.Persistence.Configurations;

public class CustomerOperationDocumentConfiguration
    : IEntityTypeConfiguration<CustomerOperationDocument>
{
    public void Configure(
        EntityTypeBuilder<CustomerOperationDocument> builder)
    {
        builder.ToTable("CustomerOperationDocuments");

        builder.HasKey(x => new
        {
            x.CustomerOperationId,
            x.CustomerDocumentId
        });

        builder.HasOne<CustomerOperation>()
            .WithMany()
            .HasForeignKey(x => x.CustomerOperationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<CustomerDocument>()
            .WithMany()
            .HasForeignKey(x => x.CustomerDocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
