namespace AcceptanceSystem.Infrastructure.Calendar;

internal sealed record ProductionCalendarData(
    int Year,
    List<string> Holidays,
    List<string> TransferWorkingDays);
