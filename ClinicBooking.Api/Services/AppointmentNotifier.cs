using ClinicBooking.Api.Mappers;
using ClinicBooking.Api.Models;
using Microsoft.AspNetCore.SignalR;

namespace ClinicBooking.Api.Services;

public interface IAppointmentNotifier
{
    Task NotifyBookedAsync(Appointment appointment, CancellationToken ct);
    Task NotifyStatusChangedAsync(Appointment appointment, CancellationToken ct);
}

/// <summary>Sends the confirmation email and pushes a real-time event. Never fails the request itself.</summary>
public sealed class AppointmentNotifier(IEmailSender email, IHubContext<AppointmentHub> hub, ILogger<AppointmentNotifier> logger) : IAppointmentNotifier
{
    public Task NotifyBookedAsync(Appointment a, CancellationToken ct) =>
        NotifyAsync(a, "AppointmentBooked", "Appointment confirmed",
            $"Your appointment with {a.Doctor?.FullName} is confirmed for {a.StartTime:yyyy-MM-dd HH:mm} UTC.", ct);

    public Task NotifyStatusChangedAsync(Appointment a, CancellationToken ct) =>
        NotifyAsync(a, "AppointmentStatusChanged", $"Appointment {a.Status.ToString().ToLowerInvariant()}",
            $"Your appointment with {a.Doctor?.FullName} on {a.StartTime:yyyy-MM-dd HH:mm} UTC is now {a.Status}.", ct);

    private async Task NotifyAsync(Appointment a, string eventName, string subject, string body, CancellationToken ct)
    {
        try
        {
            await email.SendAsync(a.Patient!.Email, subject, body, ct);
            await hub.Clients
                .Groups(HubGroups.Patient(a.PatientId), HubGroups.Doctor(a.DoctorId), HubGroups.Admins)
                .SendAsync(eventName, a.ToDto(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Notification for appointment {AppointmentId} failed", a.Id);
        }
    }
}