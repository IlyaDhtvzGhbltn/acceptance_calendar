using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.DocumentTypes.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using MediatR;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Commands.CreateDocumentType;

public sealed class CreateDocumentTypeCommandHandler
    : IRequestHandler<CreateDocumentTypeCommand, Result<DocumentTypeDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public CreateDocumentTypeCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<DocumentTypeDto>> Handle(
        CreateDocumentTypeCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<DocumentTypeDto>(Error.DocumentTypeNotFound);

        var documentType = DocumentType.Create(
            request.Name, request.OrderNumber, request.IsActive,
            request.UsedInModernization, request.UsedInMaintenance, request.UsedInMaintenanceAdaptive,
            request.RequiredForAnalyst, request.RequiredForSre, request.RequiredForReleaseManager);

        _context.DocumentTypes.Add(documentType);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectDocumentTypeDtoAsync(documentType.Id, cancellationToken));
    }
}
