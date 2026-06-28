using AcceptanceSystem.Application.Features.Attachments.Common;

namespace AcceptanceSystem.Application.Features.Tasks.Common;

// Одно событие круга согласования: подача РП либо решение МП (отклонение/согласование).
public sealed record ValidationRoundEventDto(
    string Kind,            // "Submission" | "Rejection" | "Approval"
    string ActorName,
    string ActorRole,
    DateTime CreatedAt,
    string? Comment,
    IReadOnlyList<AttachmentDto> Attachments);

// Один круг согласования: подача и (если уже есть) решение МП.
public sealed record ValidationRoundDto(
    int RoundNumber,
    ValidationRoundEventDto Submission,
    ValidationRoundEventDto? Decision);

// Тред согласования задачи. IsArchived = валидация пройдена (статус вне круга) → вкладка read-only.
public sealed record ValidationThreadDto(
    IReadOnlyList<ValidationRoundDto> Rounds,
    bool IsArchived);
