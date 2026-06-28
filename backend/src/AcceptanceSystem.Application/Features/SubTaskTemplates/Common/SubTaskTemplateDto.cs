namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Common;

public sealed record SubTaskTemplateDto(
    Guid Id,
    string Role,
    string Title,
    bool IsDefault,
    string CreatedByName,
    DateTime CreatedAt);
