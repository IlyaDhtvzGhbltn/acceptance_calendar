using AcceptanceSystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Contract> Contracts { get; }
    DbSet<Attachment> Attachments { get; }
    DbSet<Stage> Stages { get; }
    DbSet<AcceptanceTask> AcceptanceTasks { get; }
    DbSet<SubTask> SubTasks { get; }
    DbSet<SubTaskAttachmentLink> SubTaskAttachmentLinks { get; }
    DbSet<SubTaskTemplate> SubTaskTemplates { get; }
    DbSet<DocumentType> DocumentTypes { get; }
    DbSet<AcceptanceEvent> Events { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<EmailOutbox> EmailOutboxEntries { get; }
    DbSet<EditingSession> EditingSessions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
