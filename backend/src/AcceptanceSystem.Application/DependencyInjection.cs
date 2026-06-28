using System.Reflection;
using AcceptanceSystem.Application.Common.Behaviors;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Services;
using AcceptanceSystem.Application.Features.Attachments.Common;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AcceptanceSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        services.AddScoped<INotificationTriggerService, NotificationTriggerService>();
        services.AddScoped<ISlotBlockingService, SlotBlockingService>();
        services.AddScoped<ITaskCompletionService, TaskCompletionService>();
        services.AddScoped<ICascadeDeleteService, CascadeDeleteService>();
        services.AddScoped<IAttachmentAccessResolver, AttachmentAccessResolver>();

        return services;
    }
}
