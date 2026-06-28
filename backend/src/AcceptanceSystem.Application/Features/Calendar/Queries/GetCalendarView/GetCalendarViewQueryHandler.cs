using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Calendar.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetCalendarView;

public sealed class GetCalendarViewQueryHandler
    : IRequestHandler<GetCalendarViewQuery, Result<IReadOnlyList<CalendarTaskDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetCalendarViewQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<CalendarTaskDto>>> Handle(
        GetCalendarViewQuery request,
        CancellationToken cancellationToken)
    {
        // Задачи без назначенных дат (ещё не согласованы) в календаре не отображаются.
        var tasks = await _context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => t.PlannedStartDate != null && t.PlannedEndDate != null
                     && t.PlannedStartDate <= request.To
                     && t.PlannedEndDate >= request.From
                     && t.DeletedAt == null)
            .OrderBy(t => t.PlannedStartDate)
            .Select(t => new CalendarTaskDto(
                t.Id,
                t.StageId,
                t.Stage.Contract.Number,
                t.Stage.Contract.SystemName,
                t.Stage.Name,
                t.PlannedStartDate!.Value,
                t.PlannedEndDate!.Value,
                t.Status.ToString(),
                t.CreatedBy.FullName,
                t.IsFinalDate,
                t.Stage.Contract.OwnerId == _currentUser.UserId))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CalendarTaskDto>>(tasks);
    }
}
