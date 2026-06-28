using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.DocumentTypes.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Queries.GetDocumentTypes;

public sealed class GetDocumentTypesQueryHandler
    : IRequestHandler<GetDocumentTypesQuery, Result<IReadOnlyList<DocumentTypeDto>>>
{
    private readonly IApplicationDbContext _context;

    public GetDocumentTypesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<DocumentTypeDto>>> Handle(
        GetDocumentTypesQuery request,
        CancellationToken cancellationToken)
    {
        var dtos = await _context.DocumentTypes.AsNoTracking()
            .OrderBy(d => d.OrderNumber).ThenBy(d => d.Name)
            .Select(d => new DocumentTypeDto(
                d.Id, d.Name, d.OrderNumber, d.IsActive,
                d.UsedInModernization, d.UsedInMaintenance, d.UsedInMaintenanceAdaptive,
                d.RequiredForAnalyst, d.RequiredForSre, d.RequiredForReleaseManager))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<DocumentTypeDto>>(dtos);
    }
}
