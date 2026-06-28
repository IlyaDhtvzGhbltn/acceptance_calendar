using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.CreateSubTaskTemplate;

public sealed class CreateSubTaskTemplateCommandHandler
    : IRequestHandler<CreateSubTaskTemplateCommand, Result<SubTaskTemplateDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public CreateSubTaskTemplateCommandHandler(
        IApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<SubTaskTemplateDto>> Handle(
        CreateSubTaskTemplateCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.Role is not (RoleNames.MP or RoleNames.Admin))
            return Result.Failure<SubTaskTemplateDto>(Error.SubTaskTemplateNotFound);

        var template = SubTaskTemplate.Create(request.Role, request.Title, _currentUser.UserId);

        _context.SubTaskTemplates.Add(template);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(await _context.ProjectSubTaskTemplateDtoAsync(template.Id, cancellationToken));
    }
}
