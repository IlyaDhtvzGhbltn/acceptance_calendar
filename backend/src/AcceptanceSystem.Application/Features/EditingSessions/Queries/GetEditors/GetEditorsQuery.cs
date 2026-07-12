using MediatR;

namespace AcceptanceSystem.Application.Features.EditingSessions.Queries.GetEditors;

public record GetEditorsQuery(Guid AttachmentId) : IRequest<GetEditorsResult>;

public record GetEditorsResult(
    string? SessionKey,
    List<EditorInfo> Editors);

public record EditorInfo(
    Guid UserId,
    string UserName,
    DateTime JoinedAt);
