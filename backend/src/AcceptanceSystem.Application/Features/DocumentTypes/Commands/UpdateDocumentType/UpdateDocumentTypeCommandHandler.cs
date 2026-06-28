using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.DocumentTypes.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Commands.UpdateDocumentType;

public sealed class UpdateDocumentTypeCommandHandler
    : IRequestHandler<UpdateDocumentTypeCommand, Result<DocumentTypeDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public UpdateDocumentTypeCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<DocumentTypeDto>> Handle(
        UpdateDocumentTypeCommand request,
        CancellationToken cancellationToken)
    {
        // Доп. рубеж: эндпоинт уже гейтит RequireMPOrAdmin (403 до хендлера). NotFound намеренно —
        // не заводим Forbidden+маппинг ради недостижимой ветки.
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<DocumentTypeDto>(Error.DocumentTypeNotFound);

        var documentType = await _context.DocumentTypes
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken);

        if (documentType is null)
            return Result.Failure<DocumentTypeDto>(Error.DocumentTypeNotFound);

        documentType.Update(
            request.Name, request.OrderNumber, request.IsActive,
            request.UsedInModernization, request.UsedInMaintenance, request.UsedInMaintenanceAdaptive,
            request.RequiredForAnalyst, request.RequiredForSre, request.RequiredForReleaseManager);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectDocumentTypeDtoAsync(documentType.Id, cancellationToken));
    }
}
