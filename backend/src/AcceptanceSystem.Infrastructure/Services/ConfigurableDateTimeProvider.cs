using AcceptanceSystem.Application.Common.Interfaces;

namespace AcceptanceSystem.Infrastructure.Services;

internal sealed class ConfigurableDateTimeProvider : IDateTimeProvider
{
    private readonly TimeZoneInfo _businessTimeZone;

    public ConfigurableDateTimeProvider(TimeZoneInfo businessTimeZone)
    {
        _businessTimeZone = businessTimeZone;
    }

    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly Today
    {
        get
        {
            var nowInZone = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _businessTimeZone);
            return DateOnly.FromDateTime(nowInZone);
        }
    }

    public DateOnly ToBusinessDate(DateTime utcDateTime)
    {
        var utc = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, _businessTimeZone));
    }
}
