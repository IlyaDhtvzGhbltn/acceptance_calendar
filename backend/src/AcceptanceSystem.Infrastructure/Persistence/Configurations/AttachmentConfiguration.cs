using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.OwnerType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.OwnerId)
            .IsRequired();

        // Kind и Version заполняются только для документов этапа (см. Attachment.CreateStageDocument).
        builder.Property(a => a.Kind)
            .HasConversion<string>()
            .HasMaxLength(10);

        builder.Property(a => a.OriginalName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(a => a.StoragePath)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.SizeBytes)
            .IsRequired();

        builder.HasOne(a => a.UploadedBy)
            .WithMany()
            .HasForeignKey(a => a.UploadedById)
            .OnDelete(DeleteBehavior.Restrict);

        // Тип документа из справочника комплектности (nullable). DocumentType — soft-delete (как Attachment),
        // удаление используемого типа блокируется в DeleteDocumentTypeCommandHandler (Error.DocumentTypeInUse).
        // SetNull — подстраховка на случай физического удаления типа (обслуживание/миграции), без висячего FK.
        builder.HasOne(a => a.DocumentType)
            .WithMany()
            .HasForeignKey(a => a.DocumentTypeId)
            .OnDelete(DeleteBehavior.SetNull);

        // Событие-вердикт (reject/resubmit/decide-minor), к которому приложен файл.
        // SetNull — при удалении события файл остаётся свободным вложением задачи.
        builder.HasOne<AcceptanceEvent>()
            .WithMany()
            .HasForeignKey(a => a.EventId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(a => new { a.OwnerType, a.OwnerId });

        builder.HasIndex(a => a.DocumentTypeId);

        builder.HasIndex(a => a.EventId);

        // Уникальность версии документа в рамках владельца — только для типизированных
        // документов этапа; свободные вложения (kind IS NULL) под ограничение не попадают.
        builder.HasIndex(a => new { a.OwnerId, a.Kind, a.Version })
            .IsUnique()
            .HasFilter("kind IS NOT NULL");

        builder.HasQueryFilter(a => a.DeletedAt == null);
    }
}
