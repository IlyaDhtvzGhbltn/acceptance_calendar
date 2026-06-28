using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.DeleteSubTaskTemplate;

public sealed class DeleteSubTaskTemplateCommandHandler
    : IRequestHandler<DeleteSubTaskTemplateCommand, Result>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public DeleteSubTaskTemplateCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(
        DeleteSubTaskTemplateCommand request,
        CancellationToken cancellationToken)
    {
        // Доп. рубеж: эндпоинт уже гейтит RequireMPOrAdmin (403 до хендлера). NotFound намеренно —
        // не заводим Forbidden+маппинг ради недостижимой ветки.
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure(Error.SubTaskTemplateNotFound);

        var template = await _context.SubTaskTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        if (template is null)
            return Result.Failure(Error.SubTaskTemplateNotFound);

        if (template.IsDefault)
            return Result.Failure(Error.SubTaskTemplateIsDefault);

        _context.SubTaskTemplates.Remove(template);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
