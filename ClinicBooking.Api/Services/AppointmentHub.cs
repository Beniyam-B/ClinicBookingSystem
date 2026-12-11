using ClinicBooking.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ClinicBooking.Api.Services;

public static class HubGroups
{
    public const string Admins = "admins";
    public static string Patient(int id) => $"patient-{id}";
    public static string Doctor(int id) => $"doctor-{id}";
}

[Authorize]
public sealed class AppointmentHub(ILogger<AppointmentHub> logger) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var user = Context.User!.ToCurrentUser();
        if (user.IsAdmin) await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Admins);
        if (user.PatientId is { } patientId) await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Patient(patientId));
        if (user.DoctorId is { } doctorId) await Groups.AddToGroupAsync(Context.ConnectionId, HubGroups.Doctor(doctorId));

        logger.LogInformation("Hub connection opened for user {UserId} ({Role})", user.UserId, user.Role);
        await base.OnConnectedAsync();
    }
}