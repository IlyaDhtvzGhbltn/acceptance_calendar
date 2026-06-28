using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Features.Notifications.Commands.NotifyOverdueSubTasks;
using AcceptanceSystem.Application.Features.Notifications.Commands.SendReminders;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AcceptanceSystem.Infrastructure.BackgroundJobs;

public sealed class ReminderService : BackgroundService
{
    // Фиксированный час суток, не «+24ч от старта» (иначе доставка дрейфует к времени рестарта: ночной деплой → ночные напоминания).
    // 06:00 UTC = 09:00 Europe/Moscow (UTC+3) — начало рабочего дня.
    private static readonly TimeSpan DailyRunUtc = new(6, 0, 0);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<ReminderService> _logger;

    public ReminderService(
        IServiceScopeFactory scopeFactory,
        IDateTimeProvider dateTimeProvider,
        ILogger<ReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                var result = await sender.Send(new SendRemindersCommand(), stoppingToken);

                if (result.IsSuccess && (result.Value.T3Count > 0 || result.Value.T1Count > 0))
                    _logger.LogInformation(
                        "Sent reminders: T-3={T3Count}, T-1={T1Count}",
                        result.Value.T3Count, result.Value.T1Count);

                var overdue = await sender.Send(new NotifyOverdueSubTasksCommand(), stoppingToken);

                if (overdue.IsSuccess && overdue.Value.NotifiedCount > 0)
                    _logger.LogInformation(
                        "Sent subtask overdue notifications: {Count}", overdue.Value.NotifiedCount);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error during reminder processing");
            }

            await Task.Delay(DelayUntilNextRun(_dateTimeProvider.UtcNow), stoppingToken);
        }
    }

    // Pure: задержка до ближайшего DailyRunUtc, всегда (0; 24ч] (без busy-loop). Вынесено отдельно — сам фоновый сервис не покрываем юнит-тестами.
    public static TimeSpan DelayUntilNextRun(DateTime utcNow)
    {
        var todayRun = utcNow.Date + DailyRunUtc;
        var nextRun = utcNow < todayRun ? todayRun : todayRun.AddDays(1);
        return nextRun - utcNow;
    }
}
