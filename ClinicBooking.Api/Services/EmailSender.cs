using System.Collections.Concurrent;
using ClinicBooking.Api.Configuration;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Api.Services;

public sealed record EmailMessage(DateTime SentAtUtc, string From, string To, string Subject, string Body);

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}

public interface IEmailOutbox
{
    IReadOnlyList<EmailMessage> Recent();
}

/// <summary>Development sender: logs the email and keeps the last 50 in memory (no SMTP needed).</summary>
public sealed class DevEmailSender(IOptions<EmailOptions> options, ILogger<DevEmailSender> logger) : IEmailSender, IEmailOutbox
{
    private const int MaxKept = 50;
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        var message = new EmailMessage(DateTime.UtcNow, options.Value.From, to, subject, body);
        _sent.Enqueue(message);
        while (_sent.Count > MaxKept && _sent.TryDequeue(out _)) { }

        logger.LogInformation("EMAIL to {To}: {Subject}", to, subject);
        return Task.CompletedTask;
    }

    public IReadOnlyList<EmailMessage> Recent() => _sent.Reverse().ToList();
}