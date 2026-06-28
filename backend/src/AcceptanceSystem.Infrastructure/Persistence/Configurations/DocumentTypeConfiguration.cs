using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class DocumentTypeConfiguration : IEntityTypeConfiguration<DocumentType>
{
    public void Configure(EntityTypeBuilder<DocumentType> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Name)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(d => d.OrderNumber)
            .IsRequired();

        builder.Property(d => d.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(d => d.UsedInModernization).IsRequired().HasDefaultValue(false);
        builder.Property(d => d.UsedInMaintenance).IsRequired().HasDefaultValue(false);
        builder.Property(d => d.UsedInMaintenanceAdaptive).IsRequired().HasDefaultValue(false);
        builder.Property(d => d.RequiredForAnalyst).IsRequired().HasDefaultValue(false);
        builder.Property(d => d.RequiredForSre).IsRequired().HasDefaultValue(false);
        builder.Property(d => d.RequiredForReleaseManager).IsRequired().HasDefaultValue(false);

        builder.HasIndex(d => d.OrderNumber);

        builder.HasQueryFilter(d => d.DeletedAt == null);
    }
}
