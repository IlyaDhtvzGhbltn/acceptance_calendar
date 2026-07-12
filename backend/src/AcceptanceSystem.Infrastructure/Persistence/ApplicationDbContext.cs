using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Persistence;
using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentUserService? _currentUser;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUserService? currentUser = null)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Stage> Stages => Set<Stage>();
    public DbSet<AcceptanceTask> AcceptanceTasks => Set<AcceptanceTask>();
    public DbSet<SubTask> SubTasks => Set<SubTask>();
    public DbSet<SubTaskAttachmentLink> SubTaskAttachmentLinks => Set<SubTaskAttachmentLink>();
    public DbSet<SubTaskTemplate> SubTaskTemplates => Set<SubTaskTemplate>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public DbSet<AcceptanceEvent> Events => Set<AcceptanceEvent>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<EmailOutbox> EmailOutboxEntries => Set<EmailOutbox>();
    public DbSet<EditingSession> EditingSessions => Set<EditingSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Нативная последовательность для AcceptanceEvent.Sequence (атомарный nextval). Только на реляционном провайдере —
        // InMemory (интеграционные тесты) её не поддерживает, там порядок проставляет EventDraining вручную.
        if (Database.IsRelational())
            modelBuilder.HasSequence<long>(Configurations.AcceptanceEventConfiguration.SequenceName);

        base.OnModelCreating(modelBuilder);
    }

    // Слив резолюций — на корневых перегрузках SaveChanges (прочие делегируют им), чтобы покрыть sync и async пути.
    // Иначе sync SaveChanges потерял бы буфер при сохранённом (денормализованном) статусе — рассинхрон «статус = проекция».
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EventDraining.Drain(this, _currentUser);
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EventDraining.Drain(this, _currentUser);
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
