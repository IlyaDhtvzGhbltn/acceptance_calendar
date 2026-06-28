using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Calendar.Common;
using AcceptanceSystem.Domain.Constants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetAvailableSlots;

public sealed class GetAvailableSlotsQueryHandler
    : IRequestHandler<GetAvailableSlotsQuery, Result<IReadOnlyList<DateSlotDto>>>
{
    private readonly IApplicationDbContext _context;
    private readonly IWorkingDayService _workingDayService;
    private readonly ISlotBlockingService _slotBlockingService;
    private readonly ICurrentUserService _currentUser;

    public GetAvailableSlotsQueryHandler(
        IApplicationDbContext context,
        IWorkingDayService workingDayService,
        ISlotBlockingService slotBlockingService,
        ICurrentUserService currentUser)
    {
        _context = context;
        _workingDayService = workingDayService;
        _slotBlockingService = slotBlockingService;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<DateSlotDto>>> Handle(
        GetAvailableSlotsQuery request,
        CancellationToken cancellationToken)
    {
        var from = request.From;
        var to = request.To;

        var blockedRanges = await _slotBlockingService.GetBlockedRangesAsync(from, to, cancellationToken);

        TaskStatus[] activeStatuses =
        [
            TaskStatus.PendingValidation,
            TaskStatus.Validated,
            TaskStatus.Active,
            TaskStatus.HasComments,
            TaskStatus.Completed
        ];

        var bookedRanges = await _context.AcceptanceTasks
            .AsNoTracking()
            .Where(t => t.PlannedStartDate <= to
                     && t.PlannedEndDate >= from
                     && t.DeletedAt == null
                     && activeStatuses.Contains(t.Status))
            .Select(t => new { t.PlannedStartDate, t.PlannedEndDate })
            .ToListAsync(cancellationToken);

        var slots = new List<DateSlotDto>();

        for (var day = from; day <= to; day = day.AddDays(1))
        {
            DateSlotStatus status;

            if (!_workingDayService.IsWorkingDay(day))
            {
                status = _workingDayService.IsHoliday(day)
                    ? DateSlotStatus.Holiday
                    : DateSlotStatus.Weekend;
            }
            else if (bookedRanges.Any(r => day >= r.PlannedStartDate && day <= r.PlannedEndDate))
            {
                status = DateSlotStatus.Booked;
            }
            else if (_currentUser.Role == RoleNames.RP
                     && blockedRanges.Any(r => day >= r.BlockStart && day <= r.BlockEnd))
            {
                status = DateSlotStatus.Blocked;
            }
            else
            {
                status = DateSlotStatus.Free;
            }

            slots.Add(new DateSlotDto(day, status.ToString()));
        }

        return Result.Success<IReadOnlyList<DateSlotDto>>(slots);
    }
}
