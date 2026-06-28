using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcceptanceSystem.Infrastructure.Persistence.Configurations;

public class AcceptanceEventConfiguration : IEntityTypeConfiguration<AcceptanceEvent>
{
    // Нативная Postgres-последовательность для Sequence (объявляется в ApplicationDbContext, реляционный провайдер).
    // Имя явное — на него ссылается nextval в default-выражении.
    public const string SequenceName = "acceptance_events_sequence_seq";

    public void Configure(EntityTypeBuilder<AcceptanceEvent> builder)
    {
        builder.ToTable("acceptance_events");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.TargetType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(r => r.Outcome)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(r => r.Kind)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(r => r.Severity)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(r => r.Comment)
            .HasMaxLength(2000);

        builder.Property(r => r.ActorRole)
            .HasMaxLength(50);

        // Sequence — глобальный монотонный порядок (детерминирует свёртку/тред: CreatedAt совпадает у резолюций одного SaveChanges).
        // Реляционная БД — нативный nextval (атомарно, без гонки конкурентных SaveChanges); InMemory БД-генерацию не поддерживает,
        // там порядок проставляет EventDraining (max+1).
        builder.Property(r => r.Sequence)
            .HasDefaultValueSql($"nextval('{SequenceName}')");

        // Полиморфная привязка к задаче или подзадаче (один из FK заполнен); события удаляются с целью.
        // Без обратной navigation-коллекции: запись добавляется в DbSet при сливе буфера в SaveChanges,
        // минуя graph-fixup уже сохранённой цели.
        builder.HasOne<AcceptanceTask>()
            .WithMany()
            .HasForeignKey(r => r.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<SubTask>()
            .WithMany()
            .HasForeignKey(r => r.SubTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        // Stage/Contract — цели Lifecycle-событий (закрытие этапа/ГК). Cascade: события живут с целью.
        builder.HasOne<Stage>()
            .WithMany()
            .HasForeignKey(r => r.StageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Contract>()
            .WithMany()
            .HasForeignKey(r => r.ContractId)
            .OnDelete(DeleteBehavior.Cascade);

        // Актор события (nullable для системных/фоновых переходов). SetNull — историю не теряем.
        builder.HasOne(r => r.Actor)
            .WithMany()
            .HasForeignKey(r => r.ActorId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(r => r.TaskId);
        builder.HasIndex(r => r.SubTaskId);
        builder.HasIndex(r => r.StageId);
        builder.HasIndex(r => r.ContractId);
        // Уникальный — защита целостности монотонного порядка на уровне БД.
        builder.HasIndex(r => r.Sequence).IsUnique();

        builder.Property<uint>("xmin")
            .IsRowVersion();

        builder.HasQueryFilter(r => r.DeletedAt == null);
    }
}
