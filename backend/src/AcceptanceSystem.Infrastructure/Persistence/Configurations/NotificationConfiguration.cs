using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Kind)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(n => n.Payload)
            .IsRequired();

        builder.HasOne(n => n.User)
            .WithMany()
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(n => new { n.UserId, n.CreatedAt })
            .IsDescending(false, true);

        // Дедуп фоновых рассылок (SendReminders/NotifyOverdueSubTasks): фильтр по Kind (равенство)
        // + CreatedAt-окну. Таблица не чистится (soft-delete к уведомлениям не применяется) и растёт —
        // индекс превращает скан в range-выборку.
        builder.HasIndex(n => new { n.Kind, n.CreatedAt });

        builder.Property<uint>("xmin")
            .IsRowVersion();

        builder.HasQueryFilter(n => n.DeletedAt == null);
    }
}
