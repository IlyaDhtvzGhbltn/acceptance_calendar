using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Calendar.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetPsiWindows;

public sealed class GetPsiWindowsQueryHandler
    : IRequestHandler<GetPsiWindowsQuery, Result<IReadOnlyList<PsiWindowDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetPsiWindowsQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<PsiWindowDto>>> Handle(
        GetPsiWindowsQuery request,
        CancellationToken cancellationToken)
    {
        // Задачи в стадии ПСИ с заданными датами-пожеланием. Не блокирует слоты —
        // «призрачный» интервал, видимый всем ролям (образец — GetDesiredWindows).
        var windows = await _context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => t.PsiStartDate != null && t.PsiEndDate != null
                     && (t.Status == TaskStatus.PsiDatesPendingValidation
                         || t.Status == TaskStatus.PsiScheduled)
                     && t.PsiStartDate <= request.To
                     && t.PsiEndDate >= request.From
                     && t.DeletedAt == null)
            .OrderBy(t => t.PsiStartDate)
            .Select(t => new PsiWindowDto(
                t.Id,
                t.StageId,
                t.Stage.Contract.Number,
                t.Stage.Contract.SystemName,
                t.Stage.Name,
                t.PsiStartDate!.Value,
                t.PsiEndDate!.Value,
                t.Status.ToString(),
                t.CreatedBy.FullName,
                t.Stage.Contract.OwnerId == _currentUser.UserId))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<PsiWindowDto>>(windows);
    }
}
