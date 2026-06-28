using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Commands.DeleteDocumentType;

public sealed class DeleteDocumentTypeCommandHandler
    : IRequestHandler<DeleteDocumentTypeCommand, Result>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public DeleteDocumentTypeCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(
        DeleteDocumentTypeCommand request,
        CancellationToken cancellationToken)
    {
        // Доп. рубеж: эндпоинт уже гейтит RequireMPOrAdmin (403 до хендлера). NotFound намеренно —
        // не заводим Forbidden+маппинг ради недостижимой ветки.
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure(Error.DocumentTypeNotFound);

        var documentType = await _context.DocumentTypes
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken);

        if (documentType is null)
            return Result.Failure(Error.DocumentTypeNotFound);

        // Тип — soft-delete; нельзя оставить вложения с висячей ссылкой на удалённый тип.
        // Query-filter вложений (DeletedAt == null) — блокируют только живые ссылки.
        var inUse = await _context.Attachments
            .AnyAsync(a => a.DocumentTypeId == request.Id, cancellationToken);

        if (inUse)
            return Result.Failure(Error.DocumentTypeInUse);

        _context.DocumentTypes.Remove(documentType);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
