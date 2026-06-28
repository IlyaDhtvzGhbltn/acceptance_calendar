namespace AcceptanceSystem.Infrastructure.Email;

public sealed class EmailSettings
{
    public const string SectionName = "Email";
    public bool Enabled { get; init; }
    public string SmtpHost { get; init; } = "localhost";
    public int SmtpPort { get; init; } = 587;
    public bool UseSsl { get; init; }
    public string SenderEmail { get; init; } = "noreply@acceptance-system.local";
    public string SenderName { get; init; } = "Система приёмки";
    public string? Username { get; init; }
    public string? Password { get; init; }
}
