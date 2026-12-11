using ClinicBooking.Api.Configuration;
using ClinicBooking.Api.Data;
using ClinicBooking.Api.Models;
using Microsoft.Extensions.Options;

namespace ClinicBooking.Api.Services;

/// <summary>Periodically emails patients whose scheduled appointment starts within the lead window.</summary>
public sealed class AppointmentReminderService(
    ClinicStore store, IEmailSender email, IOptions<ReminderOptions> options, ILogger<AppointmentReminderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(5, settings.IntervalSeconds)));

        try
        {
            do
            {
                try
                {
                    await SendDueRemindersAsync(settings, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Reminder run failed");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // normal shutdown
        }
    }

    private async Task SendDueRemindersAsync(ReminderOptions settings, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var horizon = now.AddHours(settings.LeadHours);

        var due = store.Appointments.Values
            .Where(a => a.Status == AppointmentStatus.Scheduled && !a.ReminderSent && a.StartTime > now && a.StartTime <= horizon)
            .ToList();

        foreach (var appointment in due)
        {
            await email.SendAsync(
                appointment.Patient!.Email,
                "Appointment reminder",
                $"Reminder: you see {appointment.Doctor?.FullName} on {appointment.StartTime:yyyy-MM-dd HH:mm} UTC.",
                ct);
            appointment.ReminderSent = true;
            logger.LogInformation("Reminder sent for appointment {AppointmentId}", appointment.Id);
        }
    }
}