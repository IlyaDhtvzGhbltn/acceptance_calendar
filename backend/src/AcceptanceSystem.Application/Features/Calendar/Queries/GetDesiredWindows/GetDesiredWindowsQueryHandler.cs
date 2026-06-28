using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Calendar.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetDesiredWindows;

public sealed class GetDesiredWindowsQueryHandler
    : IRequestHandler<GetDesiredWindowsQuery, Result<IReadOnlyList<DesiredWindowDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetDesiredWindowsQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<DesiredWindowDto>>> Handle(
        GetDesiredWindowsQuery request,
        CancellationToken cancellationToken)
    {
        // Только задачи без назначенных дат (до согласования) с заданным окном-пожеланием.
        // Не блокирует слоты — это лишь ориентир, видимый всем ролям.
        var windows = await _context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => t.DesiredStartDate != null && t.DesiredEndDate != null
                     // Плановых дат ещё нет: иначе задача уже видна реальным событием (GetCalendarView).
                     && t.PlannedStartDate == null
                     // Только ожидающие согласования: после отклонения окно уходит и вернётся при переотправке (снова PendingValidation).
                     && t.Status == TaskStatus.PendingValidation
                     && t.DesiredStartDate <= request.To
                     && t.DesiredEndDate >= request.From
                     && t.DeletedAt == null)
            .OrderBy(t => t.DesiredStartDate)
            .Select(t => new DesiredWindowDto(
                t.Id,
                t.StageId,
                t.Stage.Contract.Number,
                t.Stage.Contract.SystemName,
                t.Stage.Name,
                t.DesiredStartDate!.Value,
                t.DesiredEndDate!.Value,
                t.Status.ToString(),
                t.CreatedBy.FullName,
                t.Stage.Contract.OwnerId == _currentUser.UserId))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<DesiredWindowDto>>(windows);
    }
}
