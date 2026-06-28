using AcceptanceSystem.Domain.Common;

namespace AcceptanceSystem.Domain.Entities;

public class EmailOutbox : BaseEntity
{
    public Guid NotificationId { get; private set; }
    public string To { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public DateTime? SentAt { get; private set; }
    public string? Error { get; private set; }
    public int RetryCount { get; private set; }

    public Notification Notification { get; private set; } = null!;

    private EmailOutbox() { }

    public static EmailOutbox Create(Guid notificationId, string to, string subject, string body)
    {
        if (notificationId == Guid.Empty)
            throw new DomainException("Notification is required.");
        if (string.IsNullOrWhiteSpace(to))
            throw new DomainException("Recipient email is required.");
        if (string.IsNullOrWhiteSpace(subject))
            throw new DomainException("Subject is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("Body is required.");

        return new EmailOutbox
        {
            Id = Guid.NewGuid(),
            NotificationId = notificationId,
            To = to,
            Subject = subject,
            Body = body
        };
    }

    public void MarkSent()
    {
        SentAt = DateTime.UtcNow;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        Error = error;
        RetryCount++;
    }
}
