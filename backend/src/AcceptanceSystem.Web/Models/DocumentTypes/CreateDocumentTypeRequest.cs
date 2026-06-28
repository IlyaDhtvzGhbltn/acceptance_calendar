namespace AcceptanceSystem.Web.Models.DocumentTypes;

public sealed record CreateDocumentTypeRequest(
    string Name,
    int OrderNumber,
    bool IsActive,
    bool UsedInModernization,
    bool UsedInMaintenance,
    bool UsedInMaintenanceAdaptive,
    bool RequiredForAnalyst,
    bool RequiredForSre,
    bool RequiredForReleaseManager);
