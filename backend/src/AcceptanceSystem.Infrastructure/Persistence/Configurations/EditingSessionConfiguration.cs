using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class EditingSessionConfiguration : IEntityTypeConfiguration<EditingSession>
{
    public void Configure(EntityTypeBuilder<EditingSession> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.AttachmentId)
            .IsRequired();

        builder.Property(e => e.UserId)
            .IsRequired();

        builder.Property(e => e.UserName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(e => e.SessionKey)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(e => e.StartedAt)
            .IsRequired();

        builder.Property(e => e.LastActivityAt)
            .IsRequired();

        // Foreign keys
        builder.HasOne(e => e.Attachment)
            .WithMany()
            .HasForeignKey(e => e.AttachmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Index for finding active sessions by attachment
        builder.HasIndex(e => e.AttachmentId);
        
        // Index for finding sessions by user
        builder.HasIndex(e => e.UserId);
        
        // Index for cleanup (find old sessions)
        builder.HasIndex(e => e.StartedAt);
    }
}
