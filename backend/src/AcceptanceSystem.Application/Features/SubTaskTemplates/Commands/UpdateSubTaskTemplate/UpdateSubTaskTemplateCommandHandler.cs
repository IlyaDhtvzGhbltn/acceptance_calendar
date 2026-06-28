using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.UpdateSubTaskTemplate;

public sealed class UpdateSubTaskTemplateCommandHandler
    : IRequestHandler<UpdateSubTaskTemplateCommand, Result<SubTaskTemplateDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public UpdateSubTaskTemplateCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<SubTaskTemplateDto>> Handle(
        UpdateSubTaskTemplateCommand request,
        CancellationToken cancellationToken)
    {
        // Доп. рубеж: эндпоинт уже гейтит RequireMPOrAdmin (403 до хендлера). NotFound намеренно —
        // не заводим Forbidden+маппинг ради недостижимой ветки.
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<SubTaskTemplateDto>(Error.SubTaskTemplateNotFound);

        var template = await _context.SubTaskTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        if (template is null)
            return Result.Failure<SubTaskTemplateDto>(Error.SubTaskTemplateNotFound);

        template.Update(request.Title);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskTemplateDtoAsync(template.Id, cancellationToken));
    }
}
