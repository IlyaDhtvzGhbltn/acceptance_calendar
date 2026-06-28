using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Infrastructure.Auth;
using AcceptanceSystem.Infrastructure.BackgroundJobs;
using AcceptanceSystem.Infrastructure.Calendar;
using AcceptanceSystem.Infrastructure.Email;
using AcceptanceSystem.Infrastructure.Excel;
using AcceptanceSystem.Infrastructure.FileStorage;
using AcceptanceSystem.Infrastructure.Persistence;
using AcceptanceSystem.Infrastructure.Persistence.Interceptors;
using AcceptanceSystem.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AcceptanceSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtProvider, JwtProvider>();
        services.AddSingleton<IWorkingDayService, WorkingDayService>();
        services.AddSingleton<IExcelExportService, ClosedXmlExcelExportService>();

        var timeZoneId = configuration.GetValue<string>("Application:TimeZoneId") ?? "Europe/Moscow";
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        services.AddSingleton<IDateTimeProvider>(new ConfigurableDateTimeProvider(timeZone));

        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddSingleton<SoftDeleteInterceptor>();

        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<SoftDeleteInterceptor>());

            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(
                        typeof(ApplicationDbContext).Assembly.FullName);
                })
                .UseSnakeCaseNamingConvention();
        });

        services.AddScoped<IApplicationDbContext>(provider =>
            provider.GetRequiredService<ApplicationDbContext>());

        services.AddHostedService<TaskActivationService>();
        services.AddHostedService<ReminderService>();

        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddHostedService<EmailOutboxProcessor>();

        services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.SectionName));
        services.AddScoped<IFileStorage, LocalFileStorage>();

        return services;
    }
}
