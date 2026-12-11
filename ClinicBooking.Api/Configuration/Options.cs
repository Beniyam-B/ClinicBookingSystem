using System.ComponentModel.DataAnnotations;

namespace ClinicBooking.Api.Configuration;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    [Required] public string Issuer { get; set; } = string.Empty;
    [Required] public string Audience { get; set; } = string.Empty;
    [Required, MinLength(32)] public string Key { get; set; } = string.Empty;
    [Range(1, 1440)] public int ExpiryMinutes { get; set; } = 60;
}

public sealed class UploadOptions
{
    public const string Section = "Uploads";

    [Required] public string Directory { get; set; } = "uploads";
    [Range(1, 50_000_000)] public long MaxBytes { get; set; } = 5 * 1024 * 1024;
    public string[] AllowedExtensions { get; set; } = [];
}

public sealed class EmailOptions
{
    public const string Section = "Email";
    public string From { get; set; } = "no-reply@clinic.local";
}

public sealed class AiOptions
{
    public const string Section = "Ai";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "claude-haiku-5-5";
    public string Endpoint { get; set; } = "https://api.anthropic.com/v1/messages";
}

public sealed class ReminderOptions
{
    public const string Section = "Reminders";
    public int IntervalSeconds { get; set; } = 60;
    public int LeadHours { get; set; } = 48;
}