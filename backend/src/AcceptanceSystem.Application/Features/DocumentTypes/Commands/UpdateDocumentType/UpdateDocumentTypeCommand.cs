using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.DocumentTypes.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Commands.UpdateDocumentType;

public sealed record UpdateDocumentTypeCommand(
    Guid Id,
    string Name,
    int OrderNumber,
    bool IsActive,
    bool UsedInModernization,
    bool UsedInMaintenance,
    bool UsedInMaintenanceAdaptive,
    bool RequiredForAnalyst,
    bool RequiredForSre,
    bool RequiredForReleaseManager) : IRequest<Result<DocumentTypeDto>>;
