namespace AcceptanceSystem.Application.Features.DocumentTypes.Common;

public sealed record DocumentTypeDto(
    Guid Id,
    string Name,
    int OrderNumber,
    bool IsActive,
    bool UsedInModernization,
    bool UsedInMaintenance,
    bool UsedInMaintenanceAdaptive,
    bool RequiredForAnalyst,
    bool RequiredForSre,
    bool RequiredForReleaseManager);
