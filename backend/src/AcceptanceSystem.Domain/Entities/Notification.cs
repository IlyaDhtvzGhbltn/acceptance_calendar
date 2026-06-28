using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid UserId { get; private set; }
    public NotificationKind Kind { get; private set; }
    public string Payload { get; private set; } = null!;
    public DateTime? ReadAt { get; private set; }

    // Типизированный ключ дедупа фоновых рассылок (напоминания, просрочка подзадачи); заменил
    // парсинг маркера [TaskId:..]/[SubTaskId:..] из payload. Scalar без FK-навигации: дедупу нужен
    // только id, а реальный FK связал бы удаление задачи/подзадачи с каскадом soft-delete.
    public Guid? TaskId { get; private set; }
    public Guid? SubTaskId { get; private set; }

    public User User { get; private set; } = null!;

    private Notification() { }

    public static Notification Create(
        Guid userId, NotificationKind kind, string payload, Guid? taskId = null, Guid? subTaskId = null)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");

        if (string.IsNullOrWhiteSpace(payload))
            throw new DomainException("Payload is required.");

        return new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Kind = kind,
            Payload = payload,
            TaskId = taskId,
            SubTaskId = subTaskId
        };
    }

    public void MarkAsRead()
    {
        ReadAt ??= DateTime.UtcNow;
    }
}
