namespace AcceptanceSystem.Application.Features.Calendar.Common;

// Окно-пожелание РП на календаре (задача ещё без назначенных дат). Видно всем ролям.
public sealed record DesiredWindowDto(
    Guid Id,
    Guid StageId,
    string ContractNumber,
    string SystemName,
    string StageName,
    DateOnly DesiredStartDate,
    DateOnly DesiredEndDate,
    string Status,
    string CreatedByName,
    bool IsOwner);
