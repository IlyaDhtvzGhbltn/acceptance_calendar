using System.Text;
using System.Text.Json.Serialization;
using AcceptanceSystem.Application;
using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Infrastructure;
using AcceptanceSystem.Infrastructure.Auth;
using AcceptanceSystem.Infrastructure.Persistence;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Web.Middleware;
using AcceptanceSystem.Web.Hubs;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using AcceptanceSystem.Web.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfiguration) =>
    loggerConfiguration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Лимит тела должен покрывать макс. размер файла (UploadAttachmentCommandValidator): иначе Kestrel отбивает
// крупные файлы сырым 413 до валидатора. Запас сверх MaxFileSizeBytes — на multipart-обвязку (границы, заголовки, поля).
const long maxRequestBodyBytes = AttachmentLimits.MaxFileSizeBytes + 1024 * 1024;
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxRequestBodyBytes);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = maxRequestBodyBytes);

var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        $"'{JwtSettings.SectionName}' section is not configured. Check appsettings.json or environment variables.");

if (string.IsNullOrWhiteSpace(jwtSettings.Secret) || jwtSettings.Secret.Length < 32)
    throw new InvalidOperationException("JwtSettings:Secret must be at least 32 characters long.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
            ClockSkew = TimeSpan.Zero
        };
        // Required for SignalR: read token from query string when using WebSocket transport
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAdmin", p => p.RequireRole(RoleNames.Admin));
    options.AddPolicy("RequireMPOrAdmin", p => p.RequireRole(RoleNames.MP, RoleNames.Admin));
    options.AddPolicy("RequireRPOrMPOrAdmin", p => p.RequireRole(RoleNames.RP, RoleNames.MP, RoleNames.Admin));
    options.AddPolicy("RequireExecutor", p => p.RequireRole(RoleNames.SRE, RoleNames.Analyst, RoleNames.ReleaseManager));
    options.AddPolicy("RequireExecutorOrAdmin", p => p.RequireRole(RoleNames.SRE, RoleNames.Analyst, RoleNames.ReleaseManager, RoleNames.Admin));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Add SignalR for real-time collaborative editing
builder.Services.AddSignalR();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Acceptance System API",
        Version = "v1",
        Description = "API for managing acceptance of IT systems under government contracts"
    });

    // Разводим коллизии schema-id у типов с одинаковым коротким именем (например StageDto в Contracts и Stages).
    options.CustomSchemaIds(type => type.FullName);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection")!,
        name: "postgresql",
        tags: ["db", "postgresql"]);

builder.Services.AddCors(options =>
{
    options.AddPolicy("Development", policy =>
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()); // Required for SignalR withCredentials:true
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    if (context.Database.IsRelational())
        await context.Database.MigrateAsync();
    else
        await context.Database.EnsureCreatedAsync();

    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await DataSeeder.SeedAsync(context, passwordHasher);

    if (app.Environment.IsDevelopment())
    {
        await DataSeeder.SeedTestDataAsync(context, passwordHasher);
        await DataSeeder.SeedTestLeadsAsync(context);
    }
}

app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Acceptance System API v1");
    });
    app.UseCors("Development");
}

app.UseSerilogRequestLogging();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<EditingHub>("/hubs/editing");
app.MapHealthChecks("/healthz");

app.Run();

namespace AcceptanceSystem.Web
{
    public partial class Program { }
}
