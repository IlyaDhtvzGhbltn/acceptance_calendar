using AcceptanceSystem.Application.Features.Tasks.Commands.ActivateTasks;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AcceptanceSystem.Infrastructure.BackgroundJobs;

public sealed class TaskActivationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TaskActivationService> _logger;

    public TaskActivationService(
        IServiceScopeFactory scopeFactory,
        ILogger<TaskActivationService> logger)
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
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                var result = await sender.Send(new ActivateTasksCommand(), stoppingToken);

                if (result.IsSuccess && result.Value.ActivatedCount > 0)
                    _logger.LogInformation("Auto-activated {Count} tasks", result.Value.ActivatedCount);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error during task auto-activation");
            }

            await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
        }
    }
}
