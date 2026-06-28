namespace AcceptanceSystem.Application.Features.Tasks.Common;

public sealed record TaskCommentDto(
    string Role,
    string AssigneeName,
    string Comment,
    // Для приёмки-с-замечаниями: РП видит и отвечает на мелкие из вкладки «Информация».
    Guid SubTaskId,
    string? Severity,
    string? RemediationState,
    string? RemediationResponse);
