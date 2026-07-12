using MediatR;

namespace AcceptanceSystem.Application.Features.EditingSessions.Commands.End;

public record EndEditingSessionCommand(
    Guid AttachmentId,
    Guid UserId) : IRequest<EndEditingSessionResult>;

public record EndEditingSessionResult(
    bool Success,
    List<EditorInfo>? RemainingEditors);

public record EditorInfo(
    Guid UserId,
    string UserName,
    DateTime JoinedAt);
