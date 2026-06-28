using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class SubTaskAttachmentLinkConfiguration : IEntityTypeConfiguration<SubTaskAttachmentLink>
{
    public void Configure(EntityTypeBuilder<SubTaskAttachmentLink> builder)
    {
        builder.HasKey(l => l.Id);

        // Один и тот же файл не привязывается к одной подзадаче дважды.
        builder.HasIndex(l => new { l.SubTaskId, l.AttachmentId })
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        builder.HasOne(l => l.SubTask)
            .WithMany()
            .HasForeignKey(l => l.SubTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(l => l.Attachment)
            .WithMany()
            .HasForeignKey(l => l.AttachmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasQueryFilter(l => l.DeletedAt == null);
    }
}
