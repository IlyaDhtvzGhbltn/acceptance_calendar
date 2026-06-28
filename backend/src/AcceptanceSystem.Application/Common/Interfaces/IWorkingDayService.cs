namespace AcceptanceSystem.Application.Common.Interfaces;

public interface IWorkingDayService
{
    bool IsWorkingDay(DateOnly date);
    bool IsHoliday(DateOnly date);
    DateOnly AddWorkingDays(DateOnly from, int days);
    DateOnly SubtractWorkingDays(DateOnly from, int days);
    IReadOnlyList<DateOnly> GetWorkingDaysInRange(DateOnly from, DateOnly to);
}
