using MediatR;

namespace AcceptanceSystem.Application.Features.EditingSessions.Commands.Start;

public record StartEditingSessionCommand(
    Guid AttachmentId,
    Guid UserId,
    string UserName) : IRequest<StartEditingSessionResult>;

public record StartEditingSessionResult(
    string SessionKey,
    List<EditorInfo> Editors);

public record EditorInfo(
    Guid UserId,
    string UserName,
    DateTime JoinedAt);
