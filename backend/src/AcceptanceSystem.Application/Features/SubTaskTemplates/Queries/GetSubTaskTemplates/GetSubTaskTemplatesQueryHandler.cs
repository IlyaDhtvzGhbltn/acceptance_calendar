using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Queries.GetSubTaskTemplates;

public sealed class GetSubTaskTemplatesQueryHandler
    : IRequestHandler<GetSubTaskTemplatesQuery, Result<IReadOnlyList<SubTaskTemplateDto>>>
{
    private readonly IApplicationDbContext _context;

    public GetSubTaskTemplatesQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<SubTaskTemplateDto>>> Handle(
        GetSubTaskTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.SubTaskTemplates.AsNoTracking().AsQueryable();

        if (request.Role.HasValue)
            query = query.Where(t => t.Role == request.Role.Value);

        var dtos = await query
            .OrderBy(t => t.Role).ThenBy(t => t.Title)
            .Select(t => new SubTaskTemplateDto(
                t.Id, t.Role.ToString(), t.Title, t.IsDefault, t.CreatedBy.FullName, t.CreatedAt))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<SubTaskTemplateDto>>(dtos);
    }
}
