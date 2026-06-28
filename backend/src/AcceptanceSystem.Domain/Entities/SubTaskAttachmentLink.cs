using AcceptanceSystem.Domain.Common;

namespace AcceptanceSystem.Domain.Entities;

// Связь M2M «файл задачи → подзадача»: один файл, прикреплённый РП к задаче,
// МП/Админ раздаёт по подзадачам. Сам Attachment остаётся во владении задачи.
public class SubTaskAttachmentLink : BaseEntity
{
    public Guid SubTaskId { get; private set; }
    public Guid AttachmentId { get; private set; }

    public SubTask SubTask { get; private set; } = null!;
    public Attachment Attachment { get; private set; } = null!;

    private SubTaskAttachmentLink() { }

    public static SubTaskAttachmentLink Create(Guid subTaskId, Guid attachmentId)
    {
        if (subTaskId == Guid.Empty)
            throw new DomainException("SubTask is required.");

        if (attachmentId == Guid.Empty)
            throw new DomainException("Attachment is required.");

        return new SubTaskAttachmentLink
        {
            Id = Guid.NewGuid(),
            SubTaskId = subTaskId,
            AttachmentId = attachmentId
        };
    }
}
