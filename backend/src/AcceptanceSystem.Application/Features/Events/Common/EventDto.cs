using AcceptanceSystem.Application.Features.Attachments.Common;

namespace AcceptanceSystem.Application.Features.Events.Common;

public sealed record EventDto(
    Guid Id,
    string TargetType,
    string Outcome,
    string Kind,
    string? ActorName,
    string? ActorRole,
    string? Comment,
    string? Severity,
    DateTime CreatedAt,
    long Sequence,
    string? EntityName = null)
{
    // Файлы, приложенные на этом событии (круг согласования reject/resubmit); пусто для прочих.
    public IReadOnlyList<AttachmentDto> Attachments { get; init; } = [];
}
