using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class SubTaskTemplateConfiguration : IEntityTypeConfiguration<SubTaskTemplate>
{
    public void Configure(EntityTypeBuilder<SubTaskTemplate> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Role)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(t => t.Title)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(t => t.IsDefault)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(t => t.CreatedBy)
            .WithMany()
            .HasForeignKey(t => t.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => t.Role);

        builder.HasQueryFilter(t => t.DeletedAt == null);
    }
}
