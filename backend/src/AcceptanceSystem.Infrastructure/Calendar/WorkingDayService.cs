using System.Globalization;
using System.Text.Json;
using AcceptanceSystem.Application.Common.Interfaces;

namespace AcceptanceSystem.Infrastructure.Calendar;

public sealed class WorkingDayService : IWorkingDayService
{
    private readonly HashSet<DateOnly> _holidays;
    private readonly HashSet<DateOnly> _transferWorkingDays;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public WorkingDayService()
    {
        _holidays = new HashSet<DateOnly>();
        _transferWorkingDays = new HashSet<DateOnly>();

        var dataDir = Path.Combine(AppContext.BaseDirectory, "Calendar", "Data");
        if (!Directory.Exists(dataDir))
            throw new DirectoryNotFoundException(
                $"Production calendar data directory not found: {dataDir}");

        foreach (var file in Directory.GetFiles(dataDir, "production-calendar-*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var data = JsonSerializer.Deserialize<ProductionCalendarData>(json, JsonOptions);
                if (data is null) continue;

                foreach (var h in data.Holidays)
                    _holidays.Add(DateOnly.ParseExact(h, "yyyy-MM-dd", CultureInfo.InvariantCulture));

                foreach (var t in data.TransferWorkingDays)
                    _transferWorkingDays.Add(DateOnly.ParseExact(t, "yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            catch (Exception ex) when (ex is JsonException or FormatException)
            {
                throw new InvalidOperationException(
                    $"Failed to load production calendar from {Path.GetFileName(file)}", ex);
            }
        }
    }

    public bool IsWorkingDay(DateOnly date)
    {
        if (_transferWorkingDays.Contains(date))
            return true;

        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return false;

        if (_holidays.Contains(date))
            return false;

        return true;
    }

    public bool IsHoliday(DateOnly date)
    {
        return _holidays.Contains(date);
    }

    public DateOnly AddWorkingDays(DateOnly from, int days)
    {
        if (days <= 0) return from;

        var current = from;
        var counted = 0;
        var iterations = 0;
        while (counted < days)
        {
            if (++iterations > 365)
                throw new InvalidOperationException(
                    $"Safety limit: could not find {days} working days after {from}.");
            current = current.AddDays(1);
            if (IsWorkingDay(current))
                counted++;
        }
        return current;
    }

    public DateOnly SubtractWorkingDays(DateOnly from, int days)
    {
        if (days <= 0) return from;

        var current = from;
        var counted = 0;
        var iterations = 0;
        while (counted < days)
        {
            if (++iterations > 365)
                throw new InvalidOperationException(
                    $"Safety limit: could not find {days} working days before {from}.");
            current = current.AddDays(-1);
            if (IsWorkingDay(current))
                counted++;
        }
        return current;
    }

    public IReadOnlyList<DateOnly> GetWorkingDaysInRange(DateOnly from, DateOnly to)
    {
        var result = new List<DateOnly>();
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            if (IsWorkingDay(d))
                result.Add(d);
        }
        return result;
    }
}
