using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class AcceptanceTaskConfiguration : IEntityTypeConfiguration<AcceptanceTask>
{
    public void Configure(EntityTypeBuilder<AcceptanceTask> builder)
    {
        builder.ToTable("tasks");

        builder.HasKey(t => t.Id);

        // Даты назначаются МП при согласовании, поэтому до него null.
        builder.Property(t => t.PlannedStartDate);

        builder.Property(t => t.PlannedEndDate);

        // Окно-пожелание РП — необязательное, до согласования.
        builder.Property(t => t.DesiredStartDate);

        builder.Property(t => t.DesiredEndDate);

        builder.Property(t => t.IsFinalDate)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(t => t.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(t => t.RejectionComment)
            .HasMaxLength(2000);

        // Стадия ПСИ: даты-пожелание (слоты не блокируют), признак круга-допоказа, ссылка на запись.
        builder.Property(t => t.PsiStartDate);

        builder.Property(t => t.PsiEndDate);

        builder.Property(t => t.IsPsiRound)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(t => t.PsiRecordLink)
            .HasMaxLength(2000);

        builder.HasOne(t => t.Stage)
            .WithMany(s => s.Tasks)
            .HasForeignKey(t => t.StageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.ParentTask)
            .WithOne(t => t.ChildTask)
            .HasForeignKey<AcceptanceTask>(t => t.ParentTaskId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.RootTask)
            .WithMany()
            .HasForeignKey(t => t.RootTaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.CreatedBy)
            .WithMany()
            .HasForeignKey(t => t.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.ValidatedBy)
            .WithMany()
            .HasForeignKey(t => t.ValidatedById)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(t => new { t.StageId, t.Status });
        builder.HasIndex(t => new { t.PlannedStartDate, t.PlannedEndDate });
        builder.HasIndex(t => t.RootTaskId);
        builder.HasIndex(t => t.CreatedById);
        // Один НЕ-отменённый круг доработки на родителя. Отменённый круг (Cancelled) освобождает
        // слот, чтобы можно было создать новый круг по тому же замечанию (родитель остаётся HasComments).
        builder.HasIndex(t => t.ParentTaskId)
            .IsUnique()
            .HasFilter("parent_task_id IS NOT NULL AND deleted_at IS NULL AND status <> 'Cancelled'");

        builder.Property<uint>("xmin")
            .IsRowVersion();

        builder.HasQueryFilter(t => t.DeletedAt == null);
    }
}
