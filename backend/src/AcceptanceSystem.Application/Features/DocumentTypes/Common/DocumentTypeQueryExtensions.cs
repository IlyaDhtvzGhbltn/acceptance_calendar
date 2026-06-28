using AcceptanceSystem.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Common;

internal static class DocumentTypeQueryExtensions
{
    internal static async Task<DocumentTypeDto> ProjectDocumentTypeDtoAsync(
        this IApplicationDbContext context, Guid documentTypeId, CancellationToken ct) =>
        await context.DocumentTypes.AsNoTracking()
            .Where(d => d.Id == documentTypeId)
            .Select(d => new DocumentTypeDto(
                d.Id, d.Name, d.OrderNumber, d.IsActive,
                d.UsedInModernization, d.UsedInMaintenance, d.UsedInMaintenanceAdaptive,
                d.RequiredForAnalyst, d.RequiredForSre, d.RequiredForReleaseManager))
            .FirstAsync(ct);
}
