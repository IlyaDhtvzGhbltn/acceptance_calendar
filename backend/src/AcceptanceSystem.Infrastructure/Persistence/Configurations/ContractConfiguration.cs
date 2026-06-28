using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Number)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.EisLink)
            .HasMaxLength(500);

        builder.Property(c => c.SystemName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.Kind)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(c => c.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.HasOne(c => c.Owner)
            .WithMany()
            .HasForeignKey(c => c.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Уникальность среди живых строк: soft-delete оставляет строку, без фильтра пересоздание
        // номера после удаления упирается в индекс (хендлер не видит удалённый под query-filter).
        builder.HasIndex(c => c.Number)
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        builder.Property<uint>("xmin")
            .IsRowVersion();

        builder.HasQueryFilter(c => c.DeletedAt == null);
    }
}
