using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class StageConfiguration : IEntityTypeConfiguration<Stage>
{
    public void Configure(EntityTypeBuilder<Stage> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.OrderNumber)
            .IsRequired();

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(s => s.IsCompleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(s => s.Contract)
            .WithMany(c => c.Stages)
            .HasForeignKey(s => s.ContractId)
            .OnDelete(DeleteBehavior.Restrict);

        // Уникальность среди живых строк: иначе пересоздание этапа с тем же порядковым номером
        // после soft-delete упирается в индекс (см. ContractConfiguration).
        builder.HasIndex(s => new { s.ContractId, s.OrderNumber })
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        builder.Property<uint>("xmin")
            .IsRowVersion();

        builder.HasQueryFilter(s => s.DeletedAt == null);
    }
}
