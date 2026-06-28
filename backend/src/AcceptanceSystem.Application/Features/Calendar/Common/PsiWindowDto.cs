namespace AcceptanceSystem.Application.Features.Calendar.Common;

// Окно ПСИ на календаре (даты-пожелание стадии ПСИ). Не блокирует слоты, видно всем ролям.
public sealed record PsiWindowDto(
    Guid Id,
    Guid StageId,
    string ContractNumber,
    string SystemName,
    string StageName,
    DateOnly PsiStartDate,
    DateOnly PsiEndDate,
    string Status,
    string CreatedByName,
    bool IsOwner);
