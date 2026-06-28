using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class SubTaskConfiguration : IEntityTypeConfiguration<SubTask>
{
    public void Configure(EntityTypeBuilder<SubTask> builder)
    {
        builder.HasKey(st => st.Id);

        builder.Property(st => st.Role)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(st => st.Title)
            .IsRequired()
            .HasMaxLength(300);

        // Период подзадачи (DateOnly? → date NULL): начало и конец/крайний срок; Npgsql маппит нативно.
        builder.Property(st => st.StartDate);
        builder.Property(st => st.Deadline);

        builder.Property(st => st.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(st => st.Comment)
            .HasMaxLength(2000);

        builder.Property(st => st.Severity)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(st => st.DismissalReason)
            .HasMaxLength(2000);

        builder.Property(st => st.RemediationState)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(st => st.RemediationResponse)
            .HasMaxLength(2000);

        builder.HasOne(st => st.Task)
            .WithMany(t => t.SubTasks)
            .HasForeignKey(st => st.TaskId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(st => st.Assignee)
            .WithMany()
            .HasForeignKey(st => st.AssigneeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(st => st.DecidedBy)
            .WithMany()
            .HasForeignKey(st => st.DecidedById)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(st => st.RemediationDecidedBy)
            .WithMany()
            .HasForeignKey(st => st.RemediationDecidedById)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(st => st.ParentSubTask)
            .WithMany()
            .HasForeignKey(st => st.ParentSubTaskId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(st => st.TaskId);
        builder.HasIndex(st => st.AssigneeId);
        builder.HasIndex(st => st.ParentSubTaskId);

        builder.Property<uint>("xmin")
            .IsRowVersion();

        builder.HasQueryFilter(st => st.DeletedAt == null);
    }
}
