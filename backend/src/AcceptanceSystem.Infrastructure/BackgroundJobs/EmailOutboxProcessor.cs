using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Infrastructure.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AcceptanceSystem.Infrastructure.BackgroundJobs;

public sealed class EmailOutboxProcessor : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailOutboxProcessor> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);
    private const int MaxRetries = 3;
    private const int BatchSize = 50;

    public EmailOutboxProcessor(
        IServiceScopeFactory scopeFactory,
        ILogger<EmailOutboxProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var settings = scope.ServiceProvider.GetRequiredService<IOptions<EmailSettings>>();

                if (!settings.Value.Enabled)
                {
                    await Task.Delay(Interval, stoppingToken);
                    continue;
                }

                var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
                var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

                var pending = await context.EmailOutboxEntries
                    .Where(e => e.SentAt == null && e.RetryCount < MaxRetries)
                    .OrderBy(e => e.CreatedAt)
                    .Take(BatchSize)
                    .ToListAsync(stoppingToken);

                foreach (var entry in pending)
                {
                    try
                    {
                        await emailSender.SendAsync(entry.To, entry.Subject, entry.Body, stoppingToken);
                        entry.MarkSent();
                    }
                    // OperationCanceledException = остановка сервиса, не сбой отправки: пробрасываем выше
                    // (внешний catch), не наращивая RetryCount и не помечая ложный dead-letter.
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        entry.MarkFailed(ex.Message);
                        // Исчерпав попытки, письмо больше не попадёт в выборку — отказ окончательный (dead-letter).
                        if (entry.RetryCount >= MaxRetries)
                            _logger.LogError(ex, "Email {Id} to {To} dead-lettered after {Retries} attempts",
                                entry.Id, entry.To, entry.RetryCount);
                        else
                            _logger.LogWarning(ex, "Failed to send email {Id} to {To}", entry.Id, entry.To);
                    }
                }

                if (pending.Count > 0)
                {
                    await context.SaveChangesAsync(stoppingToken);
                    _logger.LogInformation("Processed {Count} email outbox entries", pending.Count);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error in EmailOutboxProcessor");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }
}
